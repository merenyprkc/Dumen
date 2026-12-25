using System.Collections.Concurrent;
using System.Net;
using System.Runtime.CompilerServices;
using Dumen.Domain;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace Dumen.AI;

/// <summary>Gemini anahtarı geçersiz ya da yetkisiz.</summary>
public sealed class AnahtarGecersizException(Exception ic) : Exception("Gemini anahtarı kabul edilmedi.", ic);

/// <summary>Seçilen sağlayıcıya ulaşılamadı ve yedek de çalışmıyor. Mesaj kullanıcıya olduğu gibi gösterilir.</summary>
public sealed class AsistanKullanilamiyorException(string mesaj, Exception ic) : Exception(mesaj, ic);

/// <summary>
/// Yapay zekaya ulaşılamadığında hata fırlatılmaz, cevabın içinde taşınır. Fırlatılan hata Visual Studio'da
/// uygulamayı durdurur (Microsoft'un araç çağırma katmanından geçerken "işlenmemiş" sayılır); böylece hiç durmaz.
/// </summary>
public static class AsistanHatasi
{
    private const string Anahtar = "dumen.istisna";

    public static ErrorContent Icerik(Exception ex) => new(ex.Message) { AdditionalProperties = new() { [Anahtar] = ex } };

    public static ChatResponseUpdate Parca(Exception ex) => new() { Role = ChatRole.Assistant, Contents = [Icerik(ex)] };

    /// <summary>Bu içeriklerde taşınan hata; yoksa null.</summary>
    public static Exception? Bul(IEnumerable<AIContent> icerik) =>
        icerik.OfType<ErrorContent>().Select(e => e.AdditionalProperties?.GetValueOrDefault(Anahtar) as Exception)
            .FirstOrDefault(e => e is not null);

    public static Exception? Bul(ChatResponse cevap) => Bul(cevap.Messages.SelectMany(m => m.Contents));
}

