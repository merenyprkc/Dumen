using Dumen.Domain.Ortak;

namespace Dumen.Domain.Varliklar;

public class Bildirim : VarlikTabani
{
    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;
    public BildirimTuru Tur { get; set; }
    public string Baslik { get; set; } = "";
    public string? Mesaj { get; set; }
    public IliskiliTur? IliskiliTur { get; set; }
    public int? IliskiliId { get; set; }
    public bool OkunduMu { get; set; }
}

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

public class AiIstekKaydi
{
    public long Id { get; set; }
    public int? KullaniciId { get; set; }
    public string Ozellik { get; set; } = "";
    public string Model { get; set; } = "";
    public int? GirdiToken { get; set; }
    public int? CiktiToken { get; set; }
    public int SureMs { get; set; }
    public bool Basarili { get; set; }
    public string? Hata { get; set; }
    public DateTime Tarih { get; set; }
}

public class AiKota : VarlikTabani
{
    public int? KullaniciId { get; set; }
    public int? EkipId { get; set; }
    public int GunlukIstekLimiti { get; set; } = 200;
    public int? GunlukTokenLimiti { get; set; }
}

/// <summary>AI'ın önerdiği ve kullanıcı onayı bekleyen değişiklik.</summary>
public class AiOneri : VarlikTabani
{
    public string Tur { get; set; } = "";
    public IliskiliTur IliskiliTur { get; set; }
    public int IliskiliId { get; set; }
    public string OnerilenIcerikJson { get; set; } = "";
    public AiOneriDurumu Durum { get; set; } = AiOneriDurumu.Bekliyor;
}
