using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Domain;
using Dumen.Infrastructure.Veri;
using Npgsql;

namespace Dumen.Tests;

/// <summary>Yetki yükseltme, eski oturum, ekipler arası okuma ve deneme sınırları.</summary>
public class GuvenlikTestleri
{
    private static async Task<(TestOrtami T, int Proje)> HazirlaAsync()
    {
        var t = await TestOrtami.HazirlaAsync();
        return (t, await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "P1", Ad = "Gizli", Butce = 5000 }));
    }

    /// <summary>Yalnızca verilen yetkileri olan özel bir rolle "ali"yi ekler ve onunla giriş yapar.</summary>
    private static async Task OzelRolleGirAsync(TestOrtami t, params string[] yetkiler)
    {
        await t.Ekip.RolKaydetAsync(new RolTaslakDto(0, "Özel", RolKapsami.TumEkip, yetkiler));
        await t.KisiEkleAsync("ali", "Ali Demir", "Özel");
        await t.GirisAsync("ali");
    }

    [Fact]
    public async Task Uye_yoneten_kendini_ya_da_baskasini_yonetici_yapamaz()
    {
        var (t, _) = await HazirlaAsync();
        await t.KisiEkleAsync("ayse", "Ayşe Yılmaz");
        await OzelRolleGirAsync(t, Yetkiler.UyeYonet);
        var e = await t.Ekip.GetirAsync();
        var yonetici = e.Roller.Single(r => r.YoneticiRoluMu).Id;
        var ozel = e.Roller.Single(r => r.Ad == "Özel").Id;
        var ayse = e.Uyeler.Single(u => u.AdSoyad == "Ayşe Yılmaz");
        var ben = e.Uyeler.Single(u => u.AdSoyad == "Eren Test");

        await Should.ThrowAsync<YetkiYokException>(() => t.Ekip.UyeyiGuncelleAsync(e.Uyeler.Single(u => u.BenMiyim).UyelikId, yonetici, null));
        await Should.ThrowAsync<YetkiYokException>(() => t.Ekip.UyeyiGuncelleAsync(ayse.UyelikId, yonetici, null));
        await Should.ThrowAsync<YetkiYokException>(() => t.Ekip.UyeyiGuncelleAsync(ben.UyelikId, ozel, null));
        await Should.ThrowAsync<YetkiYokException>(() => t.Ekip.UyeyiCikarAsync(ben.UyelikId));

        // Kendi yetkisini aşmayan işlemler yine yapılır
        await t.Ekip.UyeyiGuncelleAsync(ayse.UyelikId, ozel, null);
        await t.Ekip.UyeyiGuncelleAsync(ayse.UyelikId, e.Roller.Single(r => r.Ad == "Üye").Id, null);
        await t.Ekip.UyeyiCikarAsync(ayse.UyelikId);
    }

    [Fact]
    public async Task Rol_yoneten_kendinde_olmayan_yetkiyi_veremez()
    {
        var (t, _) = await HazirlaAsync();
        await OzelRolleGirAsync(t, Yetkiler.RolYonet, Yetkiler.YorumEkle);
        var ozel = (await t.Ekip.GetirAsync()).Roller.Single(r => r.Ad == "Özel");

        await Should.ThrowAsync<YetkiYokException>(() =>
            t.Ekip.RolKaydetAsync(new RolTaslakDto(ozel.Id, "Özel", ozel.Kapsam, [.. ozel.Yetkiler, Yetkiler.UyeYonet])));
        await Should.ThrowAsync<YetkiYokException>(() =>
            t.Ekip.RolKaydetAsync(new RolTaslakDto(0, "Yeni", RolKapsami.Kendisi, [Yetkiler.GorevSil])));
        await t.Ekip.RolKaydetAsync(new RolTaslakDto(0, "Yorumcu", RolKapsami.Kendisi, [Yetkiler.YorumEkle]));
    }

    [Fact]
    public async Task Yalnizca_istek_onaylayan_uye_rolu_verebilir_yonetici_veremez()
    {
        var (t, _) = await HazirlaAsync();
        await OzelRolleGirAsync(t, Yetkiler.UyeOnayla);
        await t.Kimlik.KaydolAsync(new KayitDto("Yeni Kisi", "yeni@test.com", "yeni", TestOrtami.Sifre));
        await t.Ekip.KatilAsync(t.DavetKodu);
        await t.GirisAsync("ali");
        var e = await t.Ekip.GetirAsync();
        var istek = e.Istekler.Single().UyelikId;

        await Should.ThrowAsync<YetkiYokException>(() => t.Ekip.IstegiYanitlaAsync(istek, true, e.Roller.Single(r => r.YoneticiRoluMu).Id));
        await t.Ekip.IstegiYanitlaAsync(istek, true);
    }

    [Fact]
    public async Task Ekipten_cikarilan_ya_da_rolu_dusurulen_acik_oturumla_kayit_yapamaz()
    {
        var (t, proje) = await HazirlaAsync();
        await t.KisiEkleAsync("ali", "Ali Demir", "Yönetici");
        await t.GirisAsync("ali");
        var gorev = new GorevKaydetDto { ProjeId = proje, Baslik = "x" };
        await t.Gorevler.KaydetAsync(gorev);

        await using (var db = t.Db.CreateDbContext())
        {
            var uye = db.Roller.Single(r => r.Ad == "Üye");
            db.EkipUyelikleri.Single(x => x.Kullanici.KullaniciAdi == "ali").Rol = uye;
            await db.SaveChangesAsync();
        }
        (await t.Ekip.OturumGuncelMiAsync()).ShouldBeFalse();
        await Should.ThrowAsync<YetkiYokException>(() => t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = proje, Baslik = "y" }));
        await Should.ThrowAsync<YetkiYokException>(() => t.Ekip.DavetKodunuYenileAsync());

        await t.Ekip.OturumuYenileAsync();
        (await t.Ekip.OturumGuncelMiAsync()).ShouldBeTrue();
        t.Oturum.RolAdi.ShouldBe("Üye");

        await using (var db = t.Db.CreateDbContext())
        {
            db.Remove(db.EkipUyelikleri.Single(x => x.Kullanici.KullaniciAdi == "ali"));
            await db.SaveChangesAsync();
        }
        (await t.Ekip.OturumGuncelMiAsync()).ShouldBeFalse();
        await t.Ekip.OturumuYenileAsync();
        t.Oturum.EkipId.ShouldBeNull();
    }

    [Fact]
    public async Task Baska_ekibin_proje_ayrintilari_numarayla_okunamaz()
    {
        var (t, proje) = await HazirlaAsync();
        await t.Detay.KilometretasiEkleAsync(proje, "Gizli tarih", DateTime.Today);
        (await t.Detay.DurumlariGetirAsync(proje)).Count.ShouldBe(4);
        (await t.Detay.KilometretaslariAsync(proje)).Count.ShouldBe(1);
        (await t.Projeler.UyeleriGetirAsync(proje)).Count.ShouldBe(1);

        await t.Kimlik.KaydolAsync(new KayitDto("Yabancı Biri", "y@test.com", "yabanci", TestOrtami.Sifre));
        await t.Ekip.KurAsync("Öteki");
        (await t.Detay.DurumlariGetirAsync(proje)).ShouldBeEmpty();
        (await t.Detay.KilometretaslariAsync(proje)).ShouldBeEmpty();
        (await t.Projeler.UyeleriGetirAsync(proje)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Butce_yetkisi_olmayan_butceyi_goremez_ve_kaydederken_silmez()
    {
        var (t, proje) = await HazirlaAsync();
        await OzelRolleGirAsync(t, Yetkiler.ProjeAyarYonet);
        (await t.Projeler.SecenekleriGetirAsync()).ButceGorur.ShouldBeFalse();
        (await t.Projeler.GetirAsync(proje))!.Butce.ShouldBeNull();
        await t.Projeler.KaydetAsync(new ProjeKaydetDto { Id = proje, Kod = "P1", Ad = "Yeni ad", SahibiId = t.Ben });

        await t.GirisAsync("ben");
        var p = (await t.Projeler.GetirAsync(proje))!;
        p.Ad.ShouldBe("Yeni ad");
        p.Butce.ShouldBe(5000);
    }

    [Fact]
    public async Task Cok_yanlis_davet_kodu_denenince_dogru_kod_da_bekletilir()
    {
        var (t, _) = await HazirlaAsync();
        await t.Kimlik.KaydolAsync(new KayitDto("Ali Demir", "ali@test.com", "ali", TestOrtami.Sifre));
        for (var i = 0; i < 5; i++)
            (await Should.ThrowAsync<ArgumentException>(() => t.Ekip.KatilAsync("DMN-0000000" + i))).Message.ShouldContain("bulunamadı");
        (await Should.ThrowAsync<ArgumentException>(() => t.Ekip.KatilAsync(t.DavetKodu))).Message.ShouldContain("Çok fazla");
    }

    [Fact]
    public async Task Giris_mesaji_hesabin_varligini_belli_etmez()
    {
        var (t, _) = await HazirlaAsync();
        var yok = await t.Kimlik.GirisYapAsync("boyle-biri-yok", "yanlis");
        var var_ = await t.Kimlik.GirisYapAsync("ben", "yanlis");
        yok.Hata.ShouldBe(var_.Hata);
    }

    [Fact]
    public async Task Sifre_degistirirken_bes_hatali_denemeden_sonra_kilitlenir()
    {
        var (t, _) = await HazirlaAsync();
        for (var i = 0; i < 5; i++)
            await Should.ThrowAsync<ArgumentException>(() => t.Kimlik.SifreDegistirAsync("yanlis", "YeniSifre1!"));
        (await Should.ThrowAsync<ArgumentException>(() => t.Kimlik.SifreDegistirAsync(TestOrtami.Sifre, "YeniSifre1!"))).Message.ShouldContain("kilitli");
    }

    [Fact]
    public void Supabase_baglantisinda_sunucu_kimligi_dogrulanir()
    {
        var b = new NpgsqlConnectionStringBuilder(BaglantiGuvenligi.Uygula(
            "Host=aws-1-eu-central-1.pooler.supabase.com;Username=u;Password=p;SSL Mode=Require;Trust Server Certificate=true"));
        b.SslMode.ShouldBe(SslMode.VerifyFull);
        File.Exists(b.RootCertificate).ShouldBeTrue();
        b.ConnectionString.ShouldNotContain("Trust");

        const string yerel = "Host=localhost;Database=dumen;Username=postgres";
        BaglantiGuvenligi.Uygula(yerel).ShouldBe(yerel);
    }
}
