using Dumen.Domain;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Sunucu;

namespace Dumen.Application.Servisler;

public interface IKimlikServisi
{
    /// <summary>
    /// Başarılıysa oturumu başlatır ve kullanıcının son çalıştığı ekibe girer (ekibi yoksa oturumun EkipId'si boş kalır).
    /// Hatalı girişlerde hesap kilitlenir.
    /// </summary>
    [GirisGerekmez]
    Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string sifre, CancellationToken ct = default);
    /// <summary>Yeni hesap açar ve oturumu başlatır.</summary>
    [GirisGerekmez]
    Task<GirisSonucu> KaydolAsync(KayitDto dto, CancellationToken ct = default);
    [EkipGerekmez]
    Task SifreDegistirAsync(string eskiSifre, string yeniSifre, CancellationToken ct = default);
    /// <summary>
    /// Hesabın e-postasına şifre sıfırlama kodu gönderir. Hesap yoksa ya da gönderim sınırı dolduysa da hata vermez;
    /// hesabın olup olmadığı buradan anlaşılmaz.
    /// </summary>
    [GirisGerekmez]
    Task SifreKoduGonderAsync(string kullaniciAdi, CancellationToken ct = default);
    /// <summary>Kod doğruysa yeni şifreyi kaydeder, diğer bütün oturumları kapatır ve oturumu başlatır.</summary>
    [GirisGerekmez]
    Task<GirisSonucu> SifreSifirlaAsync(string kullaniciAdi, string kod, string yeniSifre, CancellationToken ct = default);
}

/// <summary>Sunucunun gönderdiği e-postalar.</summary>
public interface IEpostaGonderici
{
    /// <summary>E-posta servisinin anahtarı girilmiş mi?</summary>
    bool Hazir { get; }
    /// <summary>Gönderilemezse hata fırlatmaz, sunucunun günlüğüne yazar.</summary>
    Task SifreKoduGonderAsync(string eposta, string kod, int gecerlilikDakika);
}

/// <summary>Sunucudaki oturum: masaüstü, yetkilerinin güncel olup olmadığını buradan öğrenir.</summary>
public interface IOturumServisi
{
    /// <summary>Seçili ekipteki güncel rolüm ve yetkilerim. Ekipten çıkarıldıysam EkipId boş gelir.</summary>
    [EkipGerekmez]
    Task<OturumBilgisi> GetirAsync(CancellationToken ct = default);
    /// <summary>Oturum anahtarını geçersiz kılar.</summary>
    [EkipGerekmez]
    Task CikisYapAsync(CancellationToken ct = default);
}

/// <summary>Ekip kurma, koda katılma, onay, üyeler, alt ekipler ve roller.</summary>
public interface IEkipServisi
{
    /// <summary>Ekibi kurar, kuranı yönetici rolüyle ekler ve oturumu bu ekibe geçirir. roller boşsa varsayılan roller kullanılır.</summary>
    [EkipGerekmez]
    Task<int> KurAsync(string ad, IReadOnlyList<RolTaslakDto>? roller = null, CancellationToken ct = default);
    /// <summary>Davet koduyla katılma isteği gönderir; onaylanana kadar ekip açılmaz. Ekibin adını döner.</summary>
    [EkipGerekmez]
    Task<string> KatilAsync(string davetKodu, CancellationToken ct = default);
    [EkipGerekmez]
    Task<BekleyenIstekDto?> BekleyenIstegimAsync(CancellationToken ct = default);
    /// <summary>Kullanıcının onay bekleyen bütün katılma istekleri (birden çok ekibe istek gönderilebilir).</summary>
    [EkipGerekmez]
    Task<IReadOnlyList<BekleyenIstekDto>> BekleyenIsteklerimAsync(CancellationToken ct = default);
    /// <summary>Onaylama yetkim olan bütün ekiplere gelen, yanıt bekleyen istekler (yalnızca seçili ekip değil).</summary>
    [EkipGerekmez]
    Task<IReadOnlyList<IstekBildirimiDto>> OnayimiBekleyenlerAsync(CancellationToken ct = default);
    [EkipGerekmez]
    Task IstegiGeriCekAsync(int uyelikId, CancellationToken ct = default);
    [EkipGerekmez]
    Task<IReadOnlyList<EkipSecenekDto>> EkiplerimAsync(CancellationToken ct = default);
    /// <summary>Oturumu verilen ekibe geçirir (yetkiler ve kapsam yeniden yüklenir).</summary>
    [EkipGerekmez]
    Task EkibeGecAsync(int ekipId, CancellationToken ct = default);
    /// <summary>Oturumdaki ekibin yetkilerini veritabanından yeniden okur (ör. kendi rolü değişince).</summary>
    [EkipGerekmez]
    Task OturumuYenileAsync(CancellationToken ct = default);
    /// <summary>Oturumdaki yetkiler veritabanındakiyle aynı mı? Üye çıkarıldıysa ya da rolü değiştiyse false.</summary>
    [EkipGerekmez]
    Task<bool> OturumGuncelMiAsync(CancellationToken ct = default);

