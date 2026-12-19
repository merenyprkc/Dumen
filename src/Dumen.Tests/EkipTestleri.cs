using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Domain;
using Dumen.Infrastructure.Servisler;

namespace Dumen.Tests;

public class EkipTestleri
{
    [Fact]
    public async Task Ekibi_kuran_yonetici_olur_ve_varsayilan_roller_gelir()
    {
        var t = await TestOrtami.HazirlaAsync();

        var ekip = await t.Ekip.GetirAsync();
        ekip.Roller.Select(r => r.Ad).ShouldBe(["Yönetici", "Ekip Lideri", "Üye"]);
        ekip.Roller[0].YoneticiRoluMu.ShouldBeTrue();
        ekip.DavetKodu.ShouldMatch("^DMN-[A-Z0-9]{8}$");
        t.Oturum.RolAdi.ShouldBe("Yönetici");
        t.Oturum.Kapsam.ShouldBe(RolKapsami.TumEkip);
        Yetkiler.Tumu.ShouldAllBe(y => t.Oturum.YetkisiVarMi(y.Kod));
    }

    [Fact]
    public async Task Kendi_rolleriyle_kurulan_ekipte_ilk_rol_tam_yetkili_yonetici_olur()
    {
        var t = await TestOrtami.HazirlaAsync(ekipKur: false);
        await t.Ekip.KurAsync("Kulüp",
        [
            new RolTaslakDto(0, "Başkan", RolKapsami.Kendisi, [], YoneticiRoluMu: true),
            new RolTaslakDto(0, "Gönüllü", RolKapsami.Kendisi, [Yetkiler.YorumEkle]),
        ]);

        t.Oturum.RolAdi.ShouldBe("Başkan");
        t.Oturum.Kapsam.ShouldBe(RolKapsami.TumEkip);
        t.Oturum.YetkisiVarMi(Yetkiler.RolYonet).ShouldBeTrue();
        (await t.Ekip.GetirAsync()).Roller.Single(r => r.Ad == "Gönüllü").Yetkiler.ShouldBe([Yetkiler.YorumEkle]);
    }

    [Fact]
    public async Task Kodla_katilan_onaylanana_kadar_ekibe_giremez_onaydan_sonra_uye_olur()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.Kimlik.KaydolAsync(new KayitDto("Ali Demir", "ali@test.com", "ali", TestOrtami.Sifre));

        // Kod küçük harfle ve tiresiz yazılsa da bulunur
        (await t.Ekip.KatilAsync(t.DavetKodu.Replace("-", "").ToLowerInvariant())).ShouldBe("Test ekibi");
        (await t.Ekip.BekleyenIstegimAsync())!.EkipAdi.ShouldBe("Test ekibi");
        await Should.ThrowAsync<ArgumentException>(() => t.Ekip.KatilAsync(t.DavetKodu));
        t.Oturum.EkipId.ShouldBeNull();

        await t.GirisAsync("ben");
        (await t.Ekip.BekleyenIstekSayisiAsync()).ShouldBe(1);
        var istek = (await t.Ekip.GetirAsync()).Istekler.Single();
        await t.Ekip.IstegiYanitlaAsync(istek.UyelikId, true);

