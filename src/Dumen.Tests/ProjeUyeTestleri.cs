using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Dumen.Tests;

public class ProjeUyeTestleri
{
    private sealed class TestFabrikasi(DbContextOptions<DumenDbContext> o) : IDbContextFactory<DumenDbContext>
    {
        public DumenDbContext CreateDbContext() => new(o);
    }

    private static readonly IPasswordHasher<Kullanici> Hasher = new PasswordHasher<Kullanici>();

    private static async Task<(IProjeServisi Servis, TestFabrikasi Fabrika)> HazirlaAsync()
    {
        var oturum = new MasaustuOturum();
        var options = new DbContextOptionsBuilder<DumenDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new DenetimInterceptor(oturum))
            .Options;
        var fabrika = new TestFabrikasi(options);
        await new VeritabaniHazirlayici(fabrika, Hasher, NullLogger<VeritabaniHazirlayici>.Instance).HazirlaAsync();
        (await new KimlikServisi(fabrika, Hasher, oturum).GirisYapAsync("admin", "Dumen123!")).Basarili.ShouldBeTrue();

        await using (var db = fabrika.CreateDbContext())
        {
            db.Kullanicilar.AddRange(
                new Kullanici { AdSoyad = "Ayşe Yılmaz", KullaniciAdi = "ayse", Eposta = "ayse@x.com", SifreHash = "x" },
                new Kullanici { AdSoyad = "Ali Demir", KullaniciAdi = "ali", Eposta = "ali@x.com", SifreHash = "x" });
            await db.SaveChangesAsync();
        }
        return (new ProjeServisi(fabrika, oturum), fabrika);
    }

    private static async Task<(int Admin, int Ayse, int Ali)> KullaniciIdleriAsync(IProjeServisi s)
    {
        var k = (await s.SecenekleriGetirAsync()).Kullanicilar;
        return (k.First(x => x.Ad == "Sistem Yöneticisi").Id, k.First(x => x.Ad == "Ayşe Yılmaz").Id, k.First(x => x.Ad == "Ali Demir").Id);
    }

    [Fact]
    public async Task Yeni_projede_uyeler_kaydedilir_ve_secenekler_gelir()
    {
        var (s, _) = await HazirlaAsync();
        var (admin, ayse, _) = await KullaniciIdleriAsync(s);

        var id = await s.KaydetAsync(new ProjeKaydetDto
        {
            Kod = "yeni-1", Ad = "Yeni proje",
            Uyeler = [new(admin, "", ProjeRolu.Yonetici), new(ayse, "", ProjeRolu.Uye)],
        });

        var uyeler = await s.UyeleriGetirAsync(id);
        uyeler.Count.ShouldBe(2, string.Join(" | ", uyeler.Select(u => $"{u.KullaniciId}:{u.AdSoyad}:{u.Rol}")) + $" admin={admin} ayse={ayse}");
        uyeler.Single(u => u.KullaniciId == ayse).Rol.ShouldBe(ProjeRolu.Uye);
        (await s.GetirAsync(id))!.Kod.ShouldBe("YENI-1");
    }

    [Fact]
    public async Task Duzenlemede_uye_cikarilir_eklenir_ve_rol_degisir()
    {
        var (s, _) = await HazirlaAsync();
        var (admin, ayse, ali) = await KullaniciIdleriAsync(s);
        var id = await s.KaydetAsync(new ProjeKaydetDto
        {
            Kod = "P1", Ad = "Proje",
            Uyeler = [new(admin, "", ProjeRolu.Yonetici), new(ayse, "", ProjeRolu.Uye)],
        });

        await s.KaydetAsync(new ProjeKaydetDto
        {
            Id = id, Kod = "P1", Ad = "Proje",
            Uyeler = [new(admin, "", ProjeRolu.Yonetici), new(ali, "", ProjeRolu.Izleyici)],
        });

        var uyeler = await s.UyeleriGetirAsync(id);
        uyeler.Select(u => u.KullaniciId).OrderBy(x => x).ToList().ShouldBe(new[] { admin, ali }.OrderBy(x => x).ToList());
        uyeler.Any(u => u.KullaniciId == ayse).ShouldBeFalse();
        uyeler.Single(u => u.KullaniciId == ali).Rol.ShouldBe(ProjeRolu.Izleyici);
    }

    [Fact]
    public async Task Cikarilan_uye_tekrar_eklenince_geri_gelir()
    {
        var (s, fabrika) = await HazirlaAsync();
        var (admin, ayse, _) = await KullaniciIdleriAsync(s);
        var id = await s.KaydetAsync(new ProjeKaydetDto
        {
            Kod = "P2", Ad = "Proje",
            Uyeler = [new(admin, "", ProjeRolu.Yonetici), new(ayse, "", ProjeRolu.Uye)],
        });
        await s.KaydetAsync(new ProjeKaydetDto { Id = id, Kod = "P2", Ad = "Proje", Uyeler = [new(admin, "", ProjeRolu.Yonetici)] });
        await s.KaydetAsync(new ProjeKaydetDto
        {
            Id = id, Kod = "P2", Ad = "Proje",
            Uyeler = [new(admin, "", ProjeRolu.Yonetici), new(ayse, "", ProjeRolu.Yonetici)],
        });

        (await s.UyeleriGetirAsync(id)).Count.ShouldBe(2);
        await using var db = fabrika.CreateDbContext();
        db.ProjeUyeleri.IgnoreQueryFilters().Count(u => u.ProjeId == id && u.KullaniciId == ayse).ShouldBe(1);
    }

    [Fact]
    public async Task Yoneticisiz_proje_ve_ayni_kod_reddedilir()
    {
        var (s, _) = await HazirlaAsync();
        var (admin, ayse, _) = await KullaniciIdleriAsync(s);
        var id = await s.KaydetAsync(new ProjeKaydetDto { Kod = "P3", Ad = "Proje", Uyeler = [new(admin, "", ProjeRolu.Yonetici)] });

        await Should.ThrowAsync<ArgumentException>(() => s.KaydetAsync(
            new ProjeKaydetDto { Id = id, Kod = "P3", Ad = "Proje", Uyeler = [new(ayse, "", ProjeRolu.Uye)] }));
        await Should.ThrowAsync<ArgumentException>(() => s.KaydetAsync(new ProjeKaydetDto { Kod = "p3", Ad = "Başka proje" }));
    }

    [Fact]
    public async Task Uyeler_null_ise_uyelere_dokunulmaz()
    {
        var (s, _) = await HazirlaAsync();
        var (admin, ayse, _) = await KullaniciIdleriAsync(s);
        var id = await s.KaydetAsync(new ProjeKaydetDto
        {
            Kod = "P4", Ad = "Proje",
            Uyeler = [new(admin, "", ProjeRolu.Yonetici), new(ayse, "", ProjeRolu.Uye)],
        });

        await s.KaydetAsync(new ProjeKaydetDto { Id = id, Kod = "P4", Ad = "Yeni ad" });

        (await s.UyeleriGetirAsync(id)).Count.ShouldBe(2);
        (await s.GetirAsync(id))!.Ad.ShouldBe("Yeni ad");
    }
}
