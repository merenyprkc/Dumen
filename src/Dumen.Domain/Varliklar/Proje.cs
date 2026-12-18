using Dumen.Domain.Ortak;

namespace Dumen.Domain.Varliklar;

public class Portfoy : VarlikTabani, IEkipVarligi
{
    public int EkipId { get; set; }
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    public int? SorumluId { get; set; }
    public Kullanici? Sorumlu { get; set; }

    public ICollection<Proje> Projeler { get; set; } = [];
}

public class Proje : VarlikTabani, IEkipVarligi
{
    public int EkipId { get; set; }
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    public int? PortfoyId { get; set; }
    public Portfoy? Portfoy { get; set; }
    public int? SahibiId { get; set; }
    public Kullanici? Sahibi { get; set; }
    public DateTime? BaslangicTarihi { get; set; }
    public DateTime? BitisTarihi { get; set; }
    public decimal? Butce { get; set; }
    public ProjeDurumu Durum { get; set; } = ProjeDurumu.Planlaniyor;
    public Oncelik Oncelik { get; set; } = Oncelik.Normal;
    public string? Renk { get; set; }
    public bool SablonMu { get; set; }
    public bool ArsivMi { get; set; }

    public ICollection<Gorev> Gorevler { get; set; } = [];
    public ICollection<ProjeUyesi> Uyeler { get; set; } = [];
    public ICollection<IsAkisiDurumu> Durumlar { get; set; } = [];
    public ICollection<Kilometretasi> Kilometretaslari { get; set; } = [];
}

public class ProjeUyesi : VarlikTabani
{
    public int ProjeId { get; set; }
    public Proje Proje { get; set; } = null!;
    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;
    public ProjeRolu ProjeRolu { get; set; } = ProjeRolu.Uye;
}

/// <summary>Proje bazında özelleştirilebilir görev durumu (Yapılacak, Devam ediyor...).</summary>
public class IsAkisiDurumu : VarlikTabani
{
    public int ProjeId { get; set; }
    public Proje Proje { get; set; } = null!;
    public string Ad { get; set; } = "";
    public int Sira { get; set; }
    public string? Renk { get; set; }
    public bool KapanisDurumuMu { get; set; }
}

public class Kilometretasi : VarlikTabani
{
    public int ProjeId { get; set; }
    public Proje Proje { get; set; } = null!;
    public string Ad { get; set; } = "";
    public DateTime Tarih { get; set; }
    public bool TamamlandiMi { get; set; }
}