    Task<EkipDetayDto> GetirAsync(CancellationToken ct = default);
    /// <summary>Ekibin aktif üyeleri: görev atama listeleri için.</summary>
    Task<IReadOnlyList<SecenekDto>> UyeSecenekleriAsync(CancellationToken ct = default);
    Task<int> BekleyenIstekSayisiAsync(CancellationToken ct = default);
    Task IstegiYanitlaAsync(int uyelikId, bool onay, int? rolId = null, int? altEkipId = null, CancellationToken ct = default);
    Task UyeyiGuncelleAsync(int uyelikId, int? rolId, int? altEkipId, CancellationToken ct = default);
    Task UyeyiCikarAsync(int uyelikId, CancellationToken ct = default);

    Task<int> AltEkipKaydetAsync(int id, string ad, CancellationToken ct = default);
    Task AltEkipSilAsync(int id, CancellationToken ct = default);

    Task<int> RolKaydetAsync(RolTaslakDto rol, CancellationToken ct = default);
    Task RolSilAsync(int id, CancellationToken ct = default);

    Task<string> DavetKodunuYenileAsync(CancellationToken ct = default);
    Task AdDegistirAsync(string ad, CancellationToken ct = default);
}

public interface IProjeServisi
{
    Task<IReadOnlyList<ProjeOzetDto>> ListeleAsync(bool arsivDahil = false, CancellationToken ct = default);
    Task<ProjeDetayDto?> GetirAsync(int id, CancellationToken ct = default);
    Task<int> KaydetAsync(ProjeKaydetDto dto, CancellationToken ct = default);
    Task ArsivleAsync(int id, bool arsiv, CancellationToken ct = default);
    /// <summary>Projeyi görevleri, yorumları ve dosyalarıyla birlikte siler. Uygulamadan geri alınamaz.</summary>
    Task SilAsync(int id, CancellationToken ct = default);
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
    [EkipGerekmez]
    Task<string?> TemaGetirAsync(CancellationToken ct = default);
    [EkipGerekmez]
    Task TemaKaydetAsync(string tema, CancellationToken ct = default);
}

public interface IPanelServisi
{
    /// <summary>Oturumdaki kullanıcının ana paneli. Yöneticiler her şeyi, diğerleri yalnızca kendi proje ve ekiplerini görür.</summary>
    Task<PanelDto> GetirAsync(CancellationToken ct = default);
}

public interface ITakvimServisi
{
    /// <summary>İki tarih arasındaki (ikisi de dahil) son tarihler. Üye yalnızca kendi görevlerini ve projelerini görür.</summary>
    Task<TakvimDto> GetirAsync(DateTime ilkGun, DateTime sonGun, CancellationToken ct = default);
}

public interface IRaporServisi
{
    /// <summary>Görebildiğim projelerin ve görevlerin raporu. Üye yalnızca kendi görevlerini görür.</summary>
    Task<RaporDto> GetirAsync(CancellationToken ct = default);
}

