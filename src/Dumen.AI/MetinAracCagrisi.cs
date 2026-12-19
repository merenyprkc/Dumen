using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Dumen.AI;

/// <summary>
/// Bazı yerel modeller (ör. qwen2.5-coder) aracı çağırmak yerine çağrıyı cevaba JSON metni olarak yazar ve kullanıcı
/// anlamsız bir metin görür. Bu sarmalayıcı böyle cevapları gerçek araç çağrısına çevirir.
/// </summary>
internal sealed class MetinAracCagrisi(IChatClient ic) : DelegatingChatClient(ic)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null, CancellationToken ct = default)
    {
        var cevap = await base.GetResponseAsync(mesajlar, secenekler, ct);
        if (Coz(cevap.Text, secenekler) is not { } cagrilar) return cevap;
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, [.. cagrilar])) { FinishReason = ChatFinishReason.ToolCalls };
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null, [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Cevap JSON gibi başlıyorsa sonuna kadar bekletilir, düz yazıysa olduğu gibi akar
        var bekleyen = new List<ChatResponseUpdate>();
        var metin = "";
        var akiyor = secenekler?.Tools is not { Count: > 0 };
        await foreach (var parca in base.GetStreamingResponseAsync(mesajlar, secenekler, ct))
        {
            if (akiyor) { yield return parca; continue; }
            bekleyen.Add(parca);
            metin += parca.Text;
            var bas = metin.TrimStart();
            if (bas.Length == 0 || bas[0] is '{' or '[' || "```".StartsWith(bas, StringComparison.Ordinal) || bas.StartsWith("```", StringComparison.Ordinal)
                || "<tool_call>".StartsWith(bas, StringComparison.Ordinal) || bas.StartsWith("<tool_call>", StringComparison.Ordinal)) continue;
            akiyor = true;
            foreach (var b in bekleyen) yield return b;
            bekleyen.Clear();
        }
        if (bekleyen.Count == 0) yield break;
        if (Coz(metin, secenekler) is { } cagrilar)
            yield return new ChatResponseUpdate(ChatRole.Assistant, [.. cagrilar]) { FinishReason = ChatFinishReason.ToolCalls };
        else
            foreach (var b in bekleyen) yield return b;
    }

    /// <summary>Metin yalnızca bilinen araçlara çağrılardan oluşuyorsa çağrıları döner, değilse null.</summary>
    internal static List<AIContent>? Coz(string metin, ChatOptions? secenekler)
    {
        var adlar = secenekler?.Tools?.Select(t => t.Name).ToHashSet();
        if (adlar is null or { Count: 0 }) return null;
        metin = metin.Replace("<tool_call>", "").Replace("</tool_call>", "").Replace("```json", "").Replace("```", "").Trim();
        if (metin.Length == 0 || metin[0] is not ('{' or '[')) return null;

        var cagrilar = new List<AIContent>();
        try
        {
            var okuyucu = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(metin), new JsonReaderOptions { AllowMultipleValues = true });
            while (okuyucu.Read())
            {
                using var belge = JsonDocument.ParseValue(ref okuyucu);
                var kok = belge.RootElement;
                foreach (var c in kok.ValueKind == JsonValueKind.Array ? kok.EnumerateArray().ToList() : [kok])
                {
                    if (c.ValueKind != JsonValueKind.Object || !c.TryGetProperty("name", out var ad) || ad.ValueKind != JsonValueKind.String
                        || !adlar.Contains(ad.GetString()!)) return null;
                    var degerler = (c.TryGetProperty("arguments", out var a) || c.TryGetProperty("parameters", out a)) && a.ValueKind == JsonValueKind.Object
                        ? a.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value.Clone())
                        : [];
                    cagrilar.Add(new FunctionCallContent("metin-" + Guid.NewGuid().ToString("N")[..8], ad.GetString()!, degerler));
                }
            }
        }
        catch (JsonException) { return null; }
        return cagrilar.Count == 0 ? null : cagrilar;
    }
}
