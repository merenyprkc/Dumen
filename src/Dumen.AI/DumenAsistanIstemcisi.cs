using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dumen.AI;

/// <summary>
/// Asistan paneli için IChatClient sarmalayıcısı: her isteğe Dümen'in sistem promptunu ve
/// araçlarını ekler. DevExpress AI Chat Control bu istemciyle çalışır.
/// Hata olursa panelde anlaşılır bir Türkçe mesaj gösterilir.
/// </summary>
public sealed class DumenAsistanIstemcisi(
    IChatClient ic, AsistanAraclari araclar, string sistemPromptu,
    IOptions<AiAyarlari> ayarlar, ILogger<DumenAsistanIstemcisi>? log = null)
    : DelegatingChatClient(ic)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null, CancellationToken ct = default)
    {
        try
        {
            return await base.GetResponseAsync(Hazirla(mesajlar), Secenekler(secenekler), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new ChatResponse(new ChatMessage(ChatRole.Assistant, HataMesaji(ex)));
        }
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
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
                    e ??= base.GetStreamingResponseAsync(Hazirla(mesajlar), Secenekler(secenekler), ct)
                        .GetAsyncEnumerator(ct);
                    if (!await e.MoveNextAsync()) yield break;
                    parca = e.Current;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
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

    private string HataMesaji(Exception ex)
    {
        log?.LogError(ex, "Asistan isteği başarısız oldu");
        var a = ayarlar.Value;
        var ozet = ex.GetBaseException().Message;

        if (ex is HttpRequestException || ozet.Contains("refused", StringComparison.OrdinalIgnoreCase)
            || ozet.Contains("reddetti", StringComparison.OrdinalIgnoreCase))
            return $"Yapay zeka sunucusuna ulaşılamadı. Ollama'nın açık olduğundan emin olun ({a.Endpoint}).";

        if (ozet.Contains("does not support tools", StringComparison.OrdinalIgnoreCase))
            return $"'{a.Model}' modeli araç kullanımını desteklemiyor. appsettings.json içindeki Ai:Model " +
                   "değerini araç destekleyen bir modelle değiştirin (örn. qwen2.5-coder:7b, qwen3:8b, llama3.1:8b).";

        if (ozet.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return $"'{a.Model}' modeli Ollama'da yüklü değil. Komut satırında şunu çalıştırın: ollama pull {a.Model}";

        if (ozet.Contains("timed out", StringComparison.OrdinalIgnoreCase)
            || ex.GetBaseException() is TimeoutException or TaskCanceledException)
            return "Model zamanında cevap veremedi. İlk istek model belleğe yüklenirken uzun sürebilir, tekrar deneyin.";

        return "Yapay zeka cevap veremedi: " + ozet;
    }

    private IEnumerable<ChatMessage> Hazirla(IEnumerable<ChatMessage> mesajlar)
    {
        var liste = mesajlar.ToList();
        if (!liste.Any(m => m.Role == ChatRole.System))
            liste.Insert(0, new ChatMessage(ChatRole.System,
                $"{sistemPromptu}\nBugünün tarihi: {DateTime.Today:dd.MM.yyyy dddd}."));
        return liste;
    }

    private ChatOptions Secenekler(ChatOptions? secenekler)
    {
        var s = secenekler?.Clone() ?? new ChatOptions();
        s.Tools ??= [];
        foreach (var arac in araclar.Tumu())
            if (!s.Tools.Any(t => t.Name == arac.Name))
                s.Tools.Add(arac);
        return s;
    }
}
