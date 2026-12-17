using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;

namespace Dumen.WinForms;

/// <summary>Seçilebilir temalar. Anahtar, kullanıcının kaydına yazılan kısa addır.</summary>
internal static class Temalar
{
    public const string Varsayilan = "Dumen";
    private const string PaletAdi = "Dümen";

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

    /// <summary>Dümen teması açıkken true: ekranlar krem zemine göre çizilir.</summary>
    public static bool DumenMi => Gecerli == "Dumen";

    /// <summary>Bilinmeyen veya boş anahtarda varsayılan tema uygulanır.</summary>
    public static void Uygula(string? anahtar)
    {
        // Eski ayar dosyalarındaki "Office2019" adı da çalışsın
        if (anahtar == "Office2019") anahtar = "Office2019Colorful";
        if (anahtar is null || !Liste.Any(t => t.Anahtar == anahtar)) anahtar = Varsayilan;

        if (anahtar == "Dumen")
            DumenPaletiniUygula();
        else
            UserLookAndFeel.Default.SetSkinStyle(anahtar switch
            {
                "Office2019Colorful" => SkinStyle.Office2019Colorful,
                "Office2019White" => SkinStyle.Office2019White,
                "Office2019DarkGray" => SkinStyle.Office2019DarkGray,
                "Office2019Black" => SkinStyle.Office2019Black,
                _ => SkinStyle.WXI,
            });
        Gecerli = anahtar;
    }

    /// <summary>
    /// "Basic" kaplamasına marka paletini ekler: krem zemin, açık krem kart ve kutular, zeytin yeşili vurgu,
    /// koyu kahve yazı. Bütün DevExpress kontrolleri bu renklerle çizilir.
    /// </summary>
    private static void DumenPaletiniUygula()
    {
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Basic);
        var kaplama = CommonSkins.GetSkin(UserLookAndFeel.Default);
        if (!kaplama.CustomSvgPalettes.Keys.Any(k => k.Name == PaletAdi))
        {
            var p = new SvgPalette();
            void Renk(string ad, string hex) => p.Colors.Add(new SvgColor(ad, ColorTranslator.FromHtml(hex)));
            Renk("Paint", "#EFE3D1");              // pencere ve panel zemini
            Renk("Paint High", "#FBF6EE");         // kutular, tablolar, kartlar
            Renk("Paint Shadow", "#E5D6C0");       // başlık şeritleri, ayraçlar
            Renk("Paint Deep", "#D8C5AA");
            Renk("Brush", "#2E2A24");              // yazı
            Renk("Brush Light", "#7A6F60");        // soluk yazı
            Renk("Brush High", "#2E2A24");
            Renk("Brush Major", "#CDB99C");        // kenarlıklar
            Renk("Brush Minor", "#E3D3BC");
            Renk("Accent Paint", Marka.YesilHex);  // düğme, seçim, ilerleme
            Renk("Accent Paint Light", "#DCE3D3");
            Renk("Accent Paint Dark", "#4C5D44");
            Renk("Accent Brush", "#FFFFFF");
            Renk("Accent Brush Light", "#A9B89F");
            Renk("Key Paint", "#2E2A24");
            Renk("Key Brush", "#FBF6EE");
            Renk("Key Brush Light", "#7A6F60");
            Renk("Red", Marka.BordoHex);
            Renk("Green", Marka.YesilHex);
            Renk("Yellow", Marka.KiremitHex);
            Renk("Blue", "#4C6B8A");
            Renk("Black", "#2E2A24");
            Renk("Gray", "#7A6F60");
            Renk("White", "#FFFFFF");
            kaplama.CustomSvgPalettes.Add(new SvgPaletteKey(kaplama.CustomSvgPalettes.Count, PaletAdi), p);
        }
        UserLookAndFeel.Default.SetSkinStyle("Basic", PaletAdi);
    }
}
