using Dumen.Domain.Ortak;

namespace Dumen.Domain.Varliklar;

/// <summary>Denetim kaydı (audit log). Silinmez, güncellenmez.</summary>
public class EtkinlikKaydi
{
    public long Id { get; set; }
    public int? KullaniciId { get; set; }
    public string Islem { get; set; } = "";
    public string VarlikTuru { get; set; } = "";
    public int VarlikId { get; set; }
    public string? EskiDeger { get; set; }
    public string? YeniDeger { get; set; }
    public DateTime Tarih { get; set; }
}

public class AiSaglayici : VarlikTabani
{
    public string Ad { get; set; } = "";
    public AiSaglayiciTuru Tur { get; set; }
    public string Model { get; set; } = "";
    public string? Endpoint { get; set; }
    /// <summary>Anahtarın kendisi değil, Windows Credential Manager'daki kaydın adı.</summary>
    public string? AnahtarReferansi { get; set; }
    public bool VarsayilanMi { get; set; }
}

public class AiPromptSablonu : VarlikTabani
{
    public string Kod { get; set; } = "";
    public int Surum { get; set; } = 1;
    public string SistemPromptu { get; set; } = "";
    public bool AktifMi { get; set; } = true;
}
