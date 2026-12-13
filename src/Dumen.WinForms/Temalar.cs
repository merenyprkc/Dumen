using DevExpress.LookAndFeel;

namespace Dumen.WinForms;

/// <summary>Seçilebilir temalar. Anahtar, kullanıcının kaydına yazılan kısa addır.</summary>
internal static class Temalar
{
    public const string Varsayilan = "Dumen";

    public static readonly IReadOnlyList<(string Anahtar, string Ad)> Liste =
    [
        ("Dumen", "Dümen (varsayılan)"),
        ("WXI", "Açık"),
        ("Office2019Colorful", "Office 2019 renkli"),
        ("Office2019White", "Office 2019 beyaz"),
        ("Office2019DarkGray", "Office 2019 koyu gri"),
        ("Office2019Black", "Office 2019 siyah"),
    ];

    /// <summary>Şu an uygulanan temanın anahtarı.</summary>
    public static string Gecerli { get; private set; } = Varsayilan;

    /// <summary>Bilinmeyen veya boş anahtarda varsayılan tema uygulanır.</summary>
    public static void Uygula(string? anahtar)
    {
        // Eski ayar dosyalarındaki "Office2019" adı da çalışsın
        if (anahtar == "Office2019") anahtar = "Office2019Colorful";
        if (anahtar is null || !Liste.Any(t => t.Anahtar == anahtar)) anahtar = Varsayilan;

        var stil = anahtar switch
        {
            "Office2019Colorful" => SkinStyle.Office2019Colorful,
            "Office2019White" => SkinStyle.Office2019White,
            "Office2019DarkGray" => SkinStyle.Office2019DarkGray,
            "Office2019Black" => SkinStyle.Office2019Black,
            _ => SkinStyle.WXI,
        };
        UserLookAndFeel.Default.SetSkinStyle(stil);
        // "Dumen" teması: açık WXI zemini; marka renkleri üst çubuk, kartlar ve vurgularda elle verilir
        // (SkinMaskColor WXI'de bütün kaplamayı soluk bırakıyordu).
        Gecerli = anahtar;
    }
}
