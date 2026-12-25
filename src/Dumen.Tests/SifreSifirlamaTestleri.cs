using System.Net;
using Dumen.Infrastructure.Epostalar;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Tests;

public class SifreSifirlamaTestleri
{
    private const string Yeni = "YeniSifre1!";

    /// <summary>Kodların zamanını geriye alır; beklemeden süre ve sınırlar denenir.</summary>
    private static async Task GeriAlAsync(TestOrtami t, TimeSpan sure)
    {
        await using var db = await t.Db.CreateDbContextAsync();
        foreach (var k in await db.SifreSifirlamaKodlari.ToListAsync())
        {
            k.OlusturmaTarihi -= sure;
            k.BitisTarihi -= sure;
        }
        await db.SaveChangesAsync();
    }

    private static string YanlisKod(string kod) => kod == "000000" ? "000001" : "000000";

    [Fact]
    public async Task Kodla_sifre_degisir_kilit_acilir_ve_kod_bir_kez_kullanilir()
    {
        var t = await TestOrtami.HazirlaAsync();
        t.Oturum.Kapat();
        for (var i = 0; i < 5; i++) await t.Kimlik.GirisYapAsync("ben", "yanlis");
        await t.Kimlik.SifreKoduGonderAsync(" BEN ");
        var (adres, kod) = t.Eposta.Gidenler.Single();
        adres.ShouldBe("ben@test.com");
        kod.Length.ShouldBe(6);

        (await t.Kimlik.SifreSifirlaAsync("ben@test.com", kod, "kisa")).Basarili.ShouldBeFalse();
        (await t.Kimlik.SifreSifirlaAsync("ben@test.com", $" {kod} ", Yeni)).Basarili.ShouldBeTrue();
        t.Oturum.KullaniciId.ShouldBe(t.Ben);
        (await t.Kimlik.GirisYapAsync("ben", TestOrtami.Sifre)).Basarili.ShouldBeFalse();
        (await t.Kimlik.GirisYapAsync("ben", Yeni)).Basarili.ShouldBeTrue();
        (await t.Kimlik.SifreSifirlaAsync("ben", kod, "BaskaSifre1!")).Basarili.ShouldBeFalse();
    }

    [Fact]
    public async Task Bes_yanlis_denemeden_sonra_dogru_kod_da_gecmez()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.Kimlik.SifreKoduGonderAsync("ben");
        var kod = t.Eposta.Gidenler.Single().Kod;
        for (var i = 0; i < 5; i++) (await t.Kimlik.SifreSifirlaAsync("ben", YanlisKod(kod), Yeni)).Basarili.ShouldBeFalse();
        (await t.Kimlik.SifreSifirlaAsync("ben", kod, Yeni)).Basarili.ShouldBeFalse();
    }

    [Fact]
    public async Task Suresi_dolan_ve_yenisi_istenen_kod_gecmez()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.Kimlik.SifreKoduGonderAsync("ben");
        await GeriAlAsync(t, TimeSpan.FromMinutes(16));
        (await t.Kimlik.SifreSifirlaAsync("ben", t.Eposta.Gidenler[0].Kod, Yeni)).Basarili.ShouldBeFalse();

        await t.Kimlik.SifreKoduGonderAsync("ben");
        await GeriAlAsync(t, TimeSpan.FromMinutes(2));
        await t.Kimlik.SifreKoduGonderAsync("ben");
        t.Eposta.Gidenler.Count.ShouldBe(3);
        if (t.Eposta.Gidenler[1].Kod != t.Eposta.Gidenler[2].Kod)
            (await t.Kimlik.SifreSifirlaAsync("ben", t.Eposta.Gidenler[1].Kod, Yeni)).Basarili.ShouldBeFalse();
        (await t.Kimlik.SifreSifirlaAsync("ben", t.Eposta.Gidenler[2].Kod, Yeni)).Basarili.ShouldBeTrue();
    }

    [Fact]
    public async Task Dakikada_bir_ve_gunde_bes_kod_gonderilir()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.Kimlik.SifreKoduGonderAsync("ben");
        await t.Kimlik.SifreKoduGonderAsync("ben");
        t.Eposta.Gidenler.Count.ShouldBe(1);
        for (var i = 0; i < 6; i++)
        {
            await GeriAlAsync(t, TimeSpan.FromMinutes(2));
            await t.Kimlik.SifreKoduGonderAsync("ben");
        }
        t.Eposta.Gidenler.Count.ShouldBe(5);
        await GeriAlAsync(t, TimeSpan.FromDays(1));
        await t.Kimlik.SifreKoduGonderAsync("ben");
        t.Eposta.Gidenler.Count.ShouldBe(6);
        await using var db = await t.Db.CreateDbContextAsync();
        (await db.SifreSifirlamaKodlari.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Olmayan_hesap_belli_olmaz_ve_anahtar_yoksa_soylenir()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.Kimlik.SifreKoduGonderAsync("boyle-biri-yok");
        t.Eposta.Gidenler.ShouldBeEmpty();
        (await t.Kimlik.SifreSifirlaAsync("boyle-biri-yok", "123456", Yeni)).Hata
            .ShouldBe((await t.Kimlik.SifreSifirlaAsync("ben", "123456", Yeni)).Hata);
        t.Eposta.Hazir = false;
        (await Should.ThrowAsync<InvalidOperationException>(() => t.Kimlik.SifreKoduGonderAsync("ben"))).Message.ShouldContain("henüz açık değil");
    }

    private sealed class Yakala(HttpStatusCode kod) : HttpMessageHandler
    {
        public HttpRequestMessage? Istek;
        public string Govde = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            Istek = r;
            Govde = await r.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(kod) { Content = new StringContent("{}") };
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.Unauthorized)] // gönderilemezse hata fırlatmaz
    public async Task Brevo_istegi_dogru_bicimdedir(HttpStatusCode cevap)
    {
        var y = new Yakala(cevap);
        await new BrevoGonderici("anahtar", "gonderen@test.com", new HttpClient(y)).SifreKoduGonderAsync("ali@test.com", "012345", 15);
        y.Istek!.RequestUri!.ToString().ShouldBe("https://api.brevo.com/v3/smtp/email");
        y.Istek.Headers.GetValues("api-key").ShouldBe(["anahtar"]);
        using var json = System.Text.Json.JsonDocument.Parse(y.Govde);
        json.RootElement.GetProperty("sender").GetProperty("email").GetString().ShouldBe("gonderen@test.com");
        json.RootElement.GetProperty("to")[0].GetProperty("email").GetString().ShouldBe("ali@test.com");
        json.RootElement.GetProperty("textContent").GetString()!.ShouldContain("012345");
    }
}
