using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Dosyalar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure.Servisler;

/// <summary>
/// Görev ekleri. Kayıt veritabanında, dosyanın kendisi Supabase Storage'da durur. Görev görünmüyorsa (başka ekip ya da
/// üyenin kendi görevi değil) ekleri de görünmez.
/// </summary>
public sealed class EkServisi(
    IDbContextFactory<DumenDbContext> fabrika, IOturum oturum, IDosyaDeposu depo, IResimDonusturucu resim,
    ILogger<EkServisi>? log = null) : IEkServisi
{
    public bool Hazir => depo.Hazir;

    public async Task<IReadOnlyList<EkDto>> ListeleAsync(int gorevId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await GorevAsync(db, gorevId, ct);
        var ekler = await db.Ekler
            .Where(e => e.IliskiliTur == IliskiliTur.Gorev && e.IliskiliId == gorevId)
            .OrderBy(e => e.OlusturmaTarihi)
            .Select(e => new { e.Id, e.DosyaAdi, e.Boyut, e.OlusturanId, e.OlusturmaTarihi })
            .ToListAsync(ct);
        var kisiler = ekler.Select(e => e.OlusturanId).OfType<int>().Distinct().ToList();
        var adlar = await db.Kullanicilar.IgnoreQueryFilters().Where(k => kisiler.Contains(k.Id))
            .ToDictionaryAsync(k => k.Id, k => k.AdSoyad, ct);
        return ekler.Select(e => new EkDto(e.Id, e.DosyaAdi, e.Boyut,
                e.OlusturanId is { } o && adlar.TryGetValue(o, out var ad) ? ad : "?", e.OlusturmaTarihi,
                e.OlusturanId == oturum.KullaniciId, SilebilirMi(e.OlusturanId, gorev.AtananId)))
            .ToList();
    }

    public async Task<EkDto> YukleAsync(int gorevId, string dosyaAdi, byte[] icerik, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.YorumEkle);
        if (!depo.Hazir) throw new InvalidOperationException("Dosya ekleme için Supabase anahtarı henüz yazılmadı.");
        if (icerik.Length == 0) throw new ArgumentException("Dosya boş.");

        var ad = Temizle(dosyaAdi);
        if (DosyaTurleri.Cevrilebilen.Contains(Path.GetExtension(ad).ToLowerInvariant()) && resim.WebpYap(icerik) is { } webp)
        {
            icerik = webp;
            ad = Path.GetFileNameWithoutExtension(ad) + ".webp";
        }
        if (icerik.Length > SupabaseDeposu.EnBuyukBoyut)
            throw new ArgumentException($"Dosya en çok {DosyaTurleri.Boyut(SupabaseDeposu.EnBuyukBoyut)} olabilir; bu dosya {DosyaTurleri.Boyut(icerik.Length)}.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await GorevAsync(db, gorevId, ct);
        var yol = $"ekip-{gorev.EkipId}/gorev-{gorevId}/{Guid.NewGuid():N}{Path.GetExtension(ad).ToLowerInvariant()}";
        await depo.YukleAsync(yol, icerik, DosyaTurleri.IcerikTuru(ad), ct);

        var ek = new Ek { IliskiliTur = IliskiliTur.Gorev, IliskiliId = gorevId, DosyaAdi = ad, Boyut = icerik.Length, DepolamaYolu = yol };
        db.Ekler.Add(ek);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            // Kayıt tutulamadıysa depodaki dosya sahipsiz kalmasın
            try { await depo.SilAsync(yol, CancellationToken.None); } catch (Exception ex) { log?.LogWarning(ex, "Sahipsiz dosya silinemedi: {Yol}", yol); }
            throw;
        }
        return new EkDto(ek.Id, ad, icerik.Length, oturum.AdSoyad ?? "", ek.OlusturmaTarihi, true, true);
    }

    public async Task<(string DosyaAdi, byte[] Icerik)> IndirAsync(int ekId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var (ek, _) = await EkAsync(db, ekId, ct);
        return (ek.DosyaAdi, await depo.IndirAsync(ek.DepolamaYolu, ct));
    }

    public async Task SilAsync(int ekId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var (ek, gorev) = await EkAsync(db, ekId, ct);
        if (!SilebilirMi(ek.OlusturanId, gorev.AtananId)) throw new YetkiYokException(Yetkiler.GorevDuzenle);
        ek.SilindiMi = true;
        await db.SaveChangesAsync(ct);
        try { await depo.SilAsync(ek.DepolamaYolu, ct); }
        catch (Exception ex) { log?.LogWarning(ex, "Ek kaydı silindi ama dosya depodan silinemedi: {Yol}", ek.DepolamaYolu); }
    }

    /// <summary>Kendi yüklediği eki herkes siler; başkasınınkini görevi düzenleyebilen siler.</summary>
    private bool SilebilirMi(int? yukleyen, int? atanan) =>
        (yukleyen is not null && yukleyen == oturum.KullaniciId) ||
        (oturum.YetkisiVarMi(Yetkiler.GorevDuzenle) && oturum.KapsamdaMi(atanan));

    private sealed record GorevBilgisi(int EkipId, int? AtananId);

    private static async Task<GorevBilgisi> GorevAsync(DumenDbContext db, int gorevId, CancellationToken ct) =>
        await db.Gorevler.Where(g => g.Id == gorevId).Select(g => new GorevBilgisi(g.Proje.EkipId, g.AtananId)).SingleOrDefaultAsync(ct)
        ?? throw new InvalidOperationException("Görev bulunamadı.");

    private static async Task<(Ek, GorevBilgisi)> EkAsync(DumenDbContext db, int ekId, CancellationToken ct)
    {
        var ek = await db.Ekler.SingleOrDefaultAsync(e => e.Id == ekId && e.IliskiliTur == IliskiliTur.Gorev, ct)
                 ?? throw new InvalidOperationException("Dosya bulunamadı; silinmiş olabilir.");
        // Görev filtrelerinden geçemiyorsa ek de görünmez
        return (ek, await GorevAsync(db, ek.IliskiliId, ct));
    }

    /// <summary>Yoldaki klasörleri ve geçersiz karakterleri atar, adı 120 karakterle sınırlar.</summary>
    public static string Temizle(string dosyaAdi)
    {
        var ad = Path.GetFileName(dosyaAdi.Replace('\\', '/').Split('/')[^1]).Trim();
        foreach (var c in Path.GetInvalidFileNameChars()) ad = ad.Replace(c, '_');
        if (ad.Trim('.', ' ').Length == 0) ad = "dosya";
        var uzanti = Path.GetExtension(ad);
        if (uzanti.Length > 12) uzanti = "";
        var govde = Path.GetFileNameWithoutExtension(ad);
        return (govde.Length > 120 ? govde[..120] : govde) + uzanti;
    }
}
