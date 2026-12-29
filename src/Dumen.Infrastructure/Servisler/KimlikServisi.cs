using System.Security.Cryptography;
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
    MasaustuOturum oturum,
    IEpostaGonderici eposta) : IKimlikServisi
{
    private const int AzamiHataliGiris = 5;
    private static readonly TimeSpan KilitSuresi = TimeSpan.FromMinutes(15);
    private const int EnKisaSifre = 8;
    private const int KodGecerlilikDakika = 15;
    private const int KodDenemeSiniri = 5;
    private const int GunlukKodSiniri = 5;
    private static readonly TimeSpan KodAraligi = TimeSpan.FromMinutes(1);
    /// <summary>Aynı anda gelen istekler gönderim sınırını aşamasın diye kodlar sırayla oluşturulur.</summary>
    private static readonly SemaphoreSlim KodSirasi = new(1, 1);
    private const string KodHatali = "Kod hatalı ya da süresi dolmuş. E-postandaki son kodu yaz ya da yeni kod iste.";
    private const string GirisHatali = "E-posta, kullanıcı adı ya da şifre hatalı. Hesabın yoksa aşağıdan \"Kaydol\"a tıkla.";

    public async Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string sifre, CancellationToken ct = default)
    {
        var giris = Kucult(kullaniciAdi);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var k = await db.Kullanicilar
            .FirstOrDefaultAsync(x => x.KullaniciAdi == giris || x.Eposta == giris, ct); // kullanıcı adı ya da e-posta

        // Hesabın olup olmadığı mesajdan da cevap süresinden de anlaşılmasın
        if (k is null || !k.AktifMi)
        {
            hasher.HashPassword(new Kullanici(), sifre);
            return GirisSonucu.Hatali(GirisHatali);
        }

        var simdi = await SunucuSaati.GetirAsync(db, ct);
        if (KilitMesaji(k, simdi) is { } kilitli) return GirisSonucu.Hatali(kilitli);

        var dogrulama = hasher.VerifyHashedPassword(k, k.SifreHash, sifre);
        if (dogrulama == PasswordVerificationResult.Failed)
        {
            HataliDenemeSay(k, simdi);
            await db.SaveChangesAsync(ct);
            return GirisSonucu.Hatali(GirisHatali);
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
        var adres = Kucult(dto.Eposta);
        var kullaniciAdi = Kucult(dto.KullaniciAdi);

        if (ad.Length < 3) return GirisSonucu.Hatali("Adını ve soyadını yaz.");
        if (!EpostaDeseni().IsMatch(adres)) return GirisSonucu.Hatali("Geçerli bir e-posta adresi yaz.");
        if (!KullaniciAdiDeseni().IsMatch(kullaniciAdi))
            return GirisSonucu.Hatali("Kullanıcı adı 3–30 karakter olmalı; yalnızca harf, rakam, nokta ve alt çizgi kullanılabilir.");
        if (dto.Sifre.Length < EnKisaSifre) return GirisSonucu.Hatali($"Şifre en az {EnKisaSifre} karakter olmalı.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        if (await db.Kullanicilar.IgnoreQueryFilters().AnyAsync(k => k.Eposta == adres, ct))
            return GirisSonucu.Hatali("Bu e-posta ile açılmış bir hesap var. Giriş yapmayı dene.");
        if (await db.Kullanicilar.IgnoreQueryFilters().AnyAsync(k => k.KullaniciAdi == kullaniciAdi, ct))
            return GirisSonucu.Hatali("Bu kullanıcı adı alınmış, başka bir tane dene.");

        var k = new Kullanici { AdSoyad = ad, Eposta = adres, KullaniciAdi = kullaniciAdi };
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
        var simdi = await SunucuSaati.GetirAsync(db, ct);
        if (KilitMesaji(k, simdi) is { } kilitli) throw new ArgumentException(kilitli);
        if (hasher.VerifyHashedPassword(k, k.SifreHash, eskiSifre) == PasswordVerificationResult.Failed)
        {
            HataliDenemeSay(k, simdi);
            await db.SaveChangesAsync(ct);
            throw new ArgumentException("Mevcut şifre hatalı.");
        }

        k.BasarisizGirisSayisi = 0;
        k.SifreHash = hasher.HashPassword(k, yeniSifre);
        // Şifre başkasının eline geçtiği için değiştiriliyor olabilir: diğer bilgisayarlardaki oturumlar kapanır
        db.OturumAnahtarlari.RemoveRange(await db.OturumAnahtarlari.Where(a => a.KullaniciId == id && a.Id != oturum.AnahtarId).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
    }

    public async Task SifreKoduGonderAsync(string kullaniciAdi, CancellationToken ct = default)
    {
        if (!eposta.Hazir) throw new InvalidOperationException("Şifre sıfırlama henüz açık değil: sunucuya e-posta anahtarı girilmedi.");

        var kod = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        var ozet = hasher.HashPassword(new Kullanici(), kod); // hesap yokken de hesaplanır, cevap süresi aynı kalsın
        await KodSirasi.WaitAsync(ct);
        try
        {
            await KodOlusturAsync(kullaniciAdi, kod, ozet, ct);
        }
        finally
        {
            KodSirasi.Release();
        }
    }

    private async Task KodOlusturAsync(string kullaniciAdi, string kod, string ozet, CancellationToken ct)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        if (await HesapBulAsync(db, kullaniciAdi, ct) is not { } k) return;

        var simdi = await SunucuSaati.GetirAsync(db, ct);
        var birGunOnce = simdi.AddDays(-1);
        var kodlar = await db.SifreSifirlamaKodlari.Where(x => x.KullaniciId == k.Id).ToListAsync(ct);
        db.SifreSifirlamaKodlari.RemoveRange(kodlar.Where(x => x.OlusturmaTarihi <= birGunOnce));
        var sonGun = kodlar.Where(x => x.OlusturmaTarihi > birGunOnce).ToList();
        // Başkasının posta kutusu doldurulamasın; önceki kod geçerli kalır
        if (sonGun.Count >= GunlukKodSiniri || sonGun.Any(x => x.OlusturmaTarihi > simdi - KodAraligi)) return;

        foreach (var eski in sonGun.Where(x => x.BitisTarihi > simdi)) eski.BitisTarihi = simdi;
        db.SifreSifirlamaKodlari.Add(new SifreSifirlamaKodu
        {
            KullaniciId = k.Id, Ozet = ozet, OlusturmaTarihi = simdi, BitisTarihi = simdi.AddMinutes(KodGecerlilikDakika),
        });
        await db.SaveChangesAsync(ct);
        // Beklenmez: gönderme süresi hesabın var olduğunu belli ederdi
        _ = eposta.SifreKoduGonderAsync(k.Eposta, kod, KodGecerlilikDakika);
    }

    public async Task<GirisSonucu> SifreSifirlaAsync(string kullaniciAdi, string kod, string yeniSifre, CancellationToken ct = default)
    {
        if (yeniSifre.Length < EnKisaSifre) return GirisSonucu.Hatali($"Şifre en az {EnKisaSifre} karakter olmalı.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        var k = await HesapBulAsync(db, kullaniciAdi, ct);
        var simdi = await SunucuSaati.GetirAsync(db, ct);
        var kayit = k is null ? null : await db.SifreSifirlamaKodlari
            .Where(x => x.KullaniciId == k.Id && x.BitisTarihi > simdi && x.DenemeSayisi < KodDenemeSiniri)
            .OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);
        if (k is null || kayit is null)
        {
            hasher.HashPassword(new Kullanici(), kod);
            return GirisSonucu.Hatali(KodHatali);
        }

        // Deneme, kod karşılaştırılmadan önce sayılır: aynı anda gönderilen istekler sınırı aşamaz
        kayit.DenemeSayisi++;
        await db.SaveChangesAsync(ct);
        if (hasher.VerifyHashedPassword(k, kayit.Ozet, kod.Trim()) == PasswordVerificationResult.Failed)
            return GirisSonucu.Hatali(KodHatali);

        kayit.BitisTarihi = simdi;
        k.SifreHash = hasher.HashPassword(k, yeniSifre);
        k.BasarisizGirisSayisi = 0;
        k.KilitBitisTarihi = null;
        db.OturumAnahtarlari.RemoveRange(await db.OturumAnahtarlari.Where(a => a.KullaniciId == k.Id).ToListAsync(ct));
        await db.SaveChangesAsync(ct);

        oturum.Baslat(k.Id, k.AdSoyad);
        await EkipOturumu.YukleAsync(db, oturum, null, ct);
        return new GirisSonucu(true, KullaniciId: k.Id, AdSoyad: k.AdSoyad);
    }

    private static Task<Kullanici?> HesapBulAsync(DumenDbContext db, string kullaniciAdi, CancellationToken ct)
    {
        var giris = Kucult(kullaniciAdi);
        return db.Kullanicilar.FirstOrDefaultAsync(x => x.AktifMi && (x.KullaniciAdi == giris || x.Eposta == giris), ct);
    }

    private static string? KilitMesaji(Kullanici k, DateTime simdi) => k.KilitBitisTarihi is { } bitis && bitis > simdi
        ? $"Çok fazla hatalı deneme yapıldığı için hesap kilitli. {Math.Ceiling((bitis - simdi).TotalMinutes):0} dakika sonra tekrar dene."
        : null;

    private static void HataliDenemeSay(Kullanici k, DateTime simdi)
    {
        if (++k.BasarisizGirisSayisi < AzamiHataliGiris) return;
        k.KilitBitisTarihi = simdi.Add(KilitSuresi);
        k.BasarisizGirisSayisi = 0;
    }

    private static string Kucult(string s) => s.Trim().ToLowerInvariant();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EpostaDeseni();

    [GeneratedRegex(@"^[a-z0-9._]{3,30}$")]
    private static partial Regex KullaniciAdiDeseni();
}
