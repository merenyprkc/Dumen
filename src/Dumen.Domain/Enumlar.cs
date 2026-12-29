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

public enum IliskiliTur
{
    Proje = 0,
    Gorev = 1,
    Yorum = 2,
    Portfoy = 3
}

public enum AiSaglayiciTuru
{
    Ollama = 0,
    Gemini = 1,
    GitHubModels = 2,
    Groq = 3
}