public interface IOrnekVeriServisi
{
    /// <summary>Oturumdaki ekibe örnek alt ekip, proje ve görev ekler (görevler ekibin üyelerine dağıtılır). Zaten eklenmişse hiçbir şey yapmaz.</summary>
    Task<bool> EkleAsync(CancellationToken ct = default);
}

public interface IVeritabaniHazirlayici
{
    /// <summary>Migration'ları uygular ve ilk verileri (yetki listesi, asistan ayarları) ekler.</summary>
    Task HazirlaAsync(CancellationToken ct = default);
}

/// <summary>Görevlere eklenen dosyalar. Resimler yüklenmeden önce küçültülüp WebP'ye çevrilir.</summary>
public interface IEkServisi
{
    /// <summary>Dosya deposu ayarlanmış mı? Değilse ekler bölümü nasıl açılacağını anlatır.</summary>
    bool Hazir { get; }

    Task<IReadOnlyList<EkDto>> ListeleAsync(int gorevId, CancellationToken ct = default);

    /// <summary>Dosyayı yükler; resimse WebP'ye çevrilir. Kaydedilen dosyanın adını döner.</summary>
    Task<EkDto> YukleAsync(int gorevId, string dosyaAdi, byte[] icerik, CancellationToken ct = default);

    Task<(string DosyaAdi, byte[] Icerik)> IndirAsync(int ekId, CancellationToken ct = default);

    /// <summary>Kendi yüklediğini ya da görevi düzenleme yetkisi varsa her eki siler.</summary>
    Task SilAsync(int ekId, CancellationToken ct = default);
}

/// <summary>
/// Eklerin sunucu tarafı: kayıtlar ve geçici izinli adresler. Dosyanın kendisi sunucudan geçmez, masaüstü bu adreslerle
/// doğrudan depoya yükler ve depodan indirir. Deponun anahtarı yalnızca sunucuda durur.
/// </summary>
public interface IEkKayitServisi
{
    Task<IReadOnlyList<EkDto>> ListeleAsync(int gorevId, CancellationToken ct = default);
    /// <summary>Yetkiyi ve boyutu denetler, tek dosyalık yükleme izni verir.</summary>
    Task<YuklemeIzniDto> YuklemeIzniAsync(int gorevId, string dosyaAdi, long boyut, CancellationToken ct = default);
    /// <summary>Yüklenen dosyayı depoda doğrulayıp göreve ekler.</summary>
    Task<EkDto> YuklemeyiBitirAsync(int gorevId, string dosyaAdi, string yol, CancellationToken ct = default);
    Task<IndirmeIzniDto> IndirmeIzniAsync(int ekId, CancellationToken ct = default);
    Task SilAsync(int ekId, CancellationToken ct = default);
}

/// <summary>Dosyaların durduğu yer (Supabase Storage). Yollar ekip ve görev numarasıyla başlar.</summary>
public interface IDosyaDeposu
{
    bool Hazir { get; }
    /// <summary>Yalnızca bu yola, bir kez yükleme yapılabilen geçici adres.</summary>
    Task<string> YuklemeAdresiAsync(string yol, CancellationToken ct = default);
    /// <summary>Kısa süre geçerli indirme adresi.</summary>
    Task<string> IndirmeAdresiAsync(string yol, CancellationToken ct = default);
    /// <summary>Dosyanın boyutu; depoda yoksa null.</summary>
    Task<long?> BoyutAsync(string yol, CancellationToken ct = default);
    Task SilAsync(IReadOnlyCollection<string> yollar, CancellationToken ct = default);
}

/// <summary>Resmi küçültüp WebP'ye çevirir.</summary>
public interface IResimDonusturucu
{
    /// <summary>Çevrilemezse (bozuk dosya, desteklenmeyen tür) null döner; dosya olduğu gibi yüklenir.</summary>
    byte[]? WebpYap(byte[] resim);
}
