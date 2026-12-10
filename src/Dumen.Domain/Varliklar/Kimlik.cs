using Dumen.Domain.Ortak;

namespace Dumen.Domain.Varliklar;

public class Kullanici : VarlikTabani
{
    public string AdSoyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string KullaniciAdi { get; set; } = "";
    public string SifreHash { get; set; } = "";
    /// <summary>Windows ile giriş için DOMAIN\kullanici biçiminde hesap adı.</summary>
    public string? WindowsHesabi { get; set; }
    public string? Unvan { get; set; }
    public decimal? SaatlikUcret { get; set; }
    public decimal HaftalikKapasiteSaat { get; set; } = 40;
    public bool AktifMi { get; set; } = true;
    public string? Tema { get; set; }

    public int BasarisizGirisSayisi { get; set; }
    public DateTime? KilitBitisTarihi { get; set; }

    public ICollection<Ekip> Ekipler { get; set; } = [];
    public ICollection<Rol> Roller { get; set; } = [];
}

public class Ekip : VarlikTabani
{
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    public int? YoneticiId { get; set; }
    public Kullanici? Yonetici { get; set; }

    public ICollection<Kullanici> Uyeler { get; set; } = [];
}

public class Rol : VarlikTabani
{
    public string Ad { get; set; } = "";
    /// <summary>Sistem rolleri silinemez.</summary>
    public bool SistemRoluMu { get; set; }

    public ICollection<Yetki> Yetkiler { get; set; } = [];
    public ICollection<Kullanici> Kullanicilar { get; set; } = [];
}

public class Yetki : VarlikTabani
{
    /// <summary>Örnek: Proje.Olustur, Gorev.Sil</summary>
    public string Kod { get; set; } = "";
    public string? Aciklama { get; set; }

    public ICollection<Rol> Roller { get; set; } = [];
}
