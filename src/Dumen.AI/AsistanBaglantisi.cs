using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Dumen.AI;

/// <summary>Ayarlar ekranı için: Gemini anahtarını dener, Ollama'da yüklü modelleri listeler.</summary>
public sealed class AsistanBaglantisi(IOptions<AiAyarlari> ayarlar)
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    /// <summary>Sorun yoksa null, varsa kullanıcıya gösterilecek mesaj. Model listesini ister, kullanım sınırından harcamaz.</summary>
    public async Task<string?> AnahtariDeneAsync(string anahtar, CancellationToken ct = default)
    {
        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Get, "https://generativelanguage.googleapis.com/v1beta/models?pageSize=1");
            istek.Headers.TryAddWithoutValidation("x-goog-api-key", anahtar);
            using var cevap = await Http.SendAsync(istek, ct);
            if (cevap.IsSuccessStatusCode || cevap.StatusCode == HttpStatusCode.TooManyRequests) return null;
            return cevap.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Anahtar kabul edilmedi. Yeni oluşturduysan bir dakika bekleyip tekrar dene.",
                HttpStatusCode.BadRequest or HttpStatusCode.Forbidden => "Anahtar geçersiz. Tamamını kopyaladığından emin ol.",
                _ => $"Google şu an cevap vermiyor ({(int)cevap.StatusCode}). Biraz sonra tekrar dene.",
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or FormatException)
        {
            return "Google'a bağlanılamadı. İnternet bağlantını kontrol et.";
        }
    }

    /// <summary>Ollama'da yüklü ve araç kullanabilen modeller; Ollama kapalıysa null.</summary>
    public async Task<IReadOnlyList<string>?> OllamaModelleriAsync(CancellationToken ct = default)
    {
        try
        {
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(ct);
            sure.CancelAfter(TimeSpan.FromSeconds(3));
            var json = await Http.GetStringAsync(ayarlar.Value.Endpoint.TrimEnd('/') + "/api/tags", sure.Token);
            using var belge = JsonDocument.Parse(json);
            return belge.RootElement.GetProperty("models").EnumerateArray()
                .Where(m => !m.TryGetProperty("capabilities", out var y) || y.EnumerateArray().Any(x => x.GetString() == "tools"))
                .Select(m => m.GetProperty("name").GetString()!)
                .Where(ad => !ad.EndsWith("-cloud", StringComparison.Ordinal)) // bulut modelleri yerel değildir
                .ToList();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException)
        {
            return null;
        }
    }
}
