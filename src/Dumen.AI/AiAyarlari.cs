using Dumen.Domain;

namespace Dumen.AI;

/// <summary>appsettings.json içindeki "Ai" bölümü.</summary>
public sealed class AiAyarlari
{
    public const string Bolum = "Ai";

    public bool Etkin { get; set; } = true;
    public AiSaglayiciTuru Saglayici { get; set; } = AiSaglayiciTuru.Ollama;
    public string Endpoint { get; set; } = "http://localhost:11434";
    /// <summary>Araç çağırmayı (tool calling) destekleyen bir model olmalı; llama3 desteklemez.</summary>
    public string Model { get; set; } = "qwen2.5-coder:7b";
    /// <summary>Bulut sağlayıcılar için Windows Credential Manager'daki kayıt adı. Anahtar dosyada tutulmaz.</summary>
    public string? AnahtarReferansi { get; set; }
    public int ZamanAsimiSaniye { get; set; } = 120;
}
