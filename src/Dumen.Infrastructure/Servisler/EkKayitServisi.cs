using System.Text.RegularExpressions;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure.Servisler;

/// <summary>
/// Görev ekleri. Kayıt veritabanında, dosyanın kendisi Supabase Storage'da durur; dosya bu sunucudan geçmez. Görev görünmüyorsa (başka ekip ya da
/// üyenin kendi görevi değil) ekleri de görünmez.
/// </summary>
public sealed partial class EkKayitServisi(
    IDbContextFactory<DumenDbContext> fabrika, IOturum oturum, IDosyaDeposu depo,
    ILogger<EkKayitServisi>? log = null) : IEkKayitServisi
{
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

    public async Task<YuklemeIzniDto> YuklemeIzniAsync(int gorevId, string dosyaAdi, long boyut, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.YorumEkle);
        if (DosyaTurleri.BoyutHatasi(boyut) is { } hata) throw new ArgumentException(hata);

        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await GorevAsync(db, gorevId, ct);
        var ad = Temizle(dosyaAdi);
        if (DosyaTurleri.TurHatasi(ad) is { } tur) throw new ArgumentException(tur);
        // Depodaki ad rastgeledir; uzantıda yalnızca harf ve rakam kalır
        var uzanti = new string(Path.GetExtension(ad).ToLowerInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());
        var yol = $"{Klasor(gorev, gorevId)}{Guid.NewGuid():N}{(uzanti.Length > 0 ? "." + uzanti : "")}";
        return new YuklemeIzniDto(await depo.YuklemeAdresiAsync(yol, ct), yol, ad);
    }

    public async Task<EkDto> YuklemeyiBitirAsync(int gorevId, string dosyaAdi, string yol, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.YorumEkle);
        // İzin alınırken denetlenen ad burada yeniden gönderildiği için yeniden denetlenir
        if (DosyaTurleri.TurHatasi(Temizle(dosyaAdi)) is { } tur) throw new ArgumentException(tur);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await GorevAsync(db, gorevId, ct);
        // Yol masaüstünden geri geldiği için denetlenir: başka görevin ya da ekibin dosyası bu göreve bağlanamaz
        var klasor = Klasor(gorev, gorevId);
        if (!yol.StartsWith(klasor, StringComparison.Ordinal) || !DosyaDeseni().IsMatch(yol[klasor.Length..])
            || await db.Ekler.IgnoreQueryFilters().AnyAsync(e => e.DepolamaYolu == yol, ct))
            throw new ArgumentException("Yüklenen dosya bu göreve ait değil.");

        var boyut = await depo.BoyutAsync(yol, ct) ?? throw new InvalidOperationException("Dosya yüklenemedi, tekrar dene.");
        if (DosyaTurleri.BoyutHatasi(boyut) is { } hata)
        {
            await DepodanSilAsync(yol);
            throw new ArgumentException(hata);
        }

        var ad = Temizle(dosyaAdi);
        var ek = new Ek { IliskiliTur = IliskiliTur.Gorev, IliskiliId = gorevId, DosyaAdi = ad, Boyut = boyut, DepolamaYolu = yol };
        db.Ekler.Add(ek);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await DepodanSilAsync(yol); // kayıt tutulamadıysa depodaki dosya sahipsiz kalmasın
            throw;
        }
        return new EkDto(ek.Id, ad, boyut, oturum.AdSoyad ?? "", ek.OlusturmaTarihi, true, true);
    }

    public async Task<IndirmeIzniDto> IndirmeIzniAsync(int ekId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var (ek, _) = await EkAsync(db, ekId, ct);
        return new IndirmeIzniDto(await depo.IndirmeAdresiAsync(ek.DepolamaYolu, ct), ek.DosyaAdi);
    }

    public async Task SilAsync(int ekId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var (ek, gorev) = await EkAsync(db, ekId, ct);
        if (!SilebilirMi(ek.OlusturanId, gorev.AtananId)) throw new YetkiYokException(Yetkiler.GorevDuzenle);
        ek.SilindiMi = true;
        await db.SaveChangesAsync(ct);
        await DepodanSilAsync(ek.DepolamaYolu);
    }

    private async Task DepodanSilAsync(string yol)
    {
        try { await depo.SilAsync([yol], CancellationToken.None); }
        catch (Exception ex) { log?.LogWarning(ex, "Dosya depodan silinemedi: {Yol}", yol); }
    }

    private static string Klasor(GorevBilgisi gorev, int gorevId) => $"ekip-{gorev.EkipId}/gorev-{gorevId}/";

    [GeneratedRegex(@"^[0-9a-f]{32}(\.[a-z0-9]{1,11})?\z")]
    private static partial Regex DosyaDeseni();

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

    // Dosya Windows'ta kaydedileceği için Windows'un kabul etmediği karakterler; sunucu Linux'ta çalıştığından liste elle yazılı
    private const string GecersizKarakterler = "\"<>|:*?\\/";

    /// <summary>Yoldaki klasörleri ve geçersiz karakterleri atar, adı 120 karakterle sınırlar.</summary>
    public static string Temizle(string dosyaAdi)
    {
        var ad = Path.GetFileName(dosyaAdi.Replace('\\', '/').Split('/')[^1]).Trim();
        ad = new string(ad.Select(c => char.IsControl(c) || GecersizKarakterler.Contains(c) ? '_' : c).ToArray());
        if (ad.Trim('.', ' ').Length == 0) ad = "dosya";
        var uzanti = Path.GetExtension(ad);
        if (uzanti.Length > 12) uzanti = "";
        var govde = Path.GetFileNameWithoutExtension(ad);
        return (govde.Length > 120 ? govde[..120] : govde) + uzanti;
    }
}
