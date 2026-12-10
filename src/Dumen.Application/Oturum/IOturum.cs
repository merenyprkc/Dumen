namespace Dumen.Application.Oturum;

/// <summary>Giriş yapmış kullanıcının bilgisi. Servisler yetki kontrolünü bunun üzerinden yapar.</summary>
public interface IOturum
{
    int? KullaniciId { get; }
    string? AdSoyad { get; }
    bool GirisYapildiMi { get; }
    bool YetkisiVarMi(string yetkiKodu);
}

/// <summary>Masaüstü uygulamada tek kullanıcılık oturum; girişten sonra doldurulur.</summary>
public sealed class MasaustuOturum : IOturum
{
    private HashSet<string> _yetkiler = new(StringComparer.OrdinalIgnoreCase);

    public int? KullaniciId { get; private set; }
    public string? AdSoyad { get; private set; }
    public bool GirisYapildiMi => KullaniciId.HasValue;

    public void Baslat(int kullaniciId, string adSoyad, IEnumerable<string> yetkiler)
    {
        KullaniciId = kullaniciId;
        AdSoyad = adSoyad;
        _yetkiler = new HashSet<string>(yetkiler, StringComparer.OrdinalIgnoreCase);
    }

    public void Kapat()
    {
        KullaniciId = null;
        AdSoyad = null;
        _yetkiler.Clear();
    }

    public bool YetkisiVarMi(string yetkiKodu) => _yetkiler.Contains(yetkiKodu);
}

public sealed class YetkiYokException(string yetkiKodu)
    : Exception($"Bu işlem için yetkiniz yok ({yetkiKodu}).")
{
    public string YetkiKodu { get; } = yetkiKodu;
}

public static class OturumUzantilari
{
    /// <summary>Servis katmanında yetki denetimi. UI'daki gizleme tek başına güvenlik sayılmaz.</summary>
    public static void YetkiGerekli(this IOturum oturum, string yetkiKodu)
    {
        if (!oturum.YetkisiVarMi(yetkiKodu))
            throw new YetkiYokException(yetkiKodu);
    }
}
