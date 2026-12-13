namespace Dumen.WinForms;

/// <summary>Dümen renk paleti: yeşil, krem, kiremit, bordo.</summary>
internal static class Marka
{
    public static readonly Color Yesil = ColorTranslator.FromHtml("#607456");
    public static readonly Color Krem = ColorTranslator.FromHtml("#EEE0CC");
    public static readonly Color Kiremit = ColorTranslator.FromHtml("#BA6A4C");
    public static readonly Color Bordo = ColorTranslator.FromHtml("#7B2525");

    /// <summary>Krem zemin üstündeki yazılar için koyu kahve (okunabilirlik).</summary>
    public static readonly Color Metin = ColorTranslator.FromHtml("#2E2A24");
    public static readonly Color SoluMetin = ColorTranslator.FromHtml("#7A6F60");

    /// <summary>Kremin biraz açığı: kart ve tablo zeminleri.</summary>
    public static readonly Color KremAcik = ColorTranslator.FromHtml("#F7F0E4");

    /// <summary>Gecikme ve hata vurgusu.</summary>
    public static Color Uyari => Bordo;
}
