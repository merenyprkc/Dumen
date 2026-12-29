namespace Dumen.Domain;

/// <summary>Kod bazlı yetki sabitleri. Yeni yetki eklenince veritabanına da otomatik girer.</summary>
public static class Yetkiler
{
    // Ekip
    public const string EkipAyarYonet = "Ekip.AyarYonet";
    public const string UyeOnayla = "Ekip.UyeOnayla";
    public const string UyeYonet = "Ekip.UyeYonet";
    public const string AltEkipYonet = "Ekip.AltEkipYonet";
    public const string RolYonet = "Ekip.RolYonet";
    // Proje
    public const string ProjeOlustur = "Proje.Olustur";
    public const string ProjeAyarYonet = "Proje.AyarYonet";
    public const string ButceGor = "Butce.Gor";
    // Görev
    public const string GorevDuzenle = "Gorev.Duzenle";
    public const string GorevDurumDegistir = "Gorev.DurumDegistir";
    public const string GorevSil = "Gorev.Sil";
    public const string YorumEkle = "Yorum.Ekle";
    public const string ZamanKaydiGir = "ZamanKaydi.Gir";
    // Asistan
    public const string AiKullan = "Ai.Kullan";
    public const string AiTopluDegisiklik = "Ai.TopluDegisiklik";

    public static readonly IReadOnlyList<(string Kod, string Aciklama, string Grup)> Tumu =
    [
        (EkipAyarYonet, "Ekip adını ve davet kodunu yönetme", "Ekip"),
        (UyeOnayla, "Katılma isteklerini onaylama", "Ekip"),
        (UyeYonet, "Üyelerin rolünü ve alt ekibini değiştirme, ekipten çıkarma", "Ekip"),
        (AltEkipYonet, "Alt ekip oluşturma ve düzenleme", "Ekip"),
        (RolYonet, "Rol oluşturma ve yetkilerini ayarlama", "Ekip"),
        (ProjeOlustur, "Proje oluşturma", "Proje"),
        (ProjeAyarYonet, "Proje ayarları, üyeler, arşivleme ve silme", "Proje"),
        (ButceGor, "Bütçe ve saatlik ücret görme", "Proje"),
        (GorevDuzenle, "Görev ekleme, düzenleme ve atama", "Görev"),
        (GorevDurumDegistir, "Görev durumunu değiştirme", "Görev"),
        (GorevSil, "Görev silme", "Görev"),
        (YorumEkle, "Yorum ve dosya ekleme", "Görev"),
        (ZamanKaydiGir, "Zaman kaydı girme", "Görev"),
        (AiKullan, "Asistanı kullanma", "Asistan"),
        (AiTopluDegisiklik, "Asistanla toplu değişiklik yapma", "Asistan"),
    ];
}

/// <summary>Yeni kurulan ekibe önerilen roller. Kullanıcı bunları değiştirebilir ya da kendi rollerini ekleyebilir.</summary>
public static class VarsayilanRoller
{
    public const string Yonetici = "Yönetici";
    public const string EkipLideri = "Ekip Lideri";
    public const string Uye = "Üye";

    public static readonly IReadOnlyList<(string Ad, RolKapsami Kapsam, string[] Yetkiler)> Tumu =
    [
        (Yonetici, RolKapsami.TumEkip, Domain.Yetkiler.Tumu.Select(y => y.Kod).ToArray()),
        (EkipLideri, RolKapsami.AltEkip,
        [
            Domain.Yetkiler.GorevDuzenle, Domain.Yetkiler.GorevDurumDegistir, Domain.Yetkiler.GorevSil,
            Domain.Yetkiler.YorumEkle, Domain.Yetkiler.ZamanKaydiGir, Domain.Yetkiler.AiKullan,
        ]),
        (Uye, RolKapsami.Kendisi, [Domain.Yetkiler.GorevDurumDegistir, Domain.Yetkiler.AiKullan]),
    ];
}
