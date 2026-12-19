using Dumen.Domain;

namespace Dumen.AI;

/// <summary>appsettings.json içindeki "Ai" bölümü: varsayılanlar. Kullanıcının seçimi <see cref="IAsistanAyarDeposu"/>'ndadır.</summary>
public sealed class AiAyarlari
{
    public const string Bolum = "Ai";

    public bool Etkin { get; set; } = true;
    /// <summary>Kullanıcı Ayarlar'dan seçim yapmadıysa kullanılacak sağlayıcı.</summary>
    public AiSaglayiciTuru Saglayici { get; set; } = AiSaglayiciTuru.Gemini;

    /// <summary>Ollama'nın adresi.</summary>
    public string Endpoint { get; set; } = "http://localhost:11434";
    /// <summary>Ollama modeli. Araç çağırmayı (tool calling) destekleyen bir model olmalı; llama3 desteklemez.</summary>
    public string Model { get; set; } = "qwen2.5-coder:7b";
    public int ZamanAsimiSaniye { get; set; } = 120;

    /// <summary>
    /// Ücretsiz katmanı olan Gemini modelleri, virgülle ayrılmış ve deneme sırasıyla. Önce hızlı ve az token harcayan
    /// Flash-Lite modelleri gelir. Her modelin günlük sınırı ayrıdır; biri dolunca sıradakine geçilir.
    /// </summary>
    public string GeminiModelleri { get; set; } = "gemini-3.5-flash-lite,gemini-3.1-flash-lite,gemini-3.8-flash,gemini-helium";
    /// <summary>Günlük özet gibi kısa işler için; asistanın sınırını harcamasın diye ayrıdır.</summary>
    public string GeminiHafifModeller { get; set; } = "gemini-3.1-flash-lite,gemini-3.5-flash-lite";

    internal static string[] Ayir(string liste) =>
        liste.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>Kullanıcının bu bilgisayardaki asistan ayarları.</summary>
public sealed record AsistanAyari(AiSaglayiciTuru Saglayici, string? GeminiAnahtari, string OllamaModeli)
{
    /// <summary>Anahtar yanlışlıkla günlük dosyasına yazılmasın diye gösterilmez.</summary>
    public override string ToString() => $"{Saglayici}, anahtar {(string.IsNullOrEmpty(GeminiAnahtari) ? "yok" : "var")}, {OllamaModeli}";
}

/// <summary>Asistan ayarlarını saklar. API anahtarı yalnızca bu bilgisayarda ve şifreli tutulur; veritabanına ya da git'e girmez.</summary>
public interface IAsistanAyarDeposu
{
    AsistanAyari Getir();
    void Kaydet(AsistanAyari ayar);
}
