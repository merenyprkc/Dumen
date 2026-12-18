using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Dumen.Tests;

public class GorevDetayTestleri
{
    private sealed class TestFabrikasi(DbContextOptions<DumenDbContext> o) : IDbContextFactory<DumenDbContext>
    {
        public DumenDbContext CreateDbContext() => new(o);
    }

    private int? _ben;

    private async Task<(GorevServisi Gorevler, GorevDetayServisi Detay, int ProjeId, IReadOnlyList<DurumDto> Durumlar)> HazirlaAsync()
    {
        var oturum = new MasaustuOturum();
        var options = new DbContextOptionsBuilder<DumenDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new DenetimInterceptor(oturum))
            .Options;
        var fabrika = new TestFabrikasi(options);
        var hasher = new PasswordHasher<Kullanici>();
        await new VeritabaniHazirlayici(fabrika, hasher, NullLogger<VeritabaniHazirlayici>.Instance).HazirlaAsync();
        (await new KimlikServisi(fabrika, hasher, oturum).GirisYapAsync("admin", "Dumen123!")).Basarili.ShouldBeTrue();

        _ben = oturum.KullaniciId;
        var projeId = await new ProjeServisi(fabrika, oturum).KaydetAsync(new ProjeKaydetDto { Kod = "T1", Ad = "Test" });
        var detay = new GorevDetayServisi(fabrika, oturum);
        return (new GorevServisi(fabrika, oturum), detay, projeId, await detay.DurumlariGetirAsync(projeId));
    }

    private static Task<int> GorevEkle(GorevServisi s, int projeId, string baslik) =>
        s.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = baslik });

    [Fact]
    public async Task Yeni_projede_dort_sutun_olur_ve_gorev_ilk_sutuna_duser()
    {
        var (gorevler, detay, projeId, durumlar) = await HazirlaAsync();
        durumlar.Select(d => d.Ad).ShouldBe(["Yapılacak", "Devam ediyor", "İncelemede", "Tamamlandı"]);

        await GorevEkle(gorevler, projeId, "A");
        var pano = await detay.PanoGetirAsync(projeId);
        pano.Single().Gorev.DurumId.ShouldBe(durumlar[0].Id);
    }

    [Fact]
    public async Task Tasima_sutunu_ve_sirayi_degistirir_tamamlandiya_tasinca_ilerleme_yuzde_yuz_olur()
    {
        var (gorevler, detay, projeId, durumlar) = await HazirlaAsync();
        var a = await GorevEkle(gorevler, projeId, "A");
        var b = await GorevEkle(gorevler, projeId, "B");
        var c = await GorevEkle(gorevler, projeId, "C");

        await detay.TasiAsync(a, durumlar[3].Id);
        await detay.TasiAsync(c, durumlar[0].Id, 0); // C en üste

        var pano = await detay.PanoGetirAsync(projeId);
        pano.Where(k => k.Gorev.DurumId == durumlar[0].Id).Select(k => k.Gorev.Baslik).ShouldBe(["C", "B"]);
        var tasinan = pano.Single(k => k.Gorev.Id == a).Gorev;
        tasinan.KapaliMi.ShouldBeTrue();
        tasinan.IlerlemeYuzde.ShouldBe(100);
    }

    [Fact]
    public async Task Silinen_gorev_geri_alinabilir()
    {
        var (gorevler, detay, projeId, _) = await HazirlaAsync();
        var a = await GorevEkle(gorevler, projeId, "A");

        await gorevler.SilAsync(a);
        (await detay.PanoGetirAsync(projeId)).ShouldBeEmpty();

        await detay.GeriYukleAsync(a);
        (await detay.PanoGetirAsync(projeId)).Single().Gorev.Id.ShouldBe(a);
    }

    [Fact]
    public async Task Kopya_alt_gorevleri_ve_etiketleriyle_olusur()
    {
        var (gorevler, detay, projeId, _) = await HazirlaAsync();
        var a = await GorevEkle(gorevler, projeId, "Rapor");
        var m = await detay.MaddeEkleAsync(a, "Taslak");
        await detay.MaddeEkleAsync(a, "Son okuma");
        await detay.MaddeAyarlaAsync(m, true);
        await detay.EtiketleriAyarlaAsync(a, ["Tasarım", "tasarım", " Acil "]);

        var kopyaId = await detay.KopyalaAsync(a);

        var kopya = (await detay.DetayGetirAsync(kopyaId))!;
        kopya.Ozet.Baslik.ShouldBe("Rapor (kopya)");
        kopya.Maddeler.Count.ShouldBe(2);
        kopya.Maddeler.Count(x => x.TamamlandiMi).ShouldBe(1);
        kopya.Etiketler.OrderBy(x => x).ShouldBe(["Acil", "Tasarım"]);
    }

    [Fact]
    public async Task Yorum_eklenir_ve_detayda_benim_olarak_gorunur()
    {
        var (gorevler, detay, projeId, _) = await HazirlaAsync();
        var a = await GorevEkle(gorevler, projeId, "A");

        await detay.YorumEkleAsync(a, "  Başladım  ");

        var d = (await detay.DetayGetirAsync(a))!;
        d.Yorumlar.Single().Icerik.ShouldBe("Başladım");
        d.Yorumlar.Single().BenimMi.ShouldBeTrue();
        (await detay.PanoGetirAsync(projeId)).Single().YorumSayisi.ShouldBe(1);
    }

    [Fact]
    public async Task Gorevlerim_yalnizca_bana_atananlari_proje_adiyla_getirir()
    {
        var (gorevler, detay, projeId, _) = await HazirlaAsync();
        await gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "Benim", AtananId = _ben });
        await GorevEkle(gorevler, projeId, "Kimsenin");

        var liste = await detay.GorevlerimAsync();
        liste.Single().Gorev.Baslik.ShouldBe("Benim");
        liste.Single().Gorev.ProjeAdi.ShouldBe("Test");
    }

    [Fact]
    public async Task Tarihler_birlikte_degisir_ters_tarih_reddedilir()
    {
        var (gorevler, detay, projeId, _) = await HazirlaAsync();
        var a = await GorevEkle(gorevler, projeId, "A");

        await detay.TarihleriAyarlaAsync(a, new DateTime(2027, 1, 5, 14, 0, 0), new DateTime(2027, 1, 9));
        var g = (await gorevler.GetirAsync(a))!;
        g.BaslangicTarihi.ShouldBe(new DateTime(2027, 1, 5));
        g.BitisTarihi.ShouldBe(new DateTime(2027, 1, 9));

        await Should.ThrowAsync<ArgumentException>(() => detay.TarihleriAyarlaAsync(a, new DateTime(2027, 1, 9), new DateTime(2027, 1, 5)));
    }

    [Fact]
    public async Task Kilometre_tasi_eklenir_tarihe_gore_listelenir_ve_silinir()
    {
        var (_, detay, projeId, _) = await HazirlaAsync();
        await detay.KilometretasiEkleAsync(projeId, "Teslim", new DateTime(2027, 2, 1));
        var ara = await detay.KilometretasiEkleAsync(projeId, "Ara sunum", new DateTime(2027, 1, 10));

        (await detay.KilometretaslariAsync(projeId)).Select(k => k.Ad).ShouldBe(["Ara sunum", "Teslim"]);
        await detay.KilometretasiSilAsync(ara);
        (await detay.KilometretaslariAsync(projeId)).Single().Ad.ShouldBe("Teslim");
    }
}
