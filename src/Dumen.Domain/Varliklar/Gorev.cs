using Dumen.Domain.Ortak;

namespace Dumen.Domain.Varliklar;

public class Gorev : VarlikTabani
{
    public int ProjeId { get; set; }
    public Proje Proje { get; set; } = null!;
    public int? UstGorevId { get; set; }
    public Gorev? UstGorev { get; set; }

    public string Baslik { get; set; } = "";
    public string? Aciklama { get; set; }
    public int? DurumId { get; set; }
    public IsAkisiDurumu? Durum { get; set; }
    public Oncelik Oncelik { get; set; } = Oncelik.Normal;
    public int? AtananId { get; set; }
    public Kullanici? Atanan { get; set; }
    public DateTime? BaslangicTarihi { get; set; }
    public DateTime? BitisTarihi { get; set; }
    public decimal? TahminiSaat { get; set; }
    public decimal? GerceklesenSaat { get; set; }
    public int IlerlemeYuzde { get; set; }
    public int Sira { get; set; }
    public int? StoryPoint { get; set; }
    public bool KilometretasiMi { get; set; }

    public ICollection<Gorev> AltGorevler { get; set; } = [];
    public ICollection<KontrolListesiMaddesi> KontrolListesi { get; set; } = [];
    public ICollection<Etiket> Etiketler { get; set; } = [];
    public ICollection<Yorum> Yorumlar { get; set; } = [];
    public ICollection<ZamanKaydi> ZamanKayitlari { get; set; } = [];
}

public class GorevBagimliligi : VarlikTabani
{
    public int OncekiGorevId { get; set; }
    public Gorev OncekiGorev { get; set; } = null!;
    public int SonrakiGorevId { get; set; }
    public Gorev SonrakiGorev { get; set; } = null!;
    public BagimlilikTuru Tur { get; set; } = BagimlilikTuru.BitisBaslangic;
    public int GecikmeGun { get; set; }
}

public class KontrolListesiMaddesi : VarlikTabani
{
    public int GorevId { get; set; }
    public Gorev Gorev { get; set; } = null!;
    public string Metin { get; set; } = "";
    public bool TamamlandiMi { get; set; }
    public int Sira { get; set; }
}

public class Etiket : VarlikTabani, IEkipVarligi
{
    public int EkipId { get; set; }
    public string Ad { get; set; } = "";
    public string? Renk { get; set; }

    public ICollection<Gorev> Gorevler { get; set; } = [];
}

public class Yorum : VarlikTabani
{
    public int GorevId { get; set; }
    public Gorev Gorev { get; set; } = null!;
    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;
    public string Icerik { get; set; } = "";
    public bool AiUrettiMi { get; set; }
}

public class Ek : VarlikTabani
{
    public IliskiliTur IliskiliTur { get; set; }
    public int IliskiliId { get; set; }
    public string DosyaAdi { get; set; } = "";
    public long Boyut { get; set; }
    public string DepolamaYolu { get; set; } = "";
}

public class ZamanKaydi : VarlikTabani
{
    public int GorevId { get; set; }
    public Gorev Gorev { get; set; } = null!;
    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;
    public DateTime Baslangic { get; set; }
    public DateTime? Bitis { get; set; }
    /// <summary>Dakika cinsinden süre.</summary>
    public int SureDakika { get; set; }
    public string? Aciklama { get; set; }
    public bool FaturalandirilabilirMi { get; set; }
}

public class OzelAlan : VarlikTabani
{
    public int ProjeId { get; set; }
    public Proje Proje { get; set; } = null!;
    public string Ad { get; set; } = "";
    public OzelAlanTuru Tur { get; set; }
    /// <summary>Seçim türü için virgülle ayrılmış seçenekler.</summary>
    public string? Secenekler { get; set; }
}

public class OzelAlanDegeri : VarlikTabani
{
    public int OzelAlanId { get; set; }
    public OzelAlan OzelAlan { get; set; } = null!;
    public int GorevId { get; set; }
    public Gorev Gorev { get; set; } = null!;
    public string? Deger { get; set; }
}
