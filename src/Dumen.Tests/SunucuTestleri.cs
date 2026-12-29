using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Application.Sunucu;
using Dumen.Domain;
using Dumen.Infrastructure.Veri;
using Dumen.Istemci;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dumen.Tests;

/// <summary>Masaüstünün servis vekilleri ile gerçek sunucu, aralarında HTTP ile birlikte denenir (veritabanı bellekte).</summary>
public sealed class SunucuTestleri : IDisposable
{
    private readonly WebApplicationFactory<Program> _sunucu;
    private readonly SahteEposta _eposta = new();

    public SunucuTestleri()
    {
        var ad = Guid.NewGuid().ToString();
        _sunucu = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Dumen", "Host=yok.invalid;Username=x;Password=x");
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<IEpostaGonderici>();
                s.AddSingleton<IEpostaGonderici>(_eposta);
                s.RemoveAll<IDbContextFactory<DumenDbContext>>();
                s.RemoveAll<DbContextOptions<DumenDbContext>>();
                s.RemoveAll<IDbContextOptionsConfiguration<DumenDbContext>>();
                s.AddDbContextFactory<DumenDbContext>((sp, o) => o.UseInMemoryDatabase(ad)
                    .AddInterceptors(sp.GetRequiredService<DenetimInterceptor>()), ServiceLifetime.Scoped);
            });
        });
    }

    public void Dispose() => _sunucu.Dispose();

    /// <summary>Bir bilgisayardaki Dümen.</summary>
    private sealed class Bilgisayar(HttpClient http)
    {
        public HttpClient Http => http;
        public MasaustuOturum Oturum { get; } = new();
        public SunucuBaglantisi Baglanti => field ??= new SunucuBaglantisi(http, Oturum);
        public T Servis<T>() where T : class => SunucuVekili.Olustur<T>(Baglanti, Oturum);
        public IKimlikServisi Kimlik => Servis<IKimlikServisi>();
        public IEkipServisi Ekip => Servis<IEkipServisi>();
        public IProjeServisi Projeler => Servis<IProjeServisi>();
        public IGorevServisi Gorevler => Servis<IGorevServisi>();

        public async Task KaydolAsync(string ad) =>
            (await Kimlik.KaydolAsync(new KayitDto(ad + " Test", ad + "@test.com", ad, TestOrtami.Sifre))).Basarili.ShouldBeTrue();
        public async Task GirAsync(string ad) => (await Kimlik.GirisYapAsync(ad, TestOrtami.Sifre)).Basarili.ShouldBeTrue();
    }

    private Bilgisayar Yeni() => new(_sunucu.CreateClient());

    [Fact]
    public void Butun_metotlar_sunucudan_cagrilabilir_bicimdedir()
    {
        foreach (var m in Sozlesme.Servisler.SelectMany(s => s.GetMethods()))
        {
            typeof(Task).IsAssignableFrom(m.ReturnType).ShouldBeTrue($"{m.DeclaringType!.Name}.{m.Name} Task döndürmeli");
            m.GetParameters()[^1].ParameterType.ShouldBe(typeof(CancellationToken), $"{m.DeclaringType!.Name}.{m.Name}");
        }
        // Girişsiz çağrılabilen metot eklenirse bilerek eklenmiş olsun
        Sozlesme.Servisler.SelectMany(s => s.GetMethods()).Where(m => m.IsDefined(typeof(GirisGerekmezAttribute))).Select(m => m.Name)
            .ShouldBe(["GirisYapAsync", "KaydolAsync", "SifreKoduGonderAsync", "SifreSifirlaAsync"]);
    }

    [Fact]
    public async Task Kayit_ekip_proje_gorev_ve_ekranlar_sunucu_uzerinden_calisir()
    {
        var b = Yeni();
        await b.Baglanti.UyandirAsync();
        await b.KaydolAsync("ben");
        b.Oturum.AdSoyad.ShouldBe("ben Test");
        b.Oturum.EkipId.ShouldBeNull();
        await b.Ekip.KurAsync("Ekip");
        b.Oturum.EkipAdi.ShouldBe("Ekip");
        b.Oturum.YetkisiVarMi(Yetkiler.ProjeOlustur).ShouldBeTrue();

        var bitis = new DateTime(2026, 12, 31, 17, 30, 0);
        var p = await b.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "p1", Ad = "Proje İĞŞ", Butce = 12.5m, BitisTarihi = bitis });
        var proje = (await b.Projeler.GetirAsync(p)).ShouldNotBeNull();
        (proje.Ad, proje.Butce, proje.BitisTarihi).ShouldBe(("Proje İĞŞ", 12.5m, bitis));
        (await b.Projeler.GetirAsync(999)).ShouldBeNull();

        var g = await b.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = p, Baslik = "Görev", AtananId = b.Oturum.KullaniciId, BitisTarihi = DateTime.Today.AddDays(-1) });
        (await b.Gorevler.BanaAtananlarAsync()).Single().GeciktiMi.ShouldBeTrue();
        var detay = b.Servis<IGorevDetayServisi>();
        await detay.EtiketleriAyarlaAsync(g, ["acil", "tasarım"]);
        await detay.AtaAsync(g, null);
        var d = (await detay.DetayGetirAsync(g)).ShouldNotBeNull();
        d.Etiketler.ShouldBe(["acil", "tasarım"], ignoreOrder: true);
        d.Ozet.AtananId.ShouldBeNull();
        (await detay.PanoGetirAsync(p)).Count.ShouldBe(1);
        (await b.Servis<IRaporServisi>().GetirAsync()).Hesapla().Toplam.ShouldBe(1);
        (await b.Servis<ITakvimServisi>().GetirAsync(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31))).Ogeler.ShouldContain(o => o.Tur == TakvimOgeTuru.ProjeBitisi);
        (await b.Servis<IPanelServisi>().GetirAsync()).Projeler.Count.ShouldBe(1);
        await b.Servis<IAyarServisi>().TemaKaydetAsync("koyu");
        (await b.Servis<IAyarServisi>().TemaGetirAsync()).ShouldBe("koyu");
    }

    [Fact]
    public async Task Servis_mesajlari_ayni_hata_turuyle_gelir()
    {
        var b = Yeni();
        (await b.Kimlik.GirisYapAsync("yok", "yanlis")).Basarili.ShouldBeFalse();
        b.Oturum.GirisYapildiMi.ShouldBeFalse();
        await b.KaydolAsync("ben");
        (await Should.ThrowAsync<ArgumentException>(() => b.Ekip.KurAsync(" "))).Message.ShouldBe("Ekibin adı boş olamaz.");
        (await Should.ThrowAsync<InvalidOperationException>(() => b.Ekip.GetirAsync())).Message.ShouldContain("ekibe katılmalısınız");
        await b.Ekip.KurAsync("Ekip");
        (await Should.ThrowAsync<InvalidOperationException>(() => b.Gorevler.SilAsync(999))).Message.ShouldBe("Kayıt bulunamadı; silinmiş olabilir.");

        await b.Ekip.RolKaydetAsync(new RolTaslakDto(0, "İzleyen", RolKapsami.TumEkip, []));
        var ali = Yeni();
        await ali.KaydolAsync("ali");
        var ekip = await b.Ekip.GetirAsync();
        await ali.Ekip.KatilAsync(ekip.DavetKodu);
        await b.Ekip.IstegiYanitlaAsync((await b.Ekip.GetirAsync()).Istekler.Single().UyelikId, true, ekip.Roller.Single(r => r.Ad == "Üye").Id);
        await ali.Ekip.OturumuYenileAsync();
        (await Should.ThrowAsync<YetkiYokException>(() => ali.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "x", Ad = "x" })))
            .YetkiKodu.ShouldBe(Yetkiler.ProjeOlustur);
    }

    [Fact]
    public async Task Girissiz_ve_gecersiz_anahtarla_hicbir_servis_calismaz()
    {
        var http = _sunucu.CreateClient();
        foreach (var (servis, metot) in Sozlesme.Servisler.SelectMany(s => s.GetMethods(), (s, m) => (Sozlesme.ServisAdi(s), m)))
        {
            if (metot.IsDefined(typeof(GirisGerekmezAttribute))) continue;
            (await http.PostAsJsonAsync($"/api/{servis}/{metot.Name}", new { })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized, $"{servis}/{metot.Name}");
        }
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new string('a', 64));
        (await http.PostAsJsonAsync("/api/ProjeServisi/ListeleAsync", new { })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Listede olmayan servisler ve nesne metotları dışarı açılmaz
        foreach (var yol in new[] { "VeritabaniHazirlayici/HazirlaAsync", "DosyaDeposu/SilAsync", "ProjeServisi/GetType", "ProjeServisi/ToString" })
            (await http.PostAsJsonAsync("/api/" + yol, new { })).StatusCode.ShouldBe(HttpStatusCode.NotFound, yol);
    }

    [Fact]
    public async Task Cikis_yapilan_ve_sifresi_degisen_oturum_kapanir()
    {
        var b = Yeni();
        await b.KaydolAsync("ben");
        await b.Ekip.KurAsync("Ekip");
        var ikinci = Yeni();
        await ikinci.GirAsync("ben");
        ikinci.Oturum.EkipAdi.ShouldBe("Ekip");

        await b.Kimlik.SifreDegistirAsync(TestOrtami.Sifre, "YeniSifre1!");
        (await b.Projeler.ListeleAsync()).ShouldBeEmpty(); // değiştiren bilgisayar açık kalır
        (await Should.ThrowAsync<SunucuException>(() => ikinci.Projeler.ListeleAsync())).Message.ShouldContain("süresi doldu");

        await b.Baglanti.CikisYapAsync();
        b.Oturum.GirisYapildiMi.ShouldBeFalse();
        await using var db = await _sunucu.Services.CreateScope().ServiceProvider.GetRequiredService<IDbContextFactory<DumenDbContext>>().CreateDbContextAsync();
        (await db.OturumAnahtarlari.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Sifresini_unutan_kodla_girer_ve_eski_oturumlar_kapanir()
    {
        var eski = Yeni();
        await eski.KaydolAsync("ben");
        await eski.Ekip.KurAsync("Ekip");

        var b = Yeni();
        await b.Kimlik.SifreKoduGonderAsync("ben@test.com");
        (await b.Kimlik.SifreSifirlaAsync("ben@test.com", _eposta.Gidenler.Single().Kod, "YeniSifre1!")).Basarili.ShouldBeTrue();
        b.Oturum.EkipAdi.ShouldBe("Ekip");
        (await b.Projeler.ListeleAsync()).ShouldBeEmpty();
        (await Should.ThrowAsync<SunucuException>(() => eski.Projeler.ListeleAsync())).Message.ShouldContain("süresi doldu");
    }

    [Fact]
    public async Task Ekip_basligi_degistirilerek_baska_ekibe_girilemez_ve_cikarilan_uye_durdurulur()
    {
        var b = Yeni();
        await b.KaydolAsync("ben");
        await b.Ekip.KurAsync("Gizli");
        await b.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "G", Ad = "Gizli proje" });
        var gizli = b.Oturum.EkipId!.Value;

        var ali = Yeni();
        await ali.KaydolAsync("ali");
        await ali.Ekip.KurAsync("Öteki");
        var kendi = ali.Oturum.Bilgi(false);

        // Bellekteki oturumu değiştirmek yetmez: sunucu üyeliği veritabanından okur
        ali.Oturum.Uygula(kendi with { EkipId = gizli });
        await Should.ThrowAsync<YetkiYokException>(() => ali.Projeler.ListeleAsync());
        (await ali.Ekip.OturumGuncelMiAsync()).ShouldBeFalse();
        await Should.ThrowAsync<ArgumentException>(() => ali.Ekip.EkibeGecAsync(gizli));
        ali.Oturum.Uygula(kendi);

        await ali.Ekip.KatilAsync((await b.Ekip.GetirAsync()).DavetKodu);
        var istek = (await b.Ekip.GetirAsync()).Istekler.Single();
        await b.Ekip.IstegiYanitlaAsync(istek.UyelikId, true);
        await ali.Ekip.EkibeGecAsync(gizli);
        (await ali.Ekip.OturumGuncelMiAsync()).ShouldBeTrue();
        await b.Ekip.UyeyiCikarAsync(istek.UyelikId);
        await Should.ThrowAsync<YetkiYokException>(() => ali.Projeler.ListeleAsync());
        await ali.Ekip.OturumuYenileAsync();
        ali.Oturum.EkipAdi.ShouldBe("Öteki");
    }

    [Fact]
    public async Task Baska_ekibin_kisisi_durumu_ve_gorevi_numarayla_baglanamaz()
    {
        var b = Yeni();
        await b.KaydolAsync("ben");
        await b.Ekip.KurAsync("Gizli");
        var p = await b.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "G", Ad = "Gizli proje" });
        var durum = (await b.Servis<IGorevDetayServisi>().DurumlariGetirAsync(p))[0].Id;
        var ust = await b.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = p, Baslik = "Gizli" });

        var ali = Yeni();
        await ali.KaydolAsync("ali");
        await ali.Ekip.KurAsync("Öteki");
        var kendi = await ali.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "A", Ad = "A" });
        var ben = b.Oturum.KullaniciId!.Value;
        await Should.ThrowAsync<ArgumentException>(() => ali.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "B", Ad = "B", SahibiId = ben }));
        await Should.ThrowAsync<ArgumentException>(() => ali.Projeler.KaydetAsync(new ProjeKaydetDto
        {
            Id = kendi, Kod = "A", Ad = "A", Uyeler = [new(ali.Oturum.KullaniciId!.Value, "", ProjeRolu.Yonetici), new(ben, "", ProjeRolu.Uye)],
        }));
        await Should.ThrowAsync<ArgumentException>(() => ali.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = kendi, Baslik = "x", DurumId = durum }));
        await Should.ThrowAsync<ArgumentException>(() => ali.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = kendi, Baslik = "x", UstGorevId = ust }));
    }

    [Fact]
    public async Task Bozuk_istek_ic_bilgi_sizdirmaz()
    {
        var http = _sunucu.CreateClient();
        foreach (var govde in new[] { "", "[]", "{", """{"kullaniciAdi":null,"sifre":"x"}""", """{"kullaniciAdi":5,"sifre":{}}""" })
        {
            var c = await http.PostAsync("/api/KimlikServisi/GirisYapAsync", new StringContent(govde));
            c.StatusCode.ShouldBe(HttpStatusCode.BadRequest, govde);
            var metin = await c.Content.ReadAsStringAsync();
            metin.ShouldNotContain("Exception");
            metin.ShouldNotContain("Json");
        }
    }

    [Fact]
    public async Task Giris_denemeleri_sinirlanir()
    {
        var http = _sunucu.CreateClient();
        HttpStatusCode son = default;
        for (var i = 0; i < 61; i++) son = (await http.PostAsync("/api/KimlikServisi/GirisYapAsync", new StringContent("{}"))).StatusCode;
        son.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Kod_istekleri_ayni_anda_gelse_de_bir_eposta_gider_ve_adres_basina_sinirlanir()
    {
        var b = Yeni();
        await b.KaydolAsync("ben");
        var cevaplar = Enumerable.Range(0, 10).Select(_ => Task.Run(() => Yeni().Kimlik.SifreKoduGonderAsync("ben")));
        await Task.WhenAll(cevaplar);
        _eposta.Gidenler.Count.ShouldBe(1);
        (await Should.ThrowAsync<InvalidOperationException>(() => b.Kimlik.SifreKoduGonderAsync("ben"))).Message.ShouldContain("Bir saat sonra");
        await b.GirAsync("ben"); // giriş bu sınırdan etkilenmez
    }

    [Fact]
    public async Task Giris_siniri_sahte_adres_basligiyla_asilamaz()
    {
        var http = _sunucu.CreateClient();
        HttpStatusCode son = default;
        for (var i = 0; i < 61; i++)
        {
            using var r = new HttpRequestMessage(HttpMethod.Post, "/api/KimlikServisi/GirisYapAsync") { Content = new StringContent("{}") };
            r.Headers.Add("X-Forwarded-For", $"10.0.0.{i + 1}");
            son = (await http.SendAsync(r)).StatusCode;
        }
        son.ShouldBe(HttpStatusCode.TooManyRequests);

        // Cloudflare'in yazdığı gerçek adres ayrı sayılır
        using var baska = new HttpRequestMessage(HttpMethod.Post, "/api/KimlikServisi/GirisYapAsync") { Content = new StringContent("{}") };
        baska.Headers.Add("CF-Connecting-IP", "203.0.113.7");
        (await http.SendAsync(baska)).StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public void Sunucu_adresi_sifresiz_olamaz()
    {
        Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddDumenIstemci("http://example.com"));
        new ServiceCollection().AddDumenIstemci("http://localhost:5000");
        new ServiceCollection().AddDumenIstemci();
    }
}
