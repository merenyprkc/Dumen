using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dumen.Tests;

public class ServisTestleri
{
    private sealed class TestFabrikasi(DbContextOptions<DumenDbContext> o) : IDbContextFactory<DumenDbContext>
    {
        public DumenDbContext CreateDbContext() => new(o);
    }

    private static (TestFabrikasi Fabrika, MasaustuOturum Oturum) Hazirla()
    {
        var oturum = new MasaustuOturum();
        var options = new DbContextOptionsBuilder<DumenDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new DenetimInterceptor(oturum))
            .Options;
        var fabrika = new TestFabrikasi(options);
        new VeritabaniHazirlayici(fabrika, new PasswordHasher<Kullanici>(), NullLogger<VeritabaniHazirlayici>.Instance)
            .HazirlaAsync().GetAwaiter().GetResult();
        return (fabrika, oturum);
    }

    [Fact]
    public async Task Ilk_yonetici_dogru_sifreyle_girer_ve_tum_yetkileri_alir()
    {
        var (fabrika, oturum) = Hazirla();
        var kimlik = new KimlikServisi(fabrika, new PasswordHasher<Kullanici>(), oturum);

        var sonuc = await kimlik.GirisYapAsync(VeritabaniHazirlayici.IlkYoneticiKullaniciAdi, VeritabaniHazirlayici.IlkYoneticiSifresi);

        sonuc.Basarili.ShouldBeTrue();
        oturum.YetkisiVarMi(Yetkiler.KullaniciYonet).ShouldBeTrue();
    }

    [Fact]
    public async Task Yanlis_sifre_bes_kez_girilince_hesap_kilitlenir()
    {
        var (fabrika, oturum) = Hazirla();
        var kimlik = new KimlikServisi(fabrika, new PasswordHasher<Kullanici>(), oturum);

        for (var i = 0; i < 5; i++)
            (await kimlik.GirisYapAsync("admin", "yanlis")).Basarili.ShouldBeFalse();

        var sonuc = await kimlik.GirisYapAsync("admin", VeritabaniHazirlayici.IlkYoneticiSifresi);
        sonuc.Basarili.ShouldBeFalse();
        sonuc.Hata!.ShouldContain("kilitli");
    }

    [Fact]
    public async Task Yetkisiz_kullanici_proje_olusturamaz()
    {
        var (fabrika, oturum) = Hazirla();
        oturum.Baslat(1, "Test", []);
        var projeler = new ProjeServisi(fabrika, oturum);

        await Should.ThrowAsync<YetkiYokException>(() =>
            projeler.KaydetAsync(new ProjeKaydetDto { Kod = "A", Ad = "Deneme" }));
    }

    [Fact]
    public async Task Yeni_projeye_varsayilan_durumlar_eklenir_ve_gorev_ilk_duruma_duser()
    {
        var (fabrika, oturum) = Hazirla();
        var kimlik = new KimlikServisi(fabrika, new PasswordHasher<Kullanici>(), oturum);
        await kimlik.GirisYapAsync("admin", VeritabaniHazirlayici.IlkYoneticiSifresi);
        var projeler = new ProjeServisi(fabrika, oturum);
        var gorevler = new GorevServisi(fabrika, oturum);

        var projeId = await projeler.KaydetAsync(new ProjeKaydetDto { Kod = "dmn", Ad = "Dümen" });
        var gorevId = await gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "İlk görev", AtananId = oturum.KullaniciId });

        var gorev = await gorevler.GetirAsync(gorevId);
        gorev!.DurumAdi.ShouldBe("Yapılacak");
        (await projeler.ListeleAsync()).Single().Kod.ShouldBe("DMN");
        (await gorevler.BanaAtananlarAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Silinen_gorev_fiziksel_olarak_silinmez_ama_listede_gorunmez()
    {
        var (fabrika, oturum) = Hazirla();
        await new KimlikServisi(fabrika, new PasswordHasher<Kullanici>(), oturum)
            .GirisYapAsync("admin", VeritabaniHazirlayici.IlkYoneticiSifresi);
        var projeler = new ProjeServisi(fabrika, oturum);
        var gorevler = new GorevServisi(fabrika, oturum);
        var projeId = await projeler.KaydetAsync(new ProjeKaydetDto { Kod = "X", Ad = "X" });
        var gorevId = await gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "Silinecek" });

        await gorevler.SilAsync(gorevId);

        (await gorevler.ProjeGorevleriAsync(projeId)).ShouldBeEmpty();
        await using var db = fabrika.CreateDbContext();
        (await db.Gorevler.IgnoreQueryFilters().CountAsync()).ShouldBe(1);
    }
}
