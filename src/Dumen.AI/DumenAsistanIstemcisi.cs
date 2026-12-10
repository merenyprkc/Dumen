using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Dumen.AI;

/// <summary>
/// Asistan paneli için IChatClient sarmalayıcısı: her isteğe Dümen'in sistem promptunu ve
/// araçlarını ekler. DevExpress AI Chat Control bu istemciyle çalışır.
/// </summary>
public sealed class DumenAsistanIstemcisi(IChatClient ic, AsistanAraclari araclar, string sistemPromptu)
    : DelegatingChatClient(ic)
{
    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null, CancellationToken ct = default)
        => base.GetResponseAsync(Hazirla(mesajlar), Secenekler(secenekler), ct);

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> mesajlar, ChatOptions? secenekler = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var parca in base.GetStreamingResponseAsync(Hazirla(mesajlar), Secenekler(secenekler), ct))
            yield return parca;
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
