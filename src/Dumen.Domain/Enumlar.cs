namespace Dumen.Domain;

public enum ProjeDurumu
{
    Planlaniyor = 0,
    Devam = 1,
    Beklemede = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}

public enum Oncelik
{
    Dusuk = 0,
    Normal = 1,
    Yuksek = 2,
    Acil = 3
}

/// <summary>Rolün hangi görevler üzerinde geçerli olduğu.</summary>
public enum RolKapsami
{
    /// <summary>Ekibin tüm görevleri.</summary>
    TumEkip = 0,
    /// <summary>Yalnızca kendi alt ekibindeki kişilerin görevleri.</summary>
    AltEkip = 1,
    /// <summary>Yalnızca kendisine atanan görevler; başkalarının görevlerini görmez.</summary>
    Kendisi = 2
}

public enum UyelikDurumu
{
    Bekliyor = 0,
    Aktif = 1,
    Reddedildi = 2
}

public enum ProjeRolu
{
    Yonetici = 0,
    Uye = 1,
    Izleyici = 2
}

/// <summary>BB: bitiş-başlangıç, BS: başlangıç-başlangıç, SS: bitiş-bitiş, SB: başlangıç-bitiş.</summary>
public enum BagimlilikTuru
{
    BitisBaslangic = 0,
    BaslangicBaslangic = 1,
    BitisBitis = 2,
    BaslangicBitis = 3
}

public enum IliskiliTur
{
    Proje = 0,
    Gorev = 1,
    Yorum = 2,
    Portfoy = 3
}

public enum BildirimTuru
{
    Bilgi = 0,
    Atama = 1,
    Bahsetme = 2,
    Yorum = 3,
    Gecikme = 4,
    AiOnerisi = 5
}

public enum OzelAlanTuru
{
    Metin = 0,
    Sayi = 1,
    Tarih = 2,
    Secim = 3,
    EvetHayir = 4
}

public enum AiSaglayiciTuru
{
    Ollama = 0,
    Gemini = 1,
    GitHubModels = 2,
    Groq = 3
}

public enum AiOneriDurumu
{
    Bekliyor = 0,
    Uygulandi = 1,
    Reddedildi = 2
}
