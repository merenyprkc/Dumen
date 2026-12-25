using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dumen.AI;

/// <summary>
/// Asistan paneli için IChatClient sarmalayıcısı: her isteğe Dümen'in talimatını, güncel bilgileri ve
/// araçları ekler. DevExpress AI Chat Control bu istemciyle çalışır.
/// Hata olursa panelde anlaşılır bir Türkçe mesaj gösterilir.
/// </summary>
public sealed class DumenAsistanIstemcisi(
    IChatClient ic, AsistanAraclari araclar, AsistanBaglami baglam, IAsistanAyarDeposu depo,
    IOptions<AiAyarlari> ayarlar, ILogger<DumenAsistanIstemcisi>? log = null, AsistanDurumu? durum = null)
    : DelegatingChatClient(ic)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null, CancellationToken ct = default)
    {
        // Denetim ve hata mesajları iki yolda da aynı olsun diye akıştan toplanır
        return await GetStreamingResponseAsync(mesajlar, secenekler, ct).ToChatResponseAsync(ct);
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Asistan kullanılamıyorsa yapay zekaya hiç gidilmez. Bu arada Ollama açıldıysa ya da anahtar düzeldiyse
        // yeniden denetlenip devam edilir.
        if (durum?.Son is { Hazir: false } && await durum.DenetleAsync(ct) is { Hazir: false } kapali)
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, $"{kapali.Baslik}. {kapali.Aciklama}");
            yield break;
        }

        IAsyncEnumerator<ChatResponseUpdate>? e = null;
        try
        {
            while (true)
            {
                ChatResponseUpdate parca;
                var bitti = false;
                try
                {
                    // Hata, akış kurulurken de ilk okumada da fırlayabilir; ikisi de burada yakalanır
                    e ??= DenetleAsync(await HazirlaAsync(mesajlar, ct), Secenekler(secenekler), ct).GetAsyncEnumerator(ct);
                    if (await e.MoveNextAsync())
                    {
                        parca = e.Current;
                        // Bağlantı hatası fırlatılmadan cevabın içinde gelir
                        if (AsistanHatasi.Bul(parca.Contents) is { } hata)
                        {
                            durum?.Koptu(hata);
                            parca = new ChatResponseUpdate(ChatRole.Assistant, HataMesaji(hata));
                            bitti = true;
                        }
                    }
                    else
                    {
                        bitti = true;
                        if (InnerClient.GetService<YonlendirenIstemci>()?.YedektenCevaplandi != true) yield break;
                        parca = new ChatResponseUpdate(ChatRole.Assistant, YedekNotu);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    // Bağlantı ya da anahtar sorunuysa panel kapanır ve "Yeniden bağlan" gösterilir
                    if (BaglantiHatasiMi(ex)) durum?.Koptu(ex);
                    parca = new ChatResponseUpdate(ChatRole.Assistant, HataMesaji(ex));
                    bitti = true;
                }

                yield return parca;
                if (bitti) yield break;
            }
        }
        finally
        {
            if (e is not null) await e.DisposeAsync();
        }
    }

    /// <summary>
    /// Değişiklik isteklerinde cevap metnini sonuna kadar bekletir. Model hiçbir şey yapmadan "ekledim" derse bir kez uyarılıp
    /// yeniden denenir; yine yapmazsa kullanıcıya gerçek durum söylenir. Diğer sorularda cevap olduğu gibi akar.
    /// </summary>
    private async IAsyncEnumerable<ChatResponseUpdate> DenetleAsync(
        List<ChatMessage> mesajlar, ChatOptions secenekler, [EnumeratorCancellation] CancellationToken ct)
    {
        if (!DegisiklikDenetimi.IstekMi(mesajlar))
        {
            await foreach (var p in base.GetStreamingResponseAsync(mesajlar, secenekler, ct)) yield return p;
            yield break;
        }

        for (var deneme = 1; ; deneme++)
        {
            var izleyici = new DegisiklikDenetimi.Izleyici();
            var bekleyen = new List<ChatResponseUpdate>();
            await foreach (var p in base.GetStreamingResponseAsync(mesajlar, secenekler, ct))
            {
                izleyici.Ekle(p.Contents);
                if (p.Text.Length > 0) bekleyen.Add(p);
                else yield return p;
            }

            if (izleyici.Soru is { } soru)
            {
                // Küçük modeller bu soruyu karıştırıp yanlış anlatıyor, doğrudan sorulur
                yield return new ChatResponseUpdate(ChatRole.Assistant, soru);
                yield break;
            }
            var metin = string.Concat(bekleyen.Select(p => p.Text));
            var onaySoruyor = !izleyici.Denendi && DegisiklikDenetimi.OnaySoruyorMu(metin);
            if (izleyici.Yapildi || !(onaySoruyor || DegisiklikDenetimi.YapildiDiyorMu(metin)))
            {
                foreach (var p in bekleyen) yield return p;
                yield break;
            }
            log?.LogWarning("Model aracı çağırmadan cevap verdi ya da yapmadığı değişikliği yapılmış gibi anlattı (deneme {Deneme})", deneme);
            if (izleyici.Denendi || deneme == 2)
            {
                yield return new ChatResponseUpdate(ChatRole.Assistant, izleyici.DogruCevap());
                yield break;
            }
            mesajlar = DegisiklikDenetimi.YenidenDene(mesajlar);
        }
    }

    private const string YedekNotu = "\n\n(Gemini'ye şu an ulaşılamadığı için bilgisayarındaki yedek modelle cevapladım.)";

    /// <summary>Yapay zekaya hiç ulaşılamadı mı (Ollama kapalı, internet yok, anahtar reddedildi)?</summary>
    internal static bool BaglantiHatasiMi(Exception ex)
    {
        if (ex is AnahtarGecersizException or AsistanKullanilamiyorException) return true;
        for (var e = ex; e is not null; e = e.InnerException)
            if (e is HttpRequestException or System.Net.Sockets.SocketException) return true;
        return false;
    }

    private string HataMesaji(Exception ex)
    {
        log?.LogError(ex, "Asistan isteği başarısız oldu");
        if (ex is AsistanKullanilamiyorException) return ex.Message;
        if (ex is AnahtarGecersizException)
            return "Gemini anahtarın kabul edilmedi. Ayarlar'daki \"Yapay zeka asistanı\" bölümünden anahtarı yeniden yapıştır. " +
                   "Anahtarı yeni oluşturduysan bir dakika bekleyip tekrar dene.";

        var model = depo.Getir().OllamaModeli;
        var ozet = ex.GetBaseException().Message;

        if (ex is HttpRequestException || ozet.Contains("refused", StringComparison.OrdinalIgnoreCase)
            || ozet.Contains("reddetti", StringComparison.OrdinalIgnoreCase))
            return $"Bilgisayarındaki yapay zekaya ulaşılamadı. Ollama'nın açık olduğundan emin ol ({ayarlar.Value.Endpoint}) ya da Ayarlar'dan Gemini'yi seç.";

        if (ozet.Contains("does not support tools", StringComparison.OrdinalIgnoreCase))
            return $"'{model}' modeli araç kullanımını desteklemiyor. Ayarlar'dan araç destekleyen başka bir model seç (örn. qwen3:8b).";

        if (ozet.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return $"'{model}' modeli Ollama'da yüklü değil. Komut satırında şunu çalıştır: ollama pull {model}";

        if (ozet.Contains("timed out", StringComparison.OrdinalIgnoreCase)
            || ex.GetBaseException() is TimeoutException or TaskCanceledException)
            return "Model zamanında cevap veremedi. İlk istek model belleğe yüklenirken uzun sürebilir, tekrar dene.";

        return "Yapay zeka cevap veremedi: " + ozet;
    }

    /// <summary>Geçmişten modele gönderilen en çok mesaj sayısı.</summary>
    private const int EnCokGecmis = 8;

    /// <summary>
    /// Talimatı ve güncel bilgileri başa koyar, geçmişi kısaltır. Panelin kendi sistem mesajı atılır; talimatımız onun
    /// yerine geçer. Önceki soruların araç sonuçları gönderilmez: hem uzundur hem de eskimiş olabilir.
    /// </summary>
    private async Task<List<ChatMessage>> HazirlaAsync(IEnumerable<ChatMessage> mesajlar, CancellationToken ct) =>
        [new ChatMessage(ChatRole.System, await baglam.OlusturAsync(ct)), .. Kisalt(mesajlar)];

    internal static List<ChatMessage> Kisalt(IEnumerable<ChatMessage> mesajlar)
    {
        var liste = mesajlar.Where(m => m.Role != ChatRole.System).ToList();
        var sonSoru = liste.FindLastIndex(m => m.Role == ChatRole.User);
        if (sonSoru < 0) return liste;

        var gecmis = liste.Take(sonSoru)
            .Where(m => m.Role == ChatRole.User || m.Role == ChatRole.Assistant)
            .Select(m => new ChatMessage(m.Role, m.Text.Replace(YedekNotu, "")))
            .Where(m => !string.IsNullOrWhiteSpace(m.Text))
            .TakeLast(EnCokGecmis)
            .SkipWhile(m => m.Role != ChatRole.User); // konuşma kullanıcı mesajıyla başlamalı
        return [.. gecmis, .. liste.Skip(sonSoru)];
    }

    private ChatOptions Secenekler(ChatOptions? secenekler)
    {
        var s = secenekler?.Clone() ?? new ChatOptions();
        s.Temperature ??= 0.3f;
        s.MaxOutputTokens ??= 2048;
        s.Reasoning ??= new ReasoningOptions { Effort = ReasoningEffort.Low }; // hızlı cevap, az token
        s.Tools ??= [];
        foreach (var arac in araclar.Tumu())
            if (!s.Tools.Any(t => t.Name == arac.Name))
                s.Tools.Add(arac);
        return s;
    }
}
