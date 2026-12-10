namespace Dumen.Domain;

/// <summary>Kod bazlı yetki sabitleri. Yeni yetki eklenince seed verisine de girer.</summary>
public static class Yetkiler
{
    public const string KullaniciYonet = "Kullanici.Yonet";
    public const string AiAyarYonet = "AiAyar.Yonet";
    public const string DenetimGor = "Denetim.Gor";
    public const string PortfoyYonet = "Portfoy.Yonet";
    public const string ProjeOlustur = "Proje.Olustur";
    public const string ProjeAyarYonet = "Proje.AyarYonet";
    public const string GorevDuzenle = "Gorev.Duzenle";
    public const string GorevSil = "Gorev.Sil";
    public const string YorumEkle = "Yorum.Ekle";
    public const string ZamanKaydiGir = "ZamanKaydi.Gir";
    public const string ButceGor = "Butce.Gor";
    public const string AiKullan = "Ai.Kullan";
    public const string AiTopluDegisiklik = "Ai.TopluDegisiklik";

    public static readonly IReadOnlyList<(string Kod, string Aciklama)> Tumu =
    [
        (KullaniciYonet, "Kullanıcı ve rol yönetimi"),
        (AiAyarYonet, "AI sağlayıcı ve kota ayarları"),
        (DenetimGor, "Denetim kaydını görme"),
        (PortfoyYonet, "Portföy oluşturma ve düzenleme"),
        (ProjeOlustur, "Proje oluşturma"),
        (ProjeAyarYonet, "Proje ayarları, üye ve iş akışı"),
        (GorevDuzenle, "Görev oluşturma ve düzenleme"),
        (GorevSil, "Görev silme"),
        (YorumEkle, "Yorum ve dosya ekleme"),
        (ZamanKaydiGir, "Zaman kaydı girme"),
        (ButceGor, "Bütçe ve saatlik ücret görme"),
        (AiKullan, "AI asistanını kullanma"),
        (AiTopluDegisiklik, "AI ile toplu değişiklik uygulama"),
    ];
}

public static class SistemRolleri
{
    public const string SistemYoneticisi = "Sistem Yöneticisi";
    public const string PortfoyYoneticisi = "Portföy Yöneticisi";
    public const string ProjeYoneticisi = "Proje Yöneticisi";
    public const string EkipUyesi = "Ekip Üyesi";
    public const string Izleyici = "İzleyici";
}
