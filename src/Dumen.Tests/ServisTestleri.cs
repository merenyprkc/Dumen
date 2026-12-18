using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Tests;

public class ServisTestleri
{
    [Fact]
    public async Task Kaydolan_kisi_giris_yapar_ama_ekibe_katilana_kadar_yetkisi_olmaz()
    {
        var t = await TestOrtami.HazirlaAsync(ekipKur: false);
        t.Oturum.Kapat();

        // Büyük harf ve e-postayla da girilebilir
        (await t.Kimlik.GirisYapAsync("BEN@test.com", TestOrtami.Sifre)).Basarili.ShouldBeTrue();
        t.Oturum.EkipId.ShouldBeNull();
        t.Oturum.YetkisiVarMi(Yetkiler.ProjeOlustur).ShouldBeFalse();
    }

    [Fact]
    public async Task Ayni_eposta_ya_da_kullanici_adiyla_ikinci_hesap_acilamaz()
    {
        var t = await TestOrtami.HazirlaAsync(ekipKur: false);
        (await t.Kimlik.KaydolAsync(new KayitDto("Başka", "BEN@test.com", "baska", TestOrtami.Sifre))).Basarili.ShouldBeFalse();
        (await t.Kimlik.KaydolAsync(new KayitDto("Başka", "baska@test.com", "Ben", TestOrtami.Sifre))).Basarili.ShouldBeFalse();
        (await t.Kimlik.KaydolAsync(new KayitDto("Başka", "baska@test.com", "baska", "kisa"))).Hata!.ShouldContain("8");
    }

    [Fact]
    public async Task Yanlis_sifre_bes_kez_girilince_hesap_kilitlenir()
    {
        var t = await TestOrtami.HazirlaAsync(ekipKur: false);

        for (var i = 0; i < 5; i++)
            (await t.Kimlik.GirisYapAsync("ben", "yanlis")).Basarili.ShouldBeFalse();

        var sonuc = await t.Kimlik.GirisYapAsync("ben", TestOrtami.Sifre);
        sonuc.Basarili.ShouldBeFalse();
        sonuc.Hata!.ShouldContain("kilitli");
    }

    [Fact]
    public async Task Uye_rolundeki_kisi_proje_olusturamaz()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.KisiEkleAsync("ali", "Ali Demir");
        await t.GirisAsync("ali");

        await Should.ThrowAsync<YetkiYokException>(() =>
            t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "A", Ad = "Deneme" }));
    }

    [Fact]
    public async Task Yeni_projeye_varsayilan_durumlar_eklenir_ve_gorev_ilk_duruma_duser()
    {
        var t = await TestOrtami.HazirlaAsync();

        var projeId = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "dmn", Ad = "Dümen" });
        var gorevId = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "İlk görev", AtananId = t.Ben });

        var gorev = await t.Gorevler.GetirAsync(gorevId);
        gorev!.DurumAdi.ShouldBe("Yapılacak");
        (await t.Projeler.ListeleAsync()).Single().Kod.ShouldBe("DMN");
        (await t.Gorevler.BanaAtananlarAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Silinen_gorev_fiziksel_olarak_silinmez_ama_listede_gorunmez()
    {
        var t = await TestOrtami.HazirlaAsync();
        var projeId = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "X", Ad = "X" });
        var gorevId = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "Silinecek" });

        await t.Gorevler.SilAsync(gorevId);

        (await t.Gorevler.ProjeGorevleriAsync(projeId)).ShouldBeEmpty();
        await using var db = t.Db.CreateDbContext();
        (await db.Gorevler.IgnoreQueryFilters().CountAsync()).ShouldBe(1);
    }
}
