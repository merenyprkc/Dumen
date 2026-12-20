using System.Globalization;
using System.Text.RegularExpressions;

namespace Dumen.AI;

/// <summary>
/// "2 gün sonra", "4 ocak", "cuma" gibi ifadeleri tarihe çevirir. Küçük modeller gün hesabında sık yanıldığı için
/// hesabı model değil kod yapar; model kullanıcının yazdığını olduğu gibi iletir.
/// </summary>
internal static partial class AsistanTarihi
{
    public const string Tarif = "Kullanıcının yazdığı gibi ver, kendin hesaplama: \"yarın\", \"2 gün sonra\", \"4 ocak\", \"cuma\" ya da yyyy-MM-dd. Söylenmediyse null";

    private static readonly string[] Aylar = ["ocak", "subat", "mart", "nisan", "mayis", "haziran", "temmuz", "agustos", "eylul", "ekim", "kasim", "aralik"];
    private static readonly string[] Gunler = ["pazar", "pazartesi", "sali", "carsamba", "persembe", "cuma", "cumartesi"];
    private static readonly string[] Sayilar = ["sifir", "bir", "iki", "uc", "dort", "bes", "alti", "yedi", "sekiz", "dokuz", "on"];

    [GeneratedRegex(@"^(\d{1,3}|[a-z]+) (gun|hafta|ay) (sonra|sonraya|sonrasi|icinde|once)$")]
    private static partial Regex Goreli();

    [GeneratedRegex(@"^(\d{1,2}) ([a-z]+?)(?:'?[dt][ae]|'?y?[ae])?(?: (\d{4}))?(?: [a-z]+)?$")]
    private static partial Regex GunAy();

    public static DateTime Oku(string metin, DateTime bugun)
    {
        if (DateTime.TryParseExact(metin, ["yyyy-MM-dd", "yyyy-MM-ddTHH:mm:ss", "dd.MM.yyyy", "d.M.yyyy"],
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            return t.Date >= bugun.AddYears(-1) ? t.Date : throw Anlasilmadi(metin); // model yılı uydurmuş

        var s = AsistanArama.Sadelestir(metin).Replace('’', '\'');
        switch (s)
        {
            case "bugun" or "bugune": return bugun;
            case "yarin" or "yarina": return bugun.AddDays(1);
            case "dun": return bugun.AddDays(-1);
            case "haftaya" or "gelecek hafta" or "onumuzdeki hafta": return bugun.AddDays(7);
        }

        var m = Goreli().Match(s);
        if (m.Success)
        {
            var n = int.TryParse(m.Groups[1].Value, out var sayi) ? sayi : Array.IndexOf(Sayilar, m.Groups[1].Value);
            if (n < 0) throw Anlasilmadi(metin);
            if (m.Groups[3].Value == "once") n = -n;
            return m.Groups[2].Value switch { "gun" => bugun.AddDays(n), "hafta" => bugun.AddDays(7 * n), _ => bugun.AddMonths(n) };
        }

        m = GunAy().Match(s);
        if (m.Success && Array.IndexOf(Aylar, m.Groups[2].Value) + 1 is > 0 and var ay)
        {
            var gun = int.Parse(m.Groups[1].Value);
            // Yıl söylenmediyse en yakın gelecek: aralıkta yazılan "4 ocak" gelecek yıldır
            var yil = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : bugun.Year;
            if (!m.Groups[3].Success && (ay, gun).CompareTo((bugun.Month, bugun.Day)) < 0) yil++;
            if (gun < 1 || gun > DateTime.DaysInMonth(yil, ay)) throw Anlasilmadi(metin);
            return new DateTime(yil, ay, gun);
        }

        // Gün adı: bugünden sonraki ilk o gün ("cuma", "cumaya", "cuma günü")
        var ad = s.Split(' ')[0];
        var g = Array.FindIndex(Gunler, x => ad == x || ad == x + "ya" || ad == x + "ye" || ad == x + "a");
        if (g >= 0 && (s == ad || s == ad + " gunu" || s == ad + " gunune"))
            return bugun.AddDays(((g - (int)bugun.DayOfWeek + 6) % 7 + 7) % 7 + 1);
        throw Anlasilmadi(metin);
    }

    private static ArgumentException Anlasilmadi(string metin) =>
        new($"\"{metin}\" tarihi anlaşılamadı. \"2 gün sonra\", \"4 ocak\" ya da yyyy-MM-dd biçiminde ver.");
}