/// <summary>
/// İsteği kullanıcının seçtiği sağlayıcıya gönderir. Gemini'de bir modelin ücretsiz sınırı dolarsa sıradaki modele,
/// hiçbiri olmazsa bu bilgisayardaki Ollama'ya geçer. Ollama seçiliyse internete hiçbir şey gönderilmez.
/// </summary>
public sealed class YonlendirenIstemci(
    IAsistanAyarDeposu depo, IOptions<AiAyarlari> ayarlar, ILogger<YonlendirenIstemci>? log = null) : IChatClient
{
    /// <summary>ChatOptions.AdditionalProperties'e eklenirse istek hafif modellerle yapılır.</summary>
    public const string HafifIs = "dumen.hafif";

    private sealed record Aday(string Ad, bool Yerel, IChatClient Istemci);

    private readonly ConcurrentDictionary<string, IChatClient> _istemciler = new();
    private readonly ConcurrentDictionary<string, DateTimeOffset> _bekleyen = new();

    /// <summary>Testlerde gerçek sağlayıcıların yerine sahte istemci koymak için.</summary>
    internal Func<string, bool, IChatClient>? IstemciUret { get; init; }

    /// <summary>Son cevap, Gemini seçiliyken yerel yedekten mi geldi?</summary>
    public bool YedektenCevaplandi { get; private set; }

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null, CancellationToken ct = default)
    {
        var liste = mesajlar as IList<ChatMessage> ?? mesajlar.ToList();
        var (adaylar, ayar) = Adaylar(secenekler);
        Exception? ilk = null;
        foreach (var aday in adaylar)
        {
            try
            {
                var cevap = await aday.Istemci.GetResponseAsync(liste, Uyarla(secenekler, aday), ct);
                YedektenCevaplandi = aday.Yerel && ayar.Saglayici == AiSaglayiciTuru.Gemini;
                return cevap;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                if (SiradakineGec(aday, ex) is { } anahtar) return HataCevabi(anahtar);
                ilk ??= ex;
            }
        }
        return HataCevabi(Sonuc(ayar, ilk!));
    }

    private static ChatResponse HataCevabi(Exception ex) => new(new ChatMessage(ChatRole.Assistant, [AsistanHatasi.Icerik(ex)]));

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var liste = mesajlar as IList<ChatMessage> ?? mesajlar.ToList();
        var (adaylar, ayar) = Adaylar(secenekler);
        Exception? ilk = null;
        foreach (var aday in adaylar)
        {
            await using var akis = aday.Istemci.GetStreamingResponseAsync(liste, Uyarla(secenekler, aday), ct)
                .GetAsyncEnumerator(ct);
            bool var_;
            try
            {
                // Sınır ve bağlantı hataları ilk okumada gelir; cevap başladıktan sonra model değiştirilmez
                var_ = await akis.MoveNextAsync();
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                if (SiradakineGec(aday, ex) is { } anahtar) { ilk = anahtar; break; }
                ilk ??= ex;
                continue;
            }

            YedektenCevaplandi = aday.Yerel && ayar.Saglayici == AiSaglayiciTuru.Gemini;
            while (var_)
            {
                yield return akis.Current;
                Exception? koptu = null;
                try { var_ = await akis.MoveNextAsync(); }
                catch (Exception ex) when (!ct.IsCancellationRequested) { koptu = ex; var_ = false; }
                if (koptu is not null) yield return AsistanHatasi.Parca(koptu); // cevabın ortasında bağlantı koptu
            }
            yield break;
        }
        yield return AsistanHatasi.Parca(ilk is AnahtarGecersizException ? ilk : Sonuc(ayar, ilk!));
    }

    private (List<Aday> Adaylar, AsistanAyari Ayar) Adaylar(ChatOptions? secenekler)
    {
        var a = ayarlar.Value;
        var ayar = depo.Getir();
        var liste = new List<Aday>();
        if (ayar.Saglayici == AiSaglayiciTuru.Gemini && !string.IsNullOrWhiteSpace(ayar.GeminiAnahtari))
        {
            var hafif = secenekler?.AdditionalProperties?.ContainsKey(HafifIs) == true;
            foreach (var model in AiAyarlari.Ayir(hafif ? a.GeminiHafifModeller : a.GeminiModelleri))
            {
                if (_bekleyen.TryGetValue(model, out var bitis) && bitis > DateTimeOffset.UtcNow) continue;
                liste.Add(new Aday(model, false, _istemciler.GetOrAdd($"{model}|{ayar.GeminiAnahtari}",
                    _ => IstemciUret?.Invoke(model, false) ?? GeminiOlustur(model, ayar.GeminiAnahtari!, a.ZamanAsimiSaniye))));
            }
        }
        liste.Add(new Aday(ayar.OllamaModeli, true, _istemciler.GetOrAdd("ollama|" + ayar.OllamaModeli,
            _ => IstemciUret?.Invoke(ayar.OllamaModeli, true) ?? OllamaOlustur(a, ayar.OllamaModeli))));
        return (liste, ayar);
    }

    private static IChatClient GeminiOlustur(string model, string anahtar, int saniye) =>
        new Client(vertexAI: false, apiKey: anahtar, httpOptions: new HttpOptions
        {
            Timeout = saniye * 1000,
            RetryOptions = new HttpRetryOptions { Attempts = 1 }, // beklemek yerine sıradaki modele geçilir
        }).AsIChatClient(model);

    private static IChatClient OllamaOlustur(AiAyarlari a, string model) =>
        new MetinAracCagrisi(new OllamaApiClient(
            new HttpClient { BaseAddress = new Uri(a.Endpoint), Timeout = TimeSpan.FromSeconds(a.ZamanAsimiSaniye) }, model));

    private static ChatOptions? Uyarla(ChatOptions? secenekler, Aday aday)
    {
        var s = secenekler?.Clone() ?? new ChatOptions();
        s.AdditionalProperties = s.AdditionalProperties is null ? [] : new AdditionalPropertiesDictionary(s.AdditionalProperties);
        s.AdditionalProperties.Remove(HafifIs);
        if (aday.Yerel)
        {
            // Ollama'nın varsayılan bağlamı (4096) proje bilgileri ve araçlarla taşar, model talimatı unutur
            s.AdditionalProperties["num_ctx"] = 8192;
            s.Temperature ??= 0.2f;
            s.Reasoning = null; // düşünmeyi desteklemeyen yerel modeller hata verir
        }
        return s;
    }

    /// <summary>Anahtar geçersizse yedeğe geçilmez, o hata döner; değilse null.</summary>
    private AnahtarGecersizException? SiradakineGec(Aday aday, Exception ex)
    {
        if (aday.Yerel) return null;
        if (ex is ApiException api)
        {
            var kod = api.StatusCode;
            if (kod is 401 or 403 || (kod == 400 && ex.Message.Contains("API key", StringComparison.OrdinalIgnoreCase)))
                return new AnahtarGecersizException(ex);
            if (kod == 429)
                _bekleyen[aday.Ad] = GunlukSinirMi(ex.Message) ? SiradakiSifirlanma() : DateTimeOffset.UtcNow.AddMinutes(1);
            else if (kod == 404)
                _bekleyen[aday.Ad] = DateTimeOffset.UtcNow.AddDays(1); // model kaldırılmış
        }
        log?.LogWarning(ex, "{Model} cevap veremedi, sıradaki deneniyor", aday.Ad);
        return null;
    }

    private static bool GunlukSinirMi(string mesaj) =>
        mesaj.Contains("PerDay", StringComparison.OrdinalIgnoreCase) || mesaj.Contains("per day", StringComparison.OrdinalIgnoreCase);

    /// <summary>Günlük sınırlar Pasifik saatiyle gece yarısı sıfırlanır.</summary>
    private static DateTimeOffset SiradakiSifirlanma()
    {
        var dilim = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");
        var yarin = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, dilim).Date.AddDays(1);
        return new DateTimeOffset(yarin, dilim.GetUtcOffset(yarin));
    }

    private Exception Sonuc(AsistanAyari ayar, Exception ilk)
    {
        if (ayar.Saglayici != AiSaglayiciTuru.Gemini) return ilk;
        if (string.IsNullOrWhiteSpace(ayar.GeminiAnahtari))
            return new AsistanKullanilamiyorException(
                "Asistanı kullanmak için ücretsiz bir Gemini anahtarı eklemen gerekiyor. Sağ üstteki Ayarlar'ı aç, " +
                "\"Yapay zeka asistanı\" bölümündeki adımları izle.", ilk);

        var model = AiAyarlari.Ayir(ayarlar.Value.GeminiModelleri);
        var kotaDoldu = model.All(m => _bekleyen.TryGetValue(m, out var b) && b > DateTimeOffset.UtcNow);
        return new AsistanKullanilamiyorException(kotaDoldu
            ? "Gemini'nin ücretsiz kullanım sınırı şimdilik doldu, bilgisayarındaki yedek model (Ollama) de açık değil. " +
              "Bir dakika sonra tekrar dene. Günlük sınır dolduysa yarın sıfırlanır ya da Ollama'yı açıp devam edebilirsin."
            : "Gemini'ye ulaşılamadı, bilgisayarındaki yedek model (Ollama) de açık değil. İnternet bağlantını kontrol edip tekrar dene.", ilk);
    }

    public object? GetService(System.Type tur, object? anahtar = null) =>
        anahtar is null && tur.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
        foreach (var i in _istemciler.Values) i.Dispose();
    }
}
