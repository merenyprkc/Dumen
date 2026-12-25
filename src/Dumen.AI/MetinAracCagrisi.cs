using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Dumen.AI;

/// <summary>
/// Bazı yerel modeller (ör. qwen2.5-coder) aracı çağırmak yerine çağrıyı cevaba JSON metni olarak yazar ve kullanıcı
/// anlamsız bir metin görür. Bu sarmalayıcı böyle cevapları gerçek araç çağrısına çevirir.
/// </summary>
internal sealed class MetinAracCagrisi(IChatClient ic) : DelegatingChatClient(ic)
{
    private const string Anlasilmadi = "İsteğini tam anlayamadım, hiçbir değişiklik yapmadım. Tek cümlede yeniden yazar mısın?";

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null, CancellationToken ct = default)
    {
        // Parçalar burada toplanır: bağlantı hatası Microsoft'un kodundan geçmeden çağırana ulaşır,
        // Visual Studio da onu "işlenmemiş hata" sayıp durmaz
        var parcalar = new List<ChatResponseUpdate>();
        await foreach (var p in GetStreamingResponseAsync(mesajlar, secenekler, ct)) parcalar.Add(p);
        return parcalar.ToChatResponse();
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null, [EnumeratorCancellation] CancellationToken ct = default)
    {
        if (secenekler?.Tools is not { Count: > 0 })
        {
            await foreach (var parca in base.GetStreamingResponseAsync(mesajlar, secenekler, ct)) yield return parca;
            yield break;
        }

        // Düz yazı olduğu gibi akar; araç çağrısı başlıyor olabilecek ilk işaretten sonrası cevap bitene kadar bekletilir
        var bekleyen = new StringBuilder();
        var yaziGeldi = false;
        await foreach (var parca in base.GetStreamingResponseAsync(mesajlar, secenekler, ct))
        {
            var metin = parca.Text;
            if (metin.Length == 0) { yield return parca; continue; }
            var digerleri = parca.Contents.Where(c => c is not TextContent).ToList();
            if (digerleri.Count > 0) yield return Kopya(parca, digerleri);

            if (bekleyen.Length > 0) { bekleyen.Append(metin); continue; }
            var bas = metin.IndexOfAny(['{', '`', '<']);
            if (!yaziGeldi && metin.TrimStart().StartsWith('[')) bas = 0;
            if (bas >= 0) bekleyen.Append(metin, bas, metin.Length - bas);
            var yazi = bas >= 0 ? metin[..bas] : metin;
            if (yazi.Length == 0) continue;
            yaziGeldi |= !string.IsNullOrWhiteSpace(yazi);
            yield return Kopya(parca, [new TextContent(yazi)]);
        }
        if (bekleyen.Length == 0) yield break;

        var kalan = bekleyen.ToString();
        if (Coz(kalan, secenekler) is { } cagrilar)
            yield return new ChatResponseUpdate(ChatRole.Assistant, [.. cagrilar]) { FinishReason = ChatFinishReason.ToolCalls };
        else
            // Çözülemeyen araç çağrısı kullanıcıya ham haliyle gösterilmez
            yield return new ChatResponseUpdate(ChatRole.Assistant, CagriyaBenziyor(kalan, secenekler) ? Anlasilmadi : kalan);
    }

    private static ChatResponseUpdate Kopya(ChatResponseUpdate u, IList<AIContent> icerik) =>
        new(u.Role, icerik) { MessageId = u.MessageId, ResponseId = u.ResponseId, AuthorName = u.AuthorName, CreatedAt = u.CreatedAt, ModelId = u.ModelId, FinishReason = u.FinishReason };

    private static bool CagriyaBenziyor(string metin, ChatOptions? secenekler) =>
        metin.Contains("<tool_call>") || (metin.Contains('{') && secenekler!.Tools!.Any(t => metin.Contains('"' + t.Name + '"')));

    /// <summary>Metindeki bilinen araçlara yapılan çağrıları döner; çağrı yoksa ya da araç tanınmıyorsa null.</summary>
    internal static List<AIContent>? Coz(string metin, ChatOptions? secenekler)
    {
        var adlar = secenekler?.Tools?.Select(t => t.Name).ToHashSet();
        if (adlar is null or { Count: 0 }) return null;

        var cagrilar = new List<AIContent>();
        try
        {
            foreach (var json in JsonParcalari(metin))
            {
                using var belge = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true });
                var kok = belge.RootElement;
                foreach (var oge in kok.ValueKind == JsonValueKind.Array ? kok.EnumerateArray().ToList() : [kok])
                {
                    var c = oge;
                    if (c.ValueKind == JsonValueKind.Object && c.TryGetProperty("function", out var ic) && ic.ValueKind == JsonValueKind.Object) c = ic;
                    if (c.ValueKind != JsonValueKind.Object || !c.TryGetProperty("name", out var ad) || ad.ValueKind != JsonValueKind.String
                        || !adlar.Contains(ad.GetString()!)) return null;
                    cagrilar.Add(new FunctionCallContent("metin-" + Guid.NewGuid().ToString("N")[..8], ad.GetString()!, Degerler(c)));
                }
            }
        }
        catch (JsonException) { return null; }
        return cagrilar.Count == 0 ? null : cagrilar;
    }

    private static Dictionary<string, object?> Degerler(JsonElement cagri)
    {
        if (!cagri.TryGetProperty("arguments", out var a) && !cagri.TryGetProperty("parameters", out a)) return [];
        if (a.ValueKind == JsonValueKind.String) // bazı modeller değerleri de metin olarak yazar
        {
            using var ic = JsonDocument.Parse(a.GetString()!);
            a = ic.RootElement.Clone();
        }
        return a.ValueKind == JsonValueKind.Object ? a.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value.Clone()) : [];
    }

    /// <summary>
    /// Metindeki JSON değerlerini sırayla verir. Küçük modeller uzun çağrılarda parantez unutabiliyor
    /// (ör. "[{...}" listesini kapatmadan "}}" yazmak); eksik kapanışlar tamamlanır, fazlalar atılır.
    /// </summary>
    internal static IEnumerable<string> JsonParcalari(string metin)
    {
        var s = new StringBuilder();
        var acik = new Stack<char>();
        var (tirnakta, kacis) = (false, false);
        foreach (var c in metin)
        {
            if (tirnakta)
            {
                s.Append(c);
                if (kacis) kacis = false;
                else if (c == '\\') kacis = true;
                else if (c == '"') tirnakta = false;
                continue;
            }
            if (c is '{' or '[')
            {
                acik.Push(c == '{' ? '}' : ']');
                s.Append(c);
            }
            else if (acik.Count == 0) continue; // çağrıların arasındaki yazı ve işaretler
            else if (c is '}' or ']')
            {
                if (!acik.Contains(c)) continue;
                while (acik.Peek() != c) s.Append(acik.Pop());
                s.Append(acik.Pop());
                if (acik.Count > 0) continue;
                yield return s.ToString();
                s.Clear();
            }
            else
            {
                s.Append(c);
                tirnakta = c == '"';
            }
        }
        if (acik.Count == 0) yield break;
        while (acik.Count > 0) s.Append(acik.Pop());
        yield return s.ToString();
    }
}
