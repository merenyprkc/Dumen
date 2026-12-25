using System.Net;
using System.Net.Sockets;
using Dumen.AI;
using Dumen.Application.Dto;
using Dumen.Domain;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Dumen.Tests;

public class AsistanDurumTestleri
{
    private sealed class Depo(AiSaglayiciTuru saglayici, string? anahtar = null, string model = "qwen2.5-coder:7b") : IAsistanAyarDeposu
    {
        public AsistanAyari Ayar { get; set; } = new(saglayici, anahtar, model);
        public AsistanAyari Getir() => Ayar;
        public void Kaydet(AsistanAyari ayar) => Ayar = ayar;
    }

    /// <summary>Ollama ve Google'ın yerine geçer. Ollama kapalıyken bağlantı reddedilir.</summary>
    private sealed class SahteSunucu : HttpMessageHandler
    {
        public bool OllamaAcik { get; set; }
        public string Modeller { get; set; } = """{"models":[{"name":"qwen2.5-coder:7b"},{"name":"llama3:latest"}]}""";
        public HttpStatusCode Google { get; set; } = HttpStatusCode.OK;
        public bool InternetVar { get; set; } = true;
        public int GoogleIstegi { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            if (r.RequestUri!.Host == "localhost")
            {
                if (!OllamaAcik) throw new HttpRequestException("Hedef makine etkin olarak reddettiğinden bağlantı kurulamadı.", new SocketException(10061));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Modeller) });
            }
            GoogleIstegi++;
            if (!InternetVar) throw new HttpRequestException("Ad çözümlenemedi");
            return Task.FromResult(new HttpResponseMessage(Google));
        }
    }

    private static (AsistanDurumu Durum, SahteSunucu Sunucu, Depo Depo) Olustur(AiSaglayiciTuru saglayici, string? anahtar = null, string model = "qwen2.5-coder:7b")
    {
        var sunucu = new SahteSunucu();
        var depo = new Depo(saglayici, anahtar, model);
        var baglanti = new AsistanBaglantisi(Options.Create(new AiAyarlari())) { Http = new HttpClient(sunucu) };
        return (new AsistanDurumu(depo, baglanti), sunucu, depo);
    }

    [Fact]
    public async Task Ollama_kapaliysa_kullanilamaz_acilinca_yeniden_baglanir()
    {
        var (durum, sunucu, _) = Olustur(AiSaglayiciTuru.Ollama);
        var gorulen = new List<string>();
        durum.Degisti += d => gorulen.Add(d.Baslik);

        var sonuc = await durum.DenetleAsync();
        sonuc.Hazir.ShouldBeFalse();
        sonuc.Baslik.ShouldBe("Ollama açık değil");
        sonuc.AyarlarIleCozulur.ShouldBeTrue();
        durum.KullanilabilirMi.ShouldBeFalse();

        sunucu.OllamaAcik = true;
        (await durum.DenetleAsync()).Hazir.ShouldBeTrue();
        durum.KullanilabilirMi.ShouldBeTrue();
        gorulen.ShouldBe(["Bağlanılıyor...", "Ollama açık değil", "Bağlanılıyor...", "Ollama"]);
    }

    [Theory]
    [InlineData("qwen2.5-coder:7b", true)]
    [InlineData("llama3", true)]
    [InlineData("qwen3:8b", false)]
    public async Task Ollama_acik_ama_model_yuklu_degilse_soylenir(string model, bool hazir)
    {
        var (durum, sunucu, _) = Olustur(AiSaglayiciTuru.Ollama, model: model);
        sunucu.OllamaAcik = true;
        var sonuc = await durum.DenetleAsync();
        sonuc.Hazir.ShouldBe(hazir);
        if (!hazir) sonuc.Aciklama.ShouldContain("ollama pull qwen3:8b");
    }

    [Fact]
    public async Task Gemini_anahtari_yanlissa_kullanilamaz_duzeltilince_calisir()
    {
        var (durum, sunucu, depo) = Olustur(AiSaglayiciTuru.Gemini, "yanlis");
        sunucu.OllamaAcik = true; // yanlış anahtar Ollama'ya düşürülüp gizlenmez
        sunucu.Google = HttpStatusCode.BadRequest;
        var sonuc = await durum.DenetleAsync();
        sonuc.Hazir.ShouldBeFalse();
        sonuc.Baslik.ShouldBe("Gemini anahtarı kabul edilmedi");

        depo.Ayar = depo.Ayar with { GeminiAnahtari = "dogru" };
        sunucu.Google = HttpStatusCode.OK;
        var yeni = await durum.DenetleAsync();
        yeni.Hazir.ShouldBeTrue();
        yeni.Baslik.ShouldBe("Gemini");
    }

    [Fact]
    public async Task Internet_yoksa_Gemini_yerine_acik_olan_Ollama_kullanilir()
    {
        var (durum, sunucu, _) = Olustur(AiSaglayiciTuru.Gemini, "anahtar");
        sunucu.InternetVar = false;
        (await durum.DenetleAsync()).Hazir.ShouldBeFalse();

        sunucu.OllamaAcik = true;
        var sonuc = await durum.DenetleAsync();
        sonuc.Hazir.ShouldBeTrue();
        sonuc.Baslik.ShouldBe("Ollama (yedek)");
    }

    [Fact]
    public async Task Gemini_secili_anahtar_yoksa_ve_Ollama_kapaliysa_anahtar_istenir()
    {
        var (durum, sunucu, _) = Olustur(AiSaglayiciTuru.Gemini);
        var sonuc = await durum.DenetleAsync();
        sonuc.Baslik.ShouldBe("Gemini anahtarı eklenmedi");
        sunucu.GoogleIstegi.ShouldBe(0);
    }

    [Fact]
    public void Sohbet_sirasinda_baglanti_koparsa_panel_kapanir()
    {
        var (durum, _, _) = Olustur(AiSaglayiciTuru.Ollama);
        AsistanDurumSonucu? son = null;
        durum.Degisti += d => son = d;

        var hata = new HttpRequestException("reddedildi", new SocketException(10061));
        DumenAsistanIstemcisi.BaglantiHatasiMi(hata).ShouldBeTrue();
        DumenAsistanIstemcisi.BaglantiHatasiMi(new AnahtarGecersizException(new Exception())).ShouldBeTrue();
        DumenAsistanIstemcisi.BaglantiHatasiMi(new InvalidOperationException("model hatası")).ShouldBeFalse();

        durum.Koptu(hata);
        son!.Hazir.ShouldBeFalse();
        son.Baslik.ShouldBe("Ollama açık değil");
        durum.Koptu(new AnahtarGecersizException(new Exception()));
        son.Baslik.ShouldBe("Gemini anahtarı kabul edilmedi");
    }

    private sealed class SayanIstemci : IChatClient
    {
        public int Istek;
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null, CancellationToken ct = default)
        {
            Istek++;
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Yapay zeka özeti.")));
        }
        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null, CancellationToken ct = default) => throw new NotSupportedException();
        public object? GetService(Type t, object? key = null) => null;
        public void Dispose() { }
    }

    [Fact]
    public async Task Asistan_kullanilamiyorsa_gunluk_ozet_istek_gondermeden_kisa_ozete_doner()
    {
        var t = await TestOrtami.HazirlaAsync();
        await t.OrnekVeri.EkleAsync();
        var panel = await t.Panel.GetirAsync();
        panel.Kartlar.AcikGorev.ShouldBeGreaterThan(0);

        var (durum, sunucu, _) = Olustur(AiSaglayiciTuru.Ollama);
        var istemci = new SayanIstemci();
        var ozet = new GunlukOzetServisi(istemci, Options.Create(new AiAyarlari()), null, durum);

        var (metin, yz) = await ozet.OlusturAsync(panel);
        yz.ShouldBeFalse();
        metin.ShouldBe(panel.KisaOzet());
        istemci.Istek.ShouldBe(0);

        sunucu.OllamaAcik = true;
        await durum.DenetleAsync();
        var acik = panel with { AdSoyad = panel.AdSoyad + " " }; // önbelleğe takılmasın
        (await ozet.OlusturAsync(acik)).YapayZekaMi.ShouldBeTrue();
        istemci.Istek.ShouldBe(1);
    }
}
