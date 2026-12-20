using Dumen.Application.Dto;

namespace Dumen.Tests;

public class TakvimRaporTestleri
{
    private static readonly DateTime Bugun = DateTime.Today;

    private static async Task<(TestOrtami T, int P1, int P2, int Ali)> HazirlaAsync()
    {
        var t = await TestOrtami.HazirlaAsync();
        var ali = await t.KisiEkleAsync("ali", "Ali Demir");
        var p1 = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "P1", Ad = "Bir", BitisTarihi = Bugun.AddDays(10) });
        var p2 = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "P2", Ad = "İki" });
        return (t, p1, p2, ali);
    }

    private static Task<int> GorevAsync(TestOrtami t, int proje, string ad, int? gun, int? atanan = null) =>
        t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = proje, Baslik = ad, BitisTarihi = gun is { } g ? Bugun.AddDays(g) : null, AtananId = atanan });

    private static async Task BitirAsync(TestOrtami t, int proje, int gorev) =>
        await t.Detay.TasiAsync(gorev, (await t.Detay.DurumlariGetirAsync(proje)).Single(d => d.Ad == "Tamamlandı").Id);

    [Fact]
    public async Task Takvim_araliktaki_kayitlari_getirir_sinir_gunleri_dahildir()
    {
        var (t, p1, _, _) = await HazirlaAsync();
        await GorevAsync(t, p1, "önce", -1);
        await GorevAsync(t, p1, "ilk gün", 0);
        await GorevAsync(t, p1, "son gün", 10);
        await GorevAsync(t, p1, "sonra", 11);
        await GorevAsync(t, p1, "tarihsiz", null);
        await t.Detay.KilometretasiEkleAsync(p1, "Teslim", Bugun.AddDays(5));

        var takvim = await t.Takvim.GetirAsync(Bugun, Bugun.AddDays(10));

        takvim.Ogeler.Select(o => o.Baslik).ShouldBe(["ilk gün", "Teslim", "Bir", "son gün"]);
        takvim.TarihsizGorevler.Count.ShouldBe(1);
        takvim.Projeler.Select(p => p.Ad).ShouldBe(["Bir", "İki"]);
    }

    [Fact]
    public async Task Takvimde_gecikme_yalnizca_acik_gorevde_gorunur()
    {
        var (t, p1, _, _) = await HazirlaAsync();
        await GorevAsync(t, p1, "açık", -2);
        await BitirAsync(t, p1, await GorevAsync(t, p1, "biten", -2));

        var ogeler = (await t.Takvim.GetirAsync(Bugun.AddDays(-5), Bugun)).Ogeler;

        ogeler.Single(o => o.Baslik == "açık").GeciktiMi.ShouldBeTrue();
        ogeler.Single(o => o.Baslik == "biten").GeciktiMi.ShouldBeFalse();
    }

    [Fact]
    public async Task Uye_takvimde_ve_raporda_yalnizca_kendi_islerini_gorur()
    {
        var (t, p1, p2, ali) = await HazirlaAsync();
        await GorevAsync(t, p1, "alinin", 1, ali);
        await GorevAsync(t, p1, "benim", 1, t.Ben);
        await GorevAsync(t, p2, "gizli", 1, t.Ben);
        await t.Detay.KilometretasiEkleAsync(p2, "Gizli taş", Bugun.AddDays(1));
        await t.GirisAsync("ali");

        var takvim = await t.Takvim.GetirAsync(Bugun, Bugun.AddDays(3));
        takvim.Ogeler.Select(o => o.Baslik).ShouldBe(["alinin"]);
        takvim.Projeler.Select(p => p.Ad).ShouldBe(["Bir"]);

        var rapor = await t.Rapor.GetirAsync();
        rapor.Projeler.Select(p => p.Ad).ShouldBe(["Bir"]);
        rapor.Gorevler.Select(g => g.Baslik).ShouldBe(["alinin"]);
    }

    [Fact]
    public async Task Arsivdeki_proje_takvimde_ve_raporda_yoktur()
    {
        var (t, p1, _, _) = await HazirlaAsync();
        await GorevAsync(t, p1, "x", 1);
        await t.Projeler.ArsivleAsync(p1, true);

        (await t.Takvim.GetirAsync(Bugun, Bugun.AddDays(30))).Ogeler.ShouldBeEmpty();
        (await t.Rapor.GetirAsync()).Gorevler.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rapor_sayilari_ve_is_yuku_dogru_hesaplanir()
    {
        var (t, p1, p2, ali) = await HazirlaAsync();
        await GorevAsync(t, p1, "geciken", -3, ali);
        await GorevAsync(t, p1, "bugün", 0, ali);
        await GorevAsync(t, p1, "yedinci gün", 7, t.Ben);
        await GorevAsync(t, p1, "uzak", 8);
        await BitirAsync(t, p1, await GorevAsync(t, p1, "biten", -1, t.Ben));
        await GorevAsync(t, p2, "diğer", null, t.Ben);

        var veri = await t.Rapor.GetirAsync();
        var r = veri.Hesapla();

        (r.Toplam, r.Biten, r.Acik, r.Geciken, r.YediGunIcinde, r.TamamlanmaYuzde).ShouldBe((6, 1, 5, 1, 2, 16));
        r.Durumlar.ShouldBe([new DurumSayisi("Yapılacak", 5), new DurumSayisi("Tamamlandı", 1)]);
        r.IsYuku.ShouldBe([new IsYukuDto(ali, "Ali Demir", 2, 1), new IsYukuDto(t.Ben, "Eren Test", 2, 0), new IsYukuDto(null, RaporDto.Atanmamis, 1, 0)]);
        r.Gecikenler.Select(g => g.Baslik).ShouldBe(["geciken"]);

        var ikinci = veri.Hesapla(p2);
        (ikinci.Toplam, ikinci.Geciken, ikinci.Projeler.Single().Ad).ShouldBe((1, 0, "İki"));
    }

    [Fact]
    public async Task Hic_gorev_yokken_rapor_bos_ama_hatasizdir()
    {
        var t = await TestOrtami.HazirlaAsync();
        var r = (await t.Rapor.GetirAsync()).Hesapla();
        (r.Toplam, r.TamamlanmaYuzde, r.IsYuku.Count, r.Durumlar.Count).ShouldBe((0, 0, 0, 0));
    }
}
