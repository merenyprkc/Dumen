namespace Dumen.Application.Dto;

/// <summary>Göreve eklenmiş dosya.</summary>
public sealed record EkDto(int Id, string DosyaAdi, long Boyut, string Yukleyen, DateTime Tarih, bool BenimMi, bool SilebilirMi)
{
    public bool ResimMi => DosyaTurleri.ResimMi(DosyaAdi);
}

/// <summary>Tek dosyalık yükleme izni. Ad, sunucunun temizlediği dosya adıdır.</summary>
public sealed record YuklemeIzniDto(string Adres, string Yol, string Ad);

public sealed record IndirmeIzniDto(string Adres, string Ad);

/// <summary>Dosya adından türünü anlar.</summary>
public static class DosyaTurleri
{
    /// <summary>Eklenebilecek en büyük dosya (Supabase'in ücretsiz planındaki sınırın altında).</summary>
    public const long EnBuyukBoyut = 25L * 1024 * 1024;

    /// <summary>Boyut uygunsa null, değilse kullanıcıya gösterilecek açıklama.</summary>
    public static string? BoyutHatasi(long bayt) => bayt <= 0 ? "Dosya boş."
        : bayt > EnBuyukBoyut ? $"Dosya en çok {Boyut(EnBuyukBoyut)} olabilir; bu dosya {Boyut(bayt)}."
        : null;

    /// <summary>WebP'ye çevrilebilen resimler. GIF (hareketli olabilir) ve SVG olduğu gibi kalır.</summary>
    public static readonly string[] Cevrilebilen = [".jpg", ".jpeg", ".png", ".bmp", ".heic", ".heif", ".tif", ".tiff"];

    private static readonly string[] Resimler = [.. Cevrilebilen, ".webp", ".gif", ".svg"];

    public static bool ResimMi(string ad) => Resimler.Contains(Path.GetExtension(ad).ToLowerInvariant());

    /// <summary>
    /// Çift tıklanınca Windows'un program gibi çalıştırdığı türler. Bir üye bunları eklerse, eke tıklayan kişinin
    /// bilgisayarında uyarısız çalışabilirdi; bu yüzden eklenemez ve açılmaz.
    /// </summary>
    private static readonly HashSet<string> Calistirilabilen = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".com", ".scr", ".pif", ".cpl", ".msi", ".msp", ".mst", ".msix", ".msixbundle", ".appx", ".appxbundle",
        ".appinstaller", ".application", ".appref-ms", ".bat", ".cmd", ".ps1", ".psm1", ".psd1", ".ps1xml", ".psc1",
        ".vb", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".wsc", ".hta", ".jar", ".lnk", ".url", ".scf", ".reg",
        ".inf", ".msc", ".gadget", ".dll", ".sys", ".ocx", ".chm", ".hlp", ".iso", ".img", ".vhd", ".vhdx",
        ".library-ms", ".settingcontent-ms", ".search-ms", ".diagcab", ".xll", ".xlam", ".ppam", ".docm", ".dotm",
        ".xlsm", ".xltm", ".pptm", ".potm", ".sldm",
    };

    /// <summary>Windows sondaki nokta ve boşlukları atar ("a.exe." → "a.exe"); uzantıya ondan sonra bakılır.</summary>
    public static bool CalistirilabilirMi(string ad) =>
        Calistirilabilen.Contains(Path.GetExtension(ad.TrimEnd('.', ' ')));

    /// <summary>Dosya eklenebilirse null, eklenemezse kullanıcıya gösterilecek açıklama.</summary>
    public static string? TurHatasi(string ad) => CalistirilabilirMi(ad)
        ? $"Program ya da betik dosyaları ({Path.GetExtension(ad.TrimEnd('.', ' ')).ToLowerInvariant()}) güvenlik için eklenemez. Gerekirse .zip içinde ekle."
        : null;

    public static string IcerikTuru(string ad) => Path.GetExtension(ad).ToLowerInvariant() switch
    {
        ".webp" => "image/webp",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".svg" => "image/svg+xml",
        ".pdf" => "application/pdf",
        ".txt" or ".md" or ".csv" => "text/plain; charset=utf-8",
        ".zip" => "application/zip",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        _ => "application/octet-stream",
    };

    /// <summary>"340 KB", "2,4 MB" gibi.</summary>
    public static string Boyut(long bayt) => bayt switch
    {
        < 1024 => $"{bayt} B",
        < 1024 * 1024 => $"{bayt / 1024.0:0} KB",
        _ => $"{bayt / 1024.0 / 1024.0:0.#} MB",
    };
}