        await t.GirisAsync("ali");
        t.Oturum.EkipAdi.ShouldBe("Test ekibi");
        t.Oturum.RolAdi.ShouldBe("Üye"); // rol seçilmezse en kısıtlı rol
        (await t.Ekip.BekleyenIstegimAsync()).ShouldBeNull();
    }

    [Fact]
    public async Task Reddedilen_istek_ekibe_sokmaz_ama_yeniden_istek_gonderilebilir()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.Kimlik.KaydolAsync(new KayitDto("Ali Demir", "ali@test.com", "ali", TestOrtami.Sifre));
        await t.Ekip.KatilAsync(t.DavetKodu);
        await t.GirisAsync("ben");
        await t.Ekip.IstegiYanitlaAsync((await t.Ekip.GetirAsync()).Istekler.Single().UyelikId, false);

        await t.GirisAsync("ali");
        t.Oturum.EkipId.ShouldBeNull();
        await t.Ekip.KatilAsync(t.DavetKodu);
        (await t.Ekip.BekleyenIstegimAsync()).ShouldNotBeNull();
    }

    [Fact]
    public async Task Yanlis_kod_ve_yetkisiz_onay_reddedilir()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.KisiEkleAsync("ali", "Ali Demir");
        await Should.ThrowAsync<ArgumentException>(() => t.Ekip.KatilAsync("DMN-0000"));

        await t.Kimlik.KaydolAsync(new KayitDto("Veli Kaya", "veli@test.com", "veli", TestOrtami.Sifre));
        await t.Ekip.KatilAsync(t.DavetKodu);
        await t.GirisAsync("ben");
        var istek = (await t.Ekip.GetirAsync()).Istekler.Single();

        await t.GirisAsync("ali");
        await Should.ThrowAsync<YetkiYokException>(() => t.Ekip.IstegiYanitlaAsync(istek.UyelikId, true));
    }

    [Fact]
    public async Task Uye_yalnizca_kendi_gorevlerini_gorur_ve_yalnizca_durumunu_degistirir()
    {
        var t = await TestOrtami.HazirlaAsync();
        var ali = await t.KisiEkleAsync("ali", "Ali Demir");
        var projeId = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "P", Ad = "Proje" });
        var benim = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "Benim", AtananId = t.Ben });
        var onun = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "Ali'nin", AtananId = ali });
        var durumlar = await t.Detay.DurumlariGetirAsync(projeId);

        await t.GirisAsync("ali");
        (await t.Detay.PanoGetirAsync(projeId)).Select(k => k.Gorev.Id).ShouldBe([onun]);
        (await t.Detay.DetayGetirAsync(benim)).ShouldBeNull();

        await t.Detay.TasiAsync(onun, durumlar[1].Id);
        await Should.ThrowAsync<YetkiYokException>(() => t.Detay.OncelikAyarlaAsync(onun, Oncelik.Acil));
        await Should.ThrowAsync<YetkiYokException>(() =>
            t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "Yeni" }));
    }

    [Fact]
    public async Task Ekip_lideri_yalnizca_kendi_alt_ekibinin_gorevlerini_yonetir()
    {
        var t = await TestOrtami.HazirlaAsync();
        var lider = await t.KisiEkleAsync("lider", "Lale Lider", "Ekip Lideri", "Tasarım");
        var tasarimci = await t.KisiEkleAsync("ayse", "Ayşe Yılmaz", "Üye", "Tasarım");
        var yazilimci = await t.KisiEkleAsync("ali", "Ali Demir", "Üye", "Yazılım");
        var projeId = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "P", Ad = "Proje" });
        var tasarimGorevi = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "Logo", AtananId = tasarimci });
        var yazilimGorevi = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "API", AtananId = yazilimci });

        await t.GirisAsync("lider");
        t.Oturum.Kapsam.ShouldBe(RolKapsami.AltEkip);
        (await t.Detay.PanoGetirAsync(projeId)).Count.ShouldBe(2); // hepsini görür

        await t.Detay.OncelikAyarlaAsync(tasarimGorevi, Oncelik.Acil);
        await t.Detay.AtaAsync(tasarimGorevi, lider);
        await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = projeId, Baslik = "Afiş", AtananId = tasarimci });
        await Should.ThrowAsync<YetkiYokException>(() => t.Detay.OncelikAyarlaAsync(yazilimGorevi, Oncelik.Acil));
        await Should.ThrowAsync<YetkiYokException>(() => t.Detay.AtaAsync(tasarimGorevi, yazilimci));
        await Should.ThrowAsync<YetkiYokException>(() => t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "Y", Ad = "Yeni" }));
    }

    [Fact]
    public async Task Baska_ekibin_projeleri_gorunmez()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "GIZLI", Ad = "Gizli" });

        await t.Kimlik.KaydolAsync(new KayitDto("Başka Biri", "baska@test.com", "baska", TestOrtami.Sifre));
        await t.Ekip.KurAsync("Başka ekip");

        (await t.Projeler.ListeleAsync()).ShouldBeEmpty();
        // Aynı proje kodu başka ekipte kullanılabilir
        await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "GIZLI", Ad = "Benim" });
        (await t.Projeler.SecenekleriGetirAsync()).Kullanicilar.Select(k => k.Ad).ShouldBe(["Başka Biri"]);
    }

    [Fact]
    public async Task Son_yonetici_rolunden_cikarilamaz_ve_kullanilan_rol_silinemez()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.KisiEkleAsync("ali", "Ali Demir");
        var ekip = await t.Ekip.GetirAsync();
        var ben = ekip.Uyeler.Single(u => u.BenMiyim);
        var uyeRolu = ekip.Roller.Single(r => r.Ad == "Üye");

        await Should.ThrowAsync<ArgumentException>(() => t.Ekip.UyeyiGuncelleAsync(ben.UyelikId, uyeRolu.Id, null));
        await Should.ThrowAsync<ArgumentException>(() => t.Ekip.UyeyiCikarAsync(ben.UyelikId));
        await Should.ThrowAsync<ArgumentException>(() => t.Ekip.RolSilAsync(uyeRolu.Id));
        await Should.ThrowAsync<ArgumentException>(() => t.Ekip.RolSilAsync(ekip.Roller.Single(r => r.YoneticiRoluMu).Id));
        await t.Ekip.RolSilAsync(ekip.Roller.Single(r => r.Ad == "Ekip Lideri").Id);
    }

    [Fact]
    public async Task Rol_yetkileri_degisince_uyenin_yetkileri_de_degisir()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.KisiEkleAsync("ali", "Ali Demir");
        var uye = (await t.Ekip.GetirAsync()).Roller.Single(r => r.Ad == "Üye");
        await t.Ekip.RolKaydetAsync(new RolTaslakDto(uye.Id, "Üye", RolKapsami.Kendisi, [.. uye.Yetkiler, Yetkiler.YorumEkle]));

        await t.GirisAsync("ali");
        t.Oturum.YetkisiVarMi(Yetkiler.YorumEkle).ShouldBeTrue();
    }

    [Fact]
    public async Task Davet_kodu_yenilenince_eski_kod_gecmez()
    {
        var t = await TestOrtami.HazirlaAsync();
        var eski = t.DavetKodu;
        var yeni = await t.Ekip.DavetKodunuYenileAsync();
        yeni.ShouldNotBe(eski);

        await t.Kimlik.KaydolAsync(new KayitDto("Ali Demir", "ali@test.com", "ali", TestOrtami.Sifre));
        await Should.ThrowAsync<ArgumentException>(() => t.Ekip.KatilAsync(eski));
        await t.Ekip.KatilAsync(yeni);
    }

    [Fact]
    public void Davet_kodu_yazimi_duzeltilir()
    {
        EkipServisi.KoduDuzelt(" dmn 4k7p9xwb ").ShouldBe("DMN-4K7P9XWB");
        EkipServisi.KoduDuzelt("DMN-4K7P").ShouldBe("DMN-4K7P");
    }

    [Fact]
    public async Task Uyeler_role_gore_siralanir()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.KisiEkleAsync("aaa", "Aaa Üye");
        await t.KisiEkleAsync("bbb", "Bbb Lider", "Ekip Lideri", "Tasarım");
        var uyeler = (await t.Ekip.GetirAsync()).Uyeler;
        uyeler.Select(u => u.RolAdi).ShouldBe(["Yönetici", "Ekip Lideri", "Üye"]);
    }

    [Fact]
    public async Task Birden_fazla_ekipte_olunur_ve_ekipler_arasinda_gecilir()
    {
        var t = await TestOrtami.HazirlaAsync();
        var ilk = t.Oturum.EkipId!.Value;
        await t.KisiEkleAsync("aaa", "Aaa Üye");
        var ikinci = await t.Ekip.KurAsync("İkinci ekip");
        t.Oturum.EkipId.ShouldBe(ikinci);
        t.Oturum.RolAdi.ShouldBe("Yönetici");
        (await t.Ekip.EkiplerimAsync()).Count.ShouldBe(2);

        // Başka bir kişinin kurduğu iki ekibe istek: ikisi de bekler
        await t.GirisAsync("aaa");
        await t.Ekip.KurAsync("A ekibi");
        var kod1 = (await t.Ekip.GetirAsync()).DavetKodu;
        await t.Ekip.KurAsync("B ekibi");
        var kod2 = (await t.Ekip.GetirAsync()).DavetKodu;
        await t.GirisAsync("ben");
        await t.Ekip.KatilAsync(kod1);
        await t.Ekip.KatilAsync(kod2);
        (await t.Ekip.BekleyenIsteklerimAsync()).Select(b => b.EkipAdi).ShouldBe(["A ekibi", "B ekibi"]);

        // Geçişte o ekibin rolü yüklenir; projeler ekibe göre ayrılır
        await t.Ekip.EkibeGecAsync(ilk);
        t.Oturum.EkipAdi.ShouldBe("Test ekibi");
        (await t.Ekip.EkiplerimAsync()).Select(e => e.Ad).ShouldBe(["İkinci ekip", "Test ekibi"]);
    }

    [Fact]
    public async Task Ekipten_ayrilinca_diger_ekibe_gecilir()
    {
        var t = await TestOrtami.HazirlaAsync();
        var ilk = t.Oturum.EkipId!.Value;
        await t.KisiEkleAsync("aaa", "Aaa Üye", "Yönetici");
        await t.Ekip.KurAsync("İkinci ekip");
        await t.Ekip.EkibeGecAsync(ilk);
        var ben = (await t.Ekip.GetirAsync()).Uyeler.Single(u => u.BenMiyim);
        await t.Ekip.UyeyiCikarAsync(ben.UyelikId);
        t.Oturum.EkipAdi.ShouldBe("İkinci ekip");
        (await t.Ekip.EkiplerimAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Katilma_istegi_butun_ekiplerde_yalniz_onay_yetkisi_olana_bildirilir()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.KisiEkleAsync("uye", "Uye Kisi");
        await t.Ekip.KurAsync("İkinci ekip"); // seçili ekip artık bu; istek ilk ekibe gelecek

        (await t.Kimlik.KaydolAsync(new KayitDto("Yeni Kisi", "yeni@test.com", "yeni", TestOrtami.Sifre))).Basarili.ShouldBeTrue();
        await t.Ekip.KatilAsync(t.DavetKodu);
        (await t.Ekip.OnayimiBekleyenlerAsync()).ShouldBeEmpty(); // isteği gönderen görmez

        await t.GirisAsync("uye");
        (await t.Ekip.OnayimiBekleyenlerAsync()).ShouldBeEmpty(); // Üye rolünün yetkisi yok

        await t.GirisAsync("ben");
        t.Oturum.EkipAdi.ShouldBe("İkinci ekip");
        var istek = (await t.Ekip.OnayimiBekleyenlerAsync()).ShouldHaveSingleItem();
        istek.AdSoyad.ShouldBe("Yeni Kisi");
        istek.EkipAdi.ShouldBe("Test ekibi");

        await t.Ekip.EkibeGecAsync(istek.EkipId);
        await t.Ekip.IstegiYanitlaAsync(istek.UyelikId, true);
        (await t.Ekip.OnayimiBekleyenlerAsync()).ShouldBeEmpty();
    }
}
