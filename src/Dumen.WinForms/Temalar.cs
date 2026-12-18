using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;

namespace Dumen.WinForms;

/// <summary>
/// Seçilebilir temalar. Her tema bir renk paletidir: hem kendi çizdiğimiz ekranlar (<see cref="Marka"/>) hem de
/// DevExpress kontrolleri aynı paletle boyanır, böylece tema değişince ekranın tamamı uyumlu kalır.
/// Anahtar, kullanıcının kaydına yazılan kısa addır.
/// </summary>
internal static class Temalar
{
    public const string Varsayilan = "Dumen";

    public static readonly IReadOnlyList<(string Anahtar, string Ad)> Liste =
    [
        ("Dumen", "Dümen (krem, varsayılan)"),
        ("Acik", "Açık"),
        ("Koyu", "Koyu"),
    ];

    /// <summary>Şu an uygulanan temanın anahtarı.</summary>
    public static string Gecerli { get; private set; } = Varsayilan;

    /// <summary>Bilinmeyen veya boş anahtarda varsayılan tema uygulanır. Eski tema adları en yakın temaya çevrilir.</summary>
    public static void Uygula(string? anahtar)
    {
        anahtar = anahtar switch
        {
            "Office2019DarkGray" or "Office2019Black" => "Koyu",
            "WXI" or "Office2019" or "Office2019Colorful" or "Office2019White" => "Acik",
            _ when anahtar is not null && Liste.Any(t => t.Anahtar == anahtar) => anahtar,
            _ => Varsayilan,
        };
        var palet = anahtar switch { "Acik" => Marka.AcikPalet, "Koyu" => Marka.KoyuPalet, _ => Marka.DumenPaleti };
        Marka.Etkin = palet;
        KaplamayaUygula("Dümen " + anahtar, palet);
        Gecerli = anahtar;
    }

    /// <summary>"Basic" kaplamasına paleti ekleyip seçer. Bütün DevExpress kontrolleri bu renklerle çizilir.</summary>
    private static void KaplamayaUygula(string ad, Marka.Palet m)
    {
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Basic);
        var kaplama = CommonSkins.GetSkin(UserLookAndFeel.Default);
        if (!kaplama.CustomSvgPalettes.Keys.Any(k => k.Name == ad))
        {
            var p = new SvgPalette();
            void Renk(string isim, string hex) => p.Colors.Add(new SvgColor(isim, ColorTranslator.FromHtml(hex)));
            Renk("Paint", m.Zemin);                 // pencere ve panel zemini
            Renk("Paint High", m.KremAcik);         // kutular, tablolar, kartlar
            Renk("Paint Shadow", m.BarZemin);       // başlık şeritleri, ayraçlar
            Renk("Paint Deep", m.Kenar);
            Renk("Brush", m.Metin);                 // yazı
            Renk("Brush Light", m.SoluMetin);       // soluk yazı
            Renk("Brush High", m.Metin);
            Renk("Brush Major", m.Kenar);           // kenarlıklar
            Renk("Brush Minor", m.Kenar);
            Renk("Accent Paint", m.Yesil);          // düğme, seçim, ilerleme
            Renk("Accent Paint Light", m.YesilAcik);
            Renk("Accent Paint Dark", m.Yesil);
            Renk("Accent Brush", "#FFFFFF");
            Renk("Accent Brush Light", m.YesilAcik);
            Renk("Key Paint", m.Metin);
            Renk("Key Brush", m.KremAcik);
            Renk("Key Brush Light", m.SoluMetin);
            Renk("Red", m.Bordo);
            Renk("Green", m.Yesil);
            Renk("Yellow", m.Kiremit);
            Renk("Blue", "#4C6B8A");
            Renk("Black", m.Metin);
            Renk("Gray", m.SoluMetin);
            Renk("White", m.Koyu ? "#282925" : "#FFFFFF");
            kaplama.CustomSvgPalettes.Add(new SvgPaletteKey(kaplama.CustomSvgPalettes.Count, ad), p);
        }
        UserLookAndFeel.Default.SetSkinStyle("Basic", ad);
    }
}
