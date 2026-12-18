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
    /// <summary>Ben (Yönetici) + Ali, Ayşe, Veli (Üye) ve örnek veri.</summary>
    private static async Task<TestOrtami> OrnekliAsync()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.KisiEkleAsync("ali", "Ali Demir");
        await t.KisiEkleAsync("ayse", "Ayşe Yılmaz");
        await t.KisiEkleAsync("veli", "Veli Kaya");
        (await t.OrnekVeri.EkleAsync()).ShouldBeTrue();
        return t;
    }

    [Fact]
    public async Task Yonetici_tum_proje_ve_alt_ekipleri_gorur()
    {
        var t = await OrnekliAsync();

        var panel = await t.Panel.GetirAsync();

        panel.TumunuGorebilir.ShouldBeTrue();
        panel.Projeler.Count.ShouldBe(3);
        panel.Ekipler.Count.ShouldBe(3);
        panel.Kartlar.AktifProje.ShouldBe(3);
    }

    [Fact]
    public async Task Uye_yalnizca_kendi_proje_alt_ekip_ve_gorevlerini_gorur()
    {
        var t = await OrnekliAsync();
        var ekip = await t.Ekip.GetirAsync();
        var ali = ekip.Uyeler.Single(u => u.AdSoyad == "Ali Demir");
        await t.Ekip.UyeyiGuncelleAsync(ali.UyelikId, ali.RolId, ekip.AltEkipler.Single(a => a.Ad == "Yazılım").Id);
        await t.GirisAsync("ali");

        var panel = await t.Panel.GetirAsync();

        panel.TumunuGorebilir.ShouldBeFalse();
        panel.Projeler.Select(p => p.Kod).OrderBy(k => k).ShouldBe(["ORN-DMN", "ORN-MOB"]);
        panel.Ekipler.Select(e => e.Ad).ShouldBe(["Yazılım"]);
        panel.Gorevler.ShouldAllBe(g => g.AtananId == t.Oturum.KullaniciId);
    }

    [Fact]
    public async Task Kartlar_acik_geciken_ve_biten_gorevleri_dogru_sayar()
    {
        var t = await OrnekliAsync();

        var panel = await t.Panel.GetirAsync();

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
        var t = await OrnekliAsync();

        var panel = await t.Panel.GetirAsync();

        panel.YaklasanTarihler.ShouldContain(t => t.Tur == YaklasanTarihTuru.Kilometretasi);
        panel.YaklasanTarihler.Select(t => t.Tarih).ShouldBe(panel.YaklasanTarihler.Select(t => t.Tarih).Order());
        panel.SonEtkinlikler.ShouldNotBeEmpty();
        panel.SonEtkinlikler.ShouldNotContain(e => e.Kisi == "Biri");
    }

    [Fact]
    public async Task Ornek_veri_ikinci_kez_eklenmez_ve_yetkisiz_kullanici_ekleyemez()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.KisiEkleAsync("ayse", "Ayşe Yılmaz");
        (await t.OrnekVeri.EkleAsync()).ShouldBeTrue();
        (await t.OrnekVeri.EkleAsync()).ShouldBeFalse();

        await t.GirisAsync("ayse");
        await Should.ThrowAsync<YetkiYokException>(() => t.OrnekVeri.EkleAsync());
    }

    [Fact]
    public async Task Bos_veritabaninda_panel_bos_doner()
    {
        var t = await TestOrtami.HazirlaAsync();

        var panel = await t.Panel.GetirAsync();

        panel.BosMu.ShouldBeTrue();
        panel.KisaOzet().ShouldContain("açık görev yok");
    }
}
