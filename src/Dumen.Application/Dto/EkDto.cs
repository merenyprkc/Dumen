namespace Dumen.Application.Dto;

/// <summary>Göreve eklenmiş dosya.</summary>
public sealed record EkDto(int Id, string DosyaAdi, long Boyut, string Yukleyen, DateTime Tarih, bool BenimMi, bool SilebilirMi)
{
    public bool ResimMi => DosyaTurleri.ResimMi(DosyaAdi);
}

/// <summary>Dosya adından türünü anlar.</summary>
public static class DosyaTurleri
{
    /// <summary>WebP'ye çevrilebilen resimler. GIF (hareketli olabilir) ve SVG olduğu gibi kalır.</summary>
    public static readonly string[] Cevrilebilen = [".jpg", ".jpeg", ".png", ".bmp", ".heic", ".heif", ".tif", ".tiff"];

    private static readonly string[] Resimler = [.. Cevrilebilen, ".webp", ".gif", ".svg"];

    public static bool ResimMi(string ad) => Resimler.Contains(Path.GetExtension(ad).ToLowerInvariant());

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
