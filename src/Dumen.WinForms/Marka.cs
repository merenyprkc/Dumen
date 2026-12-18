namespace Dumen.WinForms;

/// <summary>Dümen renk paleti ve ortak yazı tipleri.</summary>
internal static class Marka
{
    /// <summary>Bir temanın bütün renkleri. Ekranlar renkleri her zaman <see cref="Marka"/> üzerinden okur.</summary>
    public sealed record Palet(
        string Yesil, string Krem, string Kiremit, string Bordo, string Metin, string SoluMetin,
        string Zemin, string KremAcik, string Kenar, string YesilAcik, string BordoAcik, string KiremitAcik, string BarZemin,
        bool Koyu = false);

    public static readonly Palet DumenPaleti = new(
        Yesil: "#607456", Krem: "#EEE0CC", Kiremit: "#BA6A4C", Bordo: "#7B2525", Metin: "#2E2A24", SoluMetin: "#7A6F60",
        Zemin: "#EFE3D1", KremAcik: "#FBF6EE", Kenar: "#E3D3BC", YesilAcik: "#DCE3D3", BordoAcik: "#F3DCD6", KiremitAcik: "#F4E0D6",
        BarZemin: "#EADCC6");

    public static readonly Palet AcikPalet = new(
        Yesil: "#4F7A5A", Krem: "#ECEEEA", Kiremit: "#C0643F", Bordo: "#A12C2C", Metin: "#1F2328", SoluMetin: "#666D75",
        Zemin: "#F3F4F1", KremAcik: "#FFFFFF", Kenar: "#DFE1DC", YesilAcik: "#E1ECE3", BordoAcik: "#F7E1E1", KiremitAcik: "#F8E7DF",
        BarZemin: "#E9EBE6");

    public static readonly Palet KoyuPalet = new(
        Yesil: "#7E9B70", Krem: "#2C2D29", Kiremit: "#D98A6B", Bordo: "#E58479", Metin: "#ECE6DC", SoluMetin: "#A59E92",
        Zemin: "#1D1E1B", KremAcik: "#282925", Kenar: "#3B3C37", YesilAcik: "#34402F", BordoAcik: "#4B2B28", KiremitAcik: "#4A3429",
        BarZemin: "#33342F", Koyu: true);

    private static Palet _p = DumenPaleti;
    private static Color R(string hex) => ColorTranslator.FromHtml(hex);

    /// <summary>Etkin palet. Değişince açık pencereler yeniden kurulmalıdır.</summary>
    public static Palet Etkin
    {
        get => _p;
        set
        {
            _p = value;
            (Yesil, Krem, Kiremit, Bordo, Metin, SoluMetin) = (R(value.Yesil), R(value.Krem), R(value.Kiremit), R(value.Bordo), R(value.Metin), R(value.SoluMetin));
            (Zemin, KremAcik, Kenar, YesilAcik, BordoAcik, KiremitAcik, BarZemin) =
                (R(value.Zemin), R(value.KremAcik), R(value.Kenar), R(value.YesilAcik), R(value.BordoAcik), R(value.KiremitAcik), R(value.BarZemin));
        }
    }

    public static Color Yesil { get; private set; } = R(DumenPaleti.Yesil);
    public static Color Krem { get; private set; } = R(DumenPaleti.Krem);
    public static Color Kiremit { get; private set; } = R(DumenPaleti.Kiremit);
    public static Color Bordo { get; private set; } = R(DumenPaleti.Bordo);

    /// <summary>Zemin üstündeki yazılar (saf siyah değil) ve soluk yazılar.</summary>
    public static Color Metin { get; private set; } = R(DumenPaleti.Metin);
    public static Color SoluMetin { get; private set; } = R(DumenPaleti.SoluMetin);

    /// <summary>Pencere zemini, kart zemini, kart kenarı ve seçili menü zemini.</summary>
    public static Color Zemin { get; private set; } = R(DumenPaleti.Zemin);
    public static Color KremAcik { get; private set; } = R(DumenPaleti.KremAcik);
    public static Color Kenar { get; private set; } = R(DumenPaleti.Kenar);
    public static Color YesilAcik { get; private set; } = R(DumenPaleti.YesilAcik);
    public static Color BordoAcik { get; private set; } = R(DumenPaleti.BordoAcik);
    public static Color KiremitAcik { get; private set; } = R(DumenPaleti.KiremitAcik);
    public static Color BarZemin { get; private set; } = R(DumenPaleti.BarZemin);

    private static Image? _logo;
    private static Icon? _simge;

    /// <summary>Dümen dümeni logosu (yazısız, saydam zemin).</summary>
    public static Image Logo => _logo ??= Image.FromStream(typeof(Marka).Assembly.GetManifestResourceStream("Dumen.Logo.png")!);

    /// <summary>Pencere ve görev çubuğu simgesi.</summary>
    public static Icon Simgesi => _simge ??= new Icon(typeof(Marka).Assembly.GetManifestResourceStream("Dumen.Simge.ico")!);

    /// <summary>Bütün pencerelerin varsayılan simgesini Dümen simgesi yapar (her formda ayrıca ayarlamaya gerek kalmaz).</summary>
    public static void VarsayilanSimgeyiAyarla()
    {
        var alan = typeof(Form).GetField("s_defaultIcon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                   ?? typeof(Form).GetField("defaultIcon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        alan?.SetValue(null, Simgesi);
    }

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
