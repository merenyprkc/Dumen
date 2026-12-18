using Dumen.Domain;
using Dumen.Application.Dto;

namespace Dumen.Application.Servisler;

public interface IKimlikServisi
{
    /// <summary>Başarılıysa oturumu başlatır. Hatalı girişlerde hesap kilitlenir.</summary>
    Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string sifre, CancellationToken ct = default);
    Task<GirisSonucu> WindowsIleGirisYapAsync(string windowsHesabi, CancellationToken ct = default);
    Task SifreDegistirAsync(string eskiSifre, string yeniSifre, CancellationToken ct = default);
}

public interface IProjeServisi
{
    Task<IReadOnlyList<ProjeOzetDto>> ListeleAsync(bool arsivDahil = false, CancellationToken ct = default);
    Task<ProjeDetayDto?> GetirAsync(int id, CancellationToken ct = default);
    Task<int> KaydetAsync(ProjeKaydetDto dto, CancellationToken ct = default);
    Task ArsivleAsync(int id, bool arsiv, CancellationToken ct = default);
    /// <summary>Proje formundaki açılır listeler: aktif kullanıcılar ve portföyler.</summary>
    Task<ProjeSecenekleri> SecenekleriGetirAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProjeUyeDto>> UyeleriGetirAsync(int projeId, CancellationToken ct = default);
}

public interface IGorevServisi
{
    Task<IReadOnlyList<GorevOzetDto>> ProjeGorevleriAsync(int projeId, CancellationToken ct = default);
    Task<IReadOnlyList<GorevOzetDto>> BanaAtananlarAsync(bool sadeceAcik = true, CancellationToken ct = default);
    Task<GorevOzetDto?> GetirAsync(int id, CancellationToken ct = default);
    Task<int> KaydetAsync(GorevKaydetDto dto, CancellationToken ct = default);
    Task SilAsync(int id, CancellationToken ct = default);
}

/// <summary>Kanban panosu ve görev detayı penceresinin işlemleri.</summary>
public interface IGorevDetayServisi
{
    Task<IReadOnlyList<DurumDto>> DurumlariGetirAsync(int projeId, CancellationToken ct = default);
    Task<IReadOnlyList<KanbanGorevDto>> PanoGetirAsync(int projeId, CancellationToken ct = default);
    /// <summary>Bana atanan görevler (arşivdeki projeler hariç). Biten görevlerden yalnızca son 14 günde bitenler gelir.</summary>
    Task<IReadOnlyList<KanbanGorevDto>> GorevlerimAsync(CancellationToken ct = default);
    Task<GorevDetayDto?> DetayGetirAsync(int gorevId, CancellationToken ct = default);

    /// <summary>Görevi bir sütuna taşır; sira, hedef sütundaki yeni yeridir (0 en üst, null en alt).</summary>
    Task TasiAsync(int gorevId, int durumId, int? sira = null, CancellationToken ct = default);
    Task AtaAsync(int gorevId, int? kullaniciId, CancellationToken ct = default);
    Task OncelikAyarlaAsync(int gorevId, Oncelik oncelik, CancellationToken ct = default);
    Task SonTarihAyarlaAsync(int gorevId, DateTime? tarih, CancellationToken ct = default);
    /// <summary>Zaman çizelgesinde sürükleme: başlangıç ve bitişi birlikte değiştirir.</summary>
    Task TarihleriAyarlaAsync(int gorevId, DateTime? baslangic, DateTime? bitis, CancellationToken ct = default);
    Task<IReadOnlyList<KilometretasiDto>> KilometretaslariAsync(int projeId, CancellationToken ct = default);
    Task<int> KilometretasiEkleAsync(int projeId, string ad, DateTime tarih, CancellationToken ct = default);
    Task KilometretasiSilAsync(int id, CancellationToken ct = default);
    /// <summary>Görevin kopyasını (alt maddeleri ve etiketleriyle) aynı sütuna ekler, yeni görevin Id'sini döner.</summary>
    Task<int> KopyalaAsync(int gorevId, CancellationToken ct = default);
    /// <summary>Silinen görevi geri getirir ("Geri al").</summary>
    Task GeriYukleAsync(int gorevId, CancellationToken ct = default);

    Task<int> MaddeEkleAsync(int gorevId, string metin, CancellationToken ct = default);
    Task MaddeAyarlaAsync(int maddeId, bool tamamlandi, CancellationToken ct = default);
    Task MaddeSilAsync(int maddeId, CancellationToken ct = default);
    Task YorumEkleAsync(int gorevId, string icerik, CancellationToken ct = default);
    /// <summary>Görevin etiketlerini verilen adlarla değiştirir; olmayan etiketler oluşturulur.</summary>
    Task EtiketleriAyarlaAsync(int gorevId, IEnumerable<string> adlar, CancellationToken ct = default);
}

public interface IAyarServisi
{
    /// <summary>Oturumdaki kullanıcının kayıtlı tema anahtarı; hiç seçmediyse null.</summary>
    Task<string?> TemaGetirAsync(CancellationToken ct = default);
    Task TemaKaydetAsync(string tema, CancellationToken ct = default);
}

public interface IPanelServisi
{
    /// <summary>Oturumdaki kullanıcının ana paneli. Yöneticiler her şeyi, diğerleri yalnızca kendi proje ve ekiplerini görür.</summary>
    Task<PanelDto> GetirAsync(CancellationToken ct = default);
}

public interface IOrnekVeriServisi
{
    /// <summary>Boş bir veritabanında paneli denemek için örnek ekip, proje ve görev ekler. Zaten eklenmişse hiçbir şey yapmaz.</summary>
    Task<bool> EkleAsync(CancellationToken ct = default);
}

public interface IVeritabaniHazirlayici
{
    /// <summary>Migration'ları uygular ve ilk verileri (roller, yetkiler, yönetici) ekler.</summary>
    Task HazirlaAsync(CancellationToken ct = default);
}
