namespace Dumen.WinForms;

/// <summary>Dümen renk paleti ve ortak yazı tipleri.</summary>
internal static class Marka
{
    public const string YesilHex = "#607456", KremHex = "#EEE0CC", KiremitHex = "#BA6A4C", BordoHex = "#7B2525";

    public static readonly Color Yesil = ColorTranslator.FromHtml(YesilHex);
    public static readonly Color Krem = ColorTranslator.FromHtml(KremHex);
    public static readonly Color Kiremit = ColorTranslator.FromHtml(KiremitHex);
    public static readonly Color Bordo = ColorTranslator.FromHtml(BordoHex);

    /// <summary>Krem zemin üstündeki yazılar için koyu kahve (saf siyah değil).</summary>
    public static readonly Color Metin = ColorTranslator.FromHtml("#2E2A24");
    public static readonly Color SoluMetin = ColorTranslator.FromHtml("#7A6F60");

    /// <summary>Pencere zemini, kart zemini, kart kenarı ve seçili menü zemini.</summary>
    public static readonly Color Zemin = ColorTranslator.FromHtml("#EFE3D1");
    public static readonly Color KremAcik = ColorTranslator.FromHtml("#FBF6EE");
    public static readonly Color Kenar = ColorTranslator.FromHtml("#E3D3BC");
    public static readonly Color YesilAcik = ColorTranslator.FromHtml("#DCE3D3");
    public static readonly Color BordoAcik = ColorTranslator.FromHtml("#F3DCD6");
    public static readonly Color KiremitAcik = ColorTranslator.FromHtml("#F4E0D6");
    public static readonly Color BarZemin = ColorTranslator.FromHtml("#EADCC6");

    /// <summary>Gecikme ve hata vurgusu.</summary>
    public static Color Uyari => Bordo;

    public static Font Yazi(float boyut, FontStyle stil = FontStyle.Regular) => new("Segoe UI", boyut, stil);
    public static Font Kalin(float boyut) => new("Segoe UI Semibold", boyut);

    /// <summary>İnce çizgi ikonlar için Windows 11 simge yazı tipi (yoksa Windows 10'unki).</summary>
    public static Font Simge(float boyut) =>
        new(FontFamily.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets", boyut);

    /// <summary>Kişi baş harfleri için sabit, isme göre değişen avatar rengi.</summary>
    public static Color AvatarRengi(string ad)
    {
        Color[] renkler = [Yesil, Kiremit, Bordo, ColorTranslator.FromHtml("#6E5D45"), ColorTranslator.FromHtml("#4C6B8A")];
        var h = 0;
        foreach (var c in ad) h = h * 31 + c;
        return renkler[Math.Abs(h % renkler.Length)];
    }

    public static string BasHarfler(string ad)
    {
        var parcalar = ad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parcalar.Length switch
        {
            0 => "?",
            1 => parcalar[0][..1].ToUpper(new System.Globalization.CultureInfo("tr-TR")),
            _ => (parcalar[0][..1] + parcalar[^1][..1]).ToUpper(new System.Globalization.CultureInfo("tr-TR")),
        };
    }
}
