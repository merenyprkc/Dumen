using Dumen.Domain;

namespace Dumen.Application.Oturum;

/// <summary>Giriş yapmış kullanıcının ve çalıştığı ekibin bilgisi. Servisler yetki kontrolünü bunun üzerinden yapar.</summary>
public interface IOturum
{
    int? KullaniciId { get; }
    string? AdSoyad { get; }
    bool GirisYapildiMi { get; }

    /// <summary>Çalışılan ekip; kullanıcı henüz bir ekibe katılmadıysa null.</summary>
    int? EkipId { get; }
    string? EkipAdi { get; }
    string? RolAdi { get; }
    RolKapsami Kapsam { get; }
    int? AltEkipId { get; }
    /// <summary>Kullanıcının alt ekibindeki kişiler (kendisi dahil). Ekip Lideri bu kişilerin görevlerini yönetir.</summary>
    IReadOnlySet<int> AltEkipUyeleri { get; }

    bool YetkisiVarMi(string yetkiKodu);
}

/// <summary>
/// Bellekteki oturum. Masaüstünde uygulama boyunca tek oturum vardır; sunucuda her istek için oturum anahtarından yeniden kurulur.
/// </summary>
public sealed class MasaustuOturum : IOturum
{
    private HashSet<string> _yetkiler = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<int> _altEkip = [];

    public int? KullaniciId { get; private set; }
    public string? AdSoyad { get; private set; }
    public bool GirisYapildiMi => KullaniciId.HasValue;

    public int? EkipId { get; private set; }
    public string? EkipAdi { get; private set; }
    public string? RolAdi { get; private set; }
    public RolKapsami Kapsam { get; private set; } = RolKapsami.Kendisi;
    public int? AltEkipId { get; private set; }
    public IReadOnlySet<int> AltEkipUyeleri => _altEkip;

    /// <summary>Oturum her değiştiğinde artar; sunucu yeni halini masaüstüne göndermesi gerektiğini bundan anlar.</summary>
    public int Surum { get; private set; }

    /// <summary>Sunucuda: isteğin geldiği oturum anahtarının kaydı.</summary>
    public int? AnahtarId { get; set; }

    public OturumBilgisi Bilgi(bool eklerHazir) => new(
        KullaniciId ?? throw new InvalidOperationException("Oturum açık değil."), AdSoyad ?? "", EkipId, EkipAdi, RolAdi, Kapsam,
        AltEkipId, [.. _altEkip], [.. _yetkiler], eklerHazir);

    /// <summary>Sunucudan gelen oturumu uygular.</summary>
    public void Uygula(OturumBilgisi b)
    {
        if (KullaniciId != b.KullaniciId) Baslat(b.KullaniciId, b.AdSoyad);
        if (b.EkipId is { } ekipId) EkibeGir(ekipId, b.EkipAdi ?? "", b.RolAdi, b.Kapsam, b.AltEkipId, b.AltEkipUyeleri, b.Yetkiler);
        else EktenCik();
    }

    /// <summary>Ekip seçilene kadar kullanıcının hiçbir yetkisi yoktur.</summary>
    public void Baslat(int kullaniciId, string adSoyad)
    {
        Kapat();
        KullaniciId = kullaniciId;
        AdSoyad = adSoyad;
    }

    public void EkibeGir(int ekipId, string ekipAdi, string? rolAdi, RolKapsami kapsam, int? altEkipId,
        IEnumerable<int> altEkipUyeleri, IEnumerable<string> yetkiler)
    {
        EkipId = ekipId;
        EkipAdi = ekipAdi;
        RolAdi = rolAdi;
        Kapsam = kapsam;
        AltEkipId = altEkipId;
        _altEkip = [.. altEkipUyeleri];
        if (KullaniciId is { } id) _altEkip.Add(id);
        _yetkiler = new HashSet<string>(yetkiler, StringComparer.OrdinalIgnoreCase);
        Surum++;
    }

    public void EktenCik()
    {
        EkipId = null;
        EkipAdi = null;
        RolAdi = null;
        Kapsam = RolKapsami.Kendisi;
        AltEkipId = null;
        _altEkip = [];
        _yetkiler = new(StringComparer.OrdinalIgnoreCase);
        Surum++;
    }

    public void Kapat()
    {
        EktenCik();
        KullaniciId = null;
        AdSoyad = null;
    }

    public bool YetkisiVarMi(string yetkiKodu) => EkipId is not null && _yetkiler.Contains(yetkiKodu);
}

public sealed class YetkiYokException : Exception
{
    public YetkiYokException(string yetkiKodu) : base($"Bu işlem için yetkiniz yok ({yetkiKodu}).") => YetkiKodu = yetkiKodu;
    public YetkiYokException(string yetkiKodu, string mesaj) : base(mesaj) => YetkiKodu = yetkiKodu;

    public string YetkiKodu { get; }
}

public static class OturumUzantilari
{
    /// <summary>Servis katmanında yetki denetimi. UI'daki gizleme tek başına güvenlik sayılmaz.</summary>
    public static void YetkiGerekli(this IOturum oturum, string yetkiKodu)
    {
        if (!oturum.YetkisiVarMi(yetkiKodu))
            throw new YetkiYokException(yetkiKodu);
    }

    public static int EkipGerekli(this IOturum oturum) =>
        oturum.EkipId ?? throw new InvalidOperationException("Önce bir ekibe katılmalısınız.");

    /// <summary>Atanan kişisi verilen görev, rolün kapsamında mı? (Ekip Lideri: kendi alt ekibi ya da atanmamış; Üye: yalnızca kendisi)</summary>
    public static bool KapsamdaMi(this IOturum oturum, int? atananId) => oturum.Kapsam switch
    {
        RolKapsami.TumEkip => true,
        RolKapsami.AltEkip => atananId is null || oturum.AltEkipUyeleri.Contains(atananId.Value),
        _ => atananId == oturum.KullaniciId,
    };

    /// <summary>Yetki ve kapsam denetimi birlikte: ör. Ekip Lideri başka alt ekibin görevini düzenleyemez.</summary>
    public static void GorevYetkisiGerekli(this IOturum oturum, string yetkiKodu, int? atananId)
    {
        oturum.YetkiGerekli(yetkiKodu);
        if (!oturum.KapsamdaMi(atananId))
            throw new YetkiYokException(yetkiKodu, oturum.Kapsam == RolKapsami.AltEkip
                ? "Bu görev sizin alt ekibinizden birine ait değil; yalnızca kendi alt ekibinizin görevlerini değiştirebilirsiniz."
                : "Yalnızca kendinize atanan görevleri değiştirebilirsiniz.");
    }
}
