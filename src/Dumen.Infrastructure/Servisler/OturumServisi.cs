using System.Security.Cryptography;
using System.Text;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

/// <summary>
/// Sunucudaki oturumlar. Girişte rastgele bir anahtar verilir; veritabanında yalnızca özeti durur, yani veritabanını gören
/// biri açık oturumları kullanamaz. Sunucu yeniden başlasa da oturumlar açık kalır.
/// </summary>
public sealed class OturumServisi(IDbContextFactory<DumenDbContext> fabrika, MasaustuOturum oturum, IDosyaDeposu depo) : IOturumServisi
{
    /// <summary>Bu süre boyunca kullanılmayan oturum kapanır.</summary>
    public static readonly TimeSpan Sure = TimeSpan.FromDays(7);

    private static readonly TimeSpan YenilemeAraligi = TimeSpan.FromHours(6);

    /// <summary>Girişten sonra: oturumdaki kullanıcı için yeni anahtar üretir.</summary>
    public async Task<string> AcAsync(CancellationToken ct = default)
    {
        var ben = oturum.KullaniciId ?? throw new InvalidOperationException("Oturum açık değil.");
        var anahtar = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var simdi = await SunucuSaati.GetirAsync(db, ct);
        db.OturumAnahtarlari.RemoveRange(await db.OturumAnahtarlari.Where(a => a.KullaniciId == ben && a.BitisTarihi <= simdi).ToListAsync(ct));
        db.OturumAnahtarlari.Add(new OturumAnahtari { KullaniciId = ben, Ozet = Ozetle(anahtar), OlusturmaTarihi = simdi, BitisTarihi = simdi + Sure });
        await db.SaveChangesAsync(ct);
        return anahtar;
    }

    /// <summary>
    /// Anahtar geçerliyse oturumu kurar ve istenen ekibin güncel yetkilerini yükler. Kullanıcı o ekipte değilse oturum
    /// ekipsiz kalır; başka bir ekibe kendiliğinden geçilmez. Anahtar geçersizse false döner.
    /// </summary>
    public async Task<bool> DogrulaAsync(string anahtar, int? ekipId, CancellationToken ct = default)
    {
        if (anahtar.Length != 64) return false;
        var ozet = Ozetle(anahtar);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var simdi = await SunucuSaati.GetirAsync(db, ct);
        var kayit = await db.OturumAnahtarlari.Include(a => a.Kullanici).SingleOrDefaultAsync(a => a.Ozet == ozet, ct);
        if (kayit is null || kayit.BitisTarihi <= simdi || kayit.Kullanici is not { AktifMi: true, SilindiMi: false }) return false;

        if (kayit.BitisTarihi < simdi + Sure - YenilemeAraligi)
        {
            kayit.BitisTarihi = simdi + Sure;
            await db.SaveChangesAsync(ct);
        }
        oturum.Baslat(kayit.KullaniciId, kayit.Kullanici.AdSoyad);
        oturum.AnahtarId = kayit.Id;
        if (ekipId is { } e) await EkipOturumu.AcAsync(db, oturum, e, ct);
        return true;
    }

    public Task<OturumBilgisi> GetirAsync(CancellationToken ct = default) => Task.FromResult(oturum.Bilgi(depo.Hazir));

    public async Task CikisYapAsync(CancellationToken ct = default)
    {
        if (oturum.AnahtarId is not { } id) return;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        db.OturumAnahtarlari.RemoveRange(await db.OturumAnahtarlari.Where(a => a.Id == id).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
    }

    private static string Ozetle(string anahtar) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}
