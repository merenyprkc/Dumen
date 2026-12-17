using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed class KimlikServisi(
    IDbContextFactory<DumenDbContext> fabrika,
    IPasswordHasher<Kullanici> hasher,
    MasaustuOturum oturum) : IKimlikServisi
{
    private const int AzamiHataliGiris = 5;
    private static readonly TimeSpan KilitSuresi = TimeSpan.FromMinutes(15);

    public async Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string sifre, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var k = await db.Kullanicilar.Include(x => x.Roller).ThenInclude(r => r.Yetkiler)
            .FirstOrDefaultAsync(x => x.KullaniciAdi == kullaniciAdi || x.Eposta == kullaniciAdi, ct); // kullanıcı adı ya da e-posta

        if (k is null || !k.AktifMi)
            return GirisSonucu.Hatali("E-posta, kullanıcı adı ya da şifre hatalı.");

        if (k.KilitBitisTarihi is { } kilit && kilit > DateTime.Now)
            return GirisSonucu.Hatali($"Hesap kilitli. {kilit:HH:mm} sonrası tekrar deneyin.");

        var dogrulama = hasher.VerifyHashedPassword(k, k.SifreHash, sifre);
        if (dogrulama == PasswordVerificationResult.Failed)
        {
            k.BasarisizGirisSayisi++;
            if (k.BasarisizGirisSayisi >= AzamiHataliGiris)
            {
                k.KilitBitisTarihi = DateTime.Now.Add(KilitSuresi);
                k.BasarisizGirisSayisi = 0;
            }
            await db.SaveChangesAsync(ct);
            return GirisSonucu.Hatali("E-posta, kullanıcı adı ya da şifre hatalı.");
        }

        if (dogrulama == PasswordVerificationResult.SuccessRehashNeeded)
            k.SifreHash = hasher.HashPassword(k, sifre);
        k.BasarisizGirisSayisi = 0;
        k.KilitBitisTarihi = null;
        await db.SaveChangesAsync(ct);

        OturumuBaslat(k);
        return new GirisSonucu(true, KullaniciId: k.Id, AdSoyad: k.AdSoyad);
    }

    public async Task<GirisSonucu> WindowsIleGirisYapAsync(string windowsHesabi, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var k = await db.Kullanicilar.Include(x => x.Roller).ThenInclude(r => r.Yetkiler)
            .SingleOrDefaultAsync(x => x.WindowsHesabi == windowsHesabi && x.AktifMi, ct);
        if (k is null)
            return GirisSonucu.Hatali($"'{windowsHesabi}' Windows hesabına bağlı bir Dümen kullanıcısı yok.");

        OturumuBaslat(k);
        return new GirisSonucu(true, KullaniciId: k.Id, AdSoyad: k.AdSoyad);
    }

    public async Task SifreDegistirAsync(string eskiSifre, string yeniSifre, CancellationToken ct = default)
    {
        if (oturum.KullaniciId is not { } id) throw new InvalidOperationException("Oturum açık değil.");
        if (yeniSifre.Length < 8) throw new ArgumentException("Yeni şifre en az 8 karakter olmalı.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        var k = await db.Kullanicilar.SingleAsync(x => x.Id == id, ct);
        if (hasher.VerifyHashedPassword(k, k.SifreHash, eskiSifre) == PasswordVerificationResult.Failed)
            throw new ArgumentException("Mevcut şifre hatalı.");

        k.SifreHash = hasher.HashPassword(k, yeniSifre);
        await db.SaveChangesAsync(ct);
    }

    private void OturumuBaslat(Kullanici k) =>
        oturum.Baslat(k.Id, k.AdSoyad, k.Roller.SelectMany(r => r.Yetkiler).Select(y => y.Kod).Distinct());
}
