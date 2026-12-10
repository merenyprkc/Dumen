using Dumen.Domain;

namespace Dumen.AI;

/// <summary>appsettings.json içindeki "Ai" bölümü.</summary>
public sealed class AiAyarlari
{
    public const string Bolum = "Ai";

    public bool Etkin { get; set; } = true;
    public AiSaglayiciTuru Saglayici { get; set; } = AiSaglayiciTuru.Ollama;
    public string Endpoint { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "llama3";
    /// <summary>Bulut sağlayıcılar için Windows Credential Manager'daki kayıt adı. Anahtar dosyada tutulmaz.</summary>
    public string? AnahtarReferansi { get; set; }
    public int ZamanAsimiSaniye { get; set; } = 120;
}
