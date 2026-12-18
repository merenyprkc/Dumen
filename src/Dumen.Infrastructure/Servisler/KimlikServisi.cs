using System.Text.RegularExpressions;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed partial class KimlikServisi(
    IDbContextFactory<DumenDbContext> fabrika,
    IPasswordHasher<Kullanici> hasher,
    MasaustuOturum oturum) : IKimlikServisi
{
    private const int AzamiHataliGiris = 5;
    private static readonly TimeSpan KilitSuresi = TimeSpan.FromMinutes(15);
    private const int EnKisaSifre = 8;

    public async Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string sifre, CancellationToken ct = default)
    {
        var giris = Kucult(kullaniciAdi);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var k = await db.Kullanicilar
            .FirstOrDefaultAsync(x => x.KullaniciAdi == giris || x.Eposta == giris, ct); // kullanıcı adı ya da e-posta

        if (k is null || !k.AktifMi)
            return GirisSonucu.Hatali("Bu e-posta ya da kullanıcı adıyla bir hesap yok. Hesabın yoksa aşağıdan \"Kaydol\"a tıkla.");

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

        oturum.Baslat(k.Id, k.AdSoyad);
        await EkipOturumu.YukleAsync(db, oturum, null, ct);
        return new GirisSonucu(true, KullaniciId: k.Id, AdSoyad: k.AdSoyad);
    }

    public async Task<GirisSonucu> KaydolAsync(KayitDto dto, CancellationToken ct = default)
    {
        var ad = dto.AdSoyad.Trim();
        var eposta = Kucult(dto.Eposta);
        var kullaniciAdi = Kucult(dto.KullaniciAdi);

        if (ad.Length < 3) return GirisSonucu.Hatali("Adını ve soyadını yaz.");
        if (!EpostaDeseni().IsMatch(eposta)) return GirisSonucu.Hatali("Geçerli bir e-posta adresi yaz.");
        if (!KullaniciAdiDeseni().IsMatch(kullaniciAdi))
            return GirisSonucu.Hatali("Kullanıcı adı 3–30 karakter olmalı; yalnızca harf, rakam, nokta ve alt çizgi kullanılabilir.");
        if (dto.Sifre.Length < EnKisaSifre) return GirisSonucu.Hatali($"Şifre en az {EnKisaSifre} karakter olmalı.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        if (await db.Kullanicilar.IgnoreQueryFilters().AnyAsync(k => k.Eposta == eposta, ct))
            return GirisSonucu.Hatali("Bu e-posta ile açılmış bir hesap var. Giriş yapmayı dene.");
        if (await db.Kullanicilar.IgnoreQueryFilters().AnyAsync(k => k.KullaniciAdi == kullaniciAdi, ct))
            return GirisSonucu.Hatali("Bu kullanıcı adı alınmış, başka bir tane dene.");

        var k = new Kullanici { AdSoyad = ad, Eposta = eposta, KullaniciAdi = kullaniciAdi };
        k.SifreHash = hasher.HashPassword(k, dto.Sifre);
        db.Kullanicilar.Add(k);
        await db.SaveChangesAsync(ct);

        oturum.Baslat(k.Id, k.AdSoyad);
        return new GirisSonucu(true, KullaniciId: k.Id, AdSoyad: k.AdSoyad);
    }

    public async Task SifreDegistirAsync(string eskiSifre, string yeniSifre, CancellationToken ct = default)
    {
        if (oturum.KullaniciId is not { } id) throw new InvalidOperationException("Oturum açık değil.");
        if (yeniSifre.Length < EnKisaSifre) throw new ArgumentException($"Yeni şifre en az {EnKisaSifre} karakter olmalı.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        var k = await db.Kullanicilar.SingleAsync(x => x.Id == id, ct);
        if (hasher.VerifyHashedPassword(k, k.SifreHash, eskiSifre) == PasswordVerificationResult.Failed)
            throw new ArgumentException("Mevcut şifre hatalı.");

        k.SifreHash = hasher.HashPassword(k, yeniSifre);
        await db.SaveChangesAsync(ct);
    }

    private static string Kucult(string s) => s.Trim().ToLowerInvariant();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EpostaDeseni();

    [GeneratedRegex(@"^[a-z0-9._]{3,30}$")]
    private static partial Regex KullaniciAdiDeseni();
}
