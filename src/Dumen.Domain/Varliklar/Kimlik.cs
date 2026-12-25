using Dumen.Domain.Ortak;

namespace Dumen.Domain.Varliklar;

public class Kullanici : VarlikTabani
{
    public string AdSoyad { get; set; } = "";
    /// <summary>Küçük harfle saklanır; girişte büyük/küçük harf fark etmez.</summary>
    public string Eposta { get; set; } = "";
    /// <summary>Küçük harfle saklanır.</summary>
    public string KullaniciAdi { get; set; } = "";
    public string SifreHash { get; set; } = "";
    public string? Unvan { get; set; }
    public decimal? SaatlikUcret { get; set; }
    public decimal HaftalikKapasiteSaat { get; set; } = 40;
    public bool AktifMi { get; set; } = true;
    public string? Tema { get; set; }
    /// <summary>Son çalışılan ekip; girişte bu ekip açılır.</summary>
    public int? SonEkipId { get; set; }

    public int BasarisizGirisSayisi { get; set; }
    public DateTime? KilitBitisTarihi { get; set; }

    public ICollection<EkipUyeligi> Uyelikler { get; set; } = [];
}

/// <summary>Çalışma alanı. Projeler, roller ve alt ekipler bir ekibe aittir; herkes yalnızca kendi ekibinin verisini görür.</summary>
public class Ekip : VarlikTabani
{
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    /// <summary>Ekibe katılmak için girilen kod (ör. DMN-4K7P9XWB).</summary>
    public string DavetKodu { get; set; } = "";

    public ICollection<EkipUyeligi> Uyelikler { get; set; } = [];
    public ICollection<AltEkip> AltEkipler { get; set; } = [];
    public ICollection<Rol> Roller { get; set; } = [];
}

/// <summary>Ekibin bölümü (ör. Tasarım, Yazılım). Ekip Lideri rolündekiler kendi alt ekiplerinin görevlerini yönetir.</summary>
public class AltEkip : VarlikTabani
{
    public int EkipId { get; set; }
    public Ekip Ekip { get; set; } = null!;
    public string Ad { get; set; } = "";

    public ICollection<EkipUyeligi> Uyeler { get; set; } = [];
}

public class EkipUyeligi : VarlikTabani
{
    public int EkipId { get; set; }
    public Ekip Ekip { get; set; } = null!;
    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;
    public int? RolId { get; set; }
    public Rol? Rol { get; set; }
    public int? AltEkipId { get; set; }
    public AltEkip? AltEkip { get; set; }
    public UyelikDurumu Durum { get; set; } = UyelikDurumu.Bekliyor;
}

public class Rol : VarlikTabani
{
    public int EkipId { get; set; }
    public Ekip Ekip { get; set; } = null!;
    public string Ad { get; set; } = "";
    public RolKapsami Kapsam { get; set; } = RolKapsami.TumEkip;
    /// <summary>Ekibi kuranın rolü: silinemez, yetkileri kısılamaz. Ekip yönetimsiz kalmasın diye.</summary>
    public bool YoneticiRoluMu { get; set; }

    public ICollection<Yetki> Yetkiler { get; set; } = [];
}

public class Yetki : VarlikTabani
{
    /// <summary>Örnek: Proje.Olustur, Gorev.Sil</summary>
    public string Kod { get; set; } = "";
    public string? Aciklama { get; set; }

    public ICollection<Rol> Roller { get; set; } = [];
}

/// <summary>
/// Açık oturum. Anahtarın kendisi değil özeti saklanır. Süresi dolan ve çıkış yapılan kayıtlar gerçekten silinir,
/// bu yüzden diğer tablolar gibi yumuşak silinmez.
/// </summary>
public class OturumAnahtari
{
    public int Id { get; set; }
    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;
    public string Ozet { get; set; } = "";
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime BitisTarihi { get; set; }
}

/// <summary>
/// "Şifremi unuttum" için e-postayla gönderilen kod. Kodun kendisi değil özeti saklanır. Kullanılan kodun süresi hemen
/// bitirilir; satır, günlük gönderim sınırı sayılabilsin diye bir gün durur, sonra gerçekten silinir.
/// </summary>
public class SifreSifirlamaKodu
{
    public int Id { get; set; }
    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;
    public string Ozet { get; set; } = "";
    public int DenemeSayisi { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime BitisTarihi { get; set; }
    /// <summary>Aynı anda gelen denemeler sayacı atlatamasın.</summary>
    public uint SatirSurumu { get; set; }
}
