namespace Dumen.Api;

/// <summary>
/// İsteği gönderen bilgisayarın adresi (deneme sınırı için). Render'ın önündeki Cloudflare, gerçek adresi
/// CF-Connecting-IP başlığına kendisi yazar ve gelen değeri ezer. X-Forwarded-For'a güvenilmez: istemci oraya
/// istediğini yazabilir ve Render bu değeri silmeden sonuna ekleme yapar.
/// </summary>
public static class IstemciAdresi
{
    public const string CloudflareBasligi = "CF-Connecting-IP";

    public static string Bul(HttpContext c) =>
        c.Request.Headers[CloudflareBasligi].ToString() is { Length: > 0 } cf
            ? cf.Trim()
            : c.Connection.RemoteIpAddress?.ToString() ?? "?";
}
