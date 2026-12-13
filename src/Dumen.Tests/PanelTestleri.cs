using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dumen.Tests;

public class PanelTestleri
{
    private sealed class TestFabrikasi(DbContextOptions<DumenDbContext> o) : IDbContextFactory<DumenDbContext>
    {
        public DumenDbContext CreateDbContext() => new(o);
    }

    private static readonly IPasswordHasher<Kullanici> Hasher = new PasswordHasher<Kullanici>();

    private static async Task<(TestFabrikasi Fabrika, MasaustuOturum Oturum)> HazirlaAsync()
    {
        var oturum = new MasaustuOturum();
        var options = new DbContextOptionsBuilder<DumenDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new DenetimInterceptor(oturum))
            .Options;
        var fabrika = new TestFabrikasi(options);
        await new VeritabaniHazirlayici(fabrika, Hasher, NullLogger<VeritabaniHazirlayici>.Instance).HazirlaAsync();
        return (fabrika, oturum);
    }

    private static Task<GirisSonucu> GirisYap(TestFabrikasi f, MasaustuOturum o, string kullanici, string sifre = "Dumen123!") =>
        new KimlikServisi(f, Hasher, o).GirisYapAsync(kullanici, sifre);

    [Fact]
    public async Task Yonetici_tum_proje_ve_ekipleri_gorur()
    {
        var (f, o) = await HazirlaAsync();
        await GirisYap(f, o, "admin");
        (await new OrnekVeriServisi(f, Hasher, o).EkleAsync()).ShouldBeTrue();

        var panel = await new PanelServisi(f, o).GetirAsync();

        panel.TumunuGorebilir.ShouldBeTrue();
        panel.Projeler.Count.ShouldBe(3);
        panel.Ekipler.Count.ShouldBe(3);
        panel.Kartlar.AktifProje.ShouldBe(3);
    }

    [Fact]
    public async Task Ekip_uyesi_yalnizca_kendi_proje_ve_ekiplerini_gorur()
    {
        var (f, o) = await HazirlaAsync();
        await GirisYap(f, o, "admin");
        await new OrnekVeriServisi(f, Hasher, o).EkleAsync();
        o.Kapat();
        (await GirisYap(f, o, "ali")).Basarili.ShouldBeTrue();

        var panel = await new PanelServisi(f, o).GetirAsync();

        panel.TumunuGorebilir.ShouldBeFalse();
        panel.Projeler.Select(p => p.Kod).OrderBy(k => k).ShouldBe(["ORN-DMN", "ORN-MOB"]);
        panel.Ekipler.Select(e => e.Ad).ShouldBe(["Yazılım ekibi"]);
        panel.Gorevler.ShouldAllBe(g => g.AtananId == o.KullaniciId);
    }

    [Fact]
    public async Task Kartlar_acik_geciken_ve_biten_gorevleri_dogru_sayar()
    {
        var (f, o) = await HazirlaAsync();
        await GirisYap(f, o, "admin");
        await new OrnekVeriServisi(f, Hasher, o).EkleAsync();

        var panel = await new PanelServisi(f, o).GetirAsync();

        panel.Kartlar.AcikGorev.ShouldBe(6);
        panel.Kartlar.GecikenGorev.ShouldBe(2);
        panel.Gorevler.Count.ShouldBe(6);
        // Geciken görevler listenin başında
        panel.Gorevler.Take(2).ShouldAllBe(g => g.GeciktiMi);
        panel.KisaOzet().ShouldContain("2 tanesi gecikti");
    }

    [Fact]
    public async Task Panel_yaklasan_tarih_ve_son_etkinlik_icerir()
    {
        var (f, o) = await HazirlaAsync();
        await GirisYap(f, o, "admin");
        await new OrnekVeriServisi(f, Hasher, o).EkleAsync();

        var panel = await new PanelServisi(f, o).GetirAsync();

        panel.YaklasanTarihler.ShouldContain(t => t.Tur == YaklasanTarihTuru.Kilometretasi);
        panel.YaklasanTarihler.Select(t => t.Tarih).ShouldBe(panel.YaklasanTarihler.Select(t => t.Tarih).Order());
        panel.SonEtkinlikler.ShouldNotBeEmpty();
        panel.SonEtkinlikler.ShouldNotContain(e => e.Kisi == "Biri");
    }

    [Fact]
    public async Task Ornek_veri_ikinci_kez_eklenmez_ve_yetkisiz_kullanici_ekleyemez()
    {
        var (f, o) = await HazirlaAsync();
        await GirisYap(f, o, "admin");
        var servis = new OrnekVeriServisi(f, Hasher, o);
        (await servis.EkleAsync()).ShouldBeTrue();
        (await servis.EkleAsync()).ShouldBeFalse();

        o.Kapat();
        await GirisYap(f, o, "ayse");
        await Should.ThrowAsync<YetkiYokException>(() => servis.EkleAsync());
    }

    [Fact]
    public async Task Bos_veritabaninda_panel_bos_doner()
    {
        var (f, o) = await HazirlaAsync();
        await GirisYap(f, o, "admin");

        var panel = await new PanelServisi(f, o).GetirAsync();

        panel.BosMu.ShouldBeTrue();
        panel.KisaOzet().ShouldContain("açık görev yok");
    }
}
