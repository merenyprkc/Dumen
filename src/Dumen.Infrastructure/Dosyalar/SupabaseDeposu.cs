using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Dumen.Application.Servisler;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure.Dosyalar;

/// <summary>
/// Supabase Storage ayarı. Anahtar gizlidir: yalnızca appsettings.Local.json'da durur, git'e girmez.
/// Proje adresi verilmezse veritabanı bağlantısındaki kullanıcı adından ("postgres.&lt;proje&gt;") çıkarılır.
/// </summary>
public sealed record DepoAyari(string? Adres, string? Anahtar, string Klasor = "ekler")
{
    public const string Bolum = "Supabase";

    public static DepoAyari Olustur(string? adres, string? anahtar, string? baglantiDizesi) =>
        new(string.IsNullOrWhiteSpace(adres) ? AdresiBul(baglantiDizesi) : adres.TrimEnd('/'), string.IsNullOrWhiteSpace(anahtar) ? null : anahtar.Trim());

    internal static string? AdresiBul(string? baglantiDizesi)
    {
        if (baglantiDizesi is null) return null;
        var m = Regex.Match(baglantiDizesi, @"(?:^|;)\s*(?:Username|User Id|User ID|UserId)\s*=\s*postgres\.([a-z0-9]{10,40})\s*(?:;|$)", RegexOptions.IgnoreCase);
        if (m.Success) return $"https://{m.Groups[1].Value.ToLowerInvariant()}.supabase.co";
        m = Regex.Match(baglantiDizesi, @"(?:^|;)\s*(?:Host|Server)\s*=\s*db\.([a-z0-9]{10,40})\.supabase\.co", RegexOptions.IgnoreCase);
        return m.Success ? $"https://{m.Groups[1].Value.ToLowerInvariant()}.supabase.co" : null;
    }
}

/// <summary>
/// Dosyaları Supabase Storage'ın gizli (public olmayan) klasöründe tutar. Klasör yoksa ilk yüklemede açılır.
/// Ücretsiz planda toplam 1 GB alan ve dosya başına 50 MB sınır vardır.
/// </summary>
public sealed class SupabaseDeposu(DepoAyari ayar, HttpClient http, ILogger<SupabaseDeposu>? log = null) : IDosyaDeposu
{
    /// <summary>Supabase'e yüklenebilecek en büyük dosya (ücretsiz planın sınırının altında).</summary>
    public const long EnBuyukBoyut = 25L * 1024 * 1024;

    public bool Hazir => ayar.Adres is not null && ayar.Anahtar is not null;

    public async Task YukleAsync(string yol, byte[] icerik, string icerikTuru, CancellationToken ct = default)
    {
        using var cevap = await GonderAsync(HttpMethod.Post, $"object/{ayar.Klasor}/{Kodla(yol)}", icerik, icerikTuru, ct);
        if (cevap.IsSuccessStatusCode) return;
        var metin = await cevap.Content.ReadAsStringAsync(ct);
        if (!metin.Contains("Bucket not found", StringComparison.OrdinalIgnoreCase))
            throw await HataAsync(cevap, metin);

        await KlasorAcAsync(ct);
        using var ikinci = await GonderAsync(HttpMethod.Post, $"object/{ayar.Klasor}/{Kodla(yol)}", icerik, icerikTuru, ct);
        if (!ikinci.IsSuccessStatusCode) throw await HataAsync(ikinci, null);
    }

    public async Task<byte[]> IndirAsync(string yol, CancellationToken ct = default)
    {
        using var cevap = await GonderAsync(HttpMethod.Get, $"object/authenticated/{ayar.Klasor}/{Kodla(yol)}", null, null, ct);
        if (!cevap.IsSuccessStatusCode) throw await HataAsync(cevap, null);
        return await cevap.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task SilAsync(string yol, CancellationToken ct = default)
    {
        using var istek = Istek(HttpMethod.Delete, $"object/{ayar.Klasor}");
        istek.Content = JsonContent.Create(new { prefixes = new[] { yol } });
        using var cevap = await http.SendAsync(istek, ct);
        if (!cevap.IsSuccessStatusCode) throw await HataAsync(cevap, null);
    }

    private async Task KlasorAcAsync(CancellationToken ct)
    {
        using var istek = Istek(HttpMethod.Post, "bucket");
        istek.Content = JsonContent.Create(new { id = ayar.Klasor, name = ayar.Klasor, @public = false, file_size_limit = EnBuyukBoyut });
        using var cevap = await http.SendAsync(istek, ct);
        var metin = await cevap.Content.ReadAsStringAsync(ct);
        // Aynı anda başka bir bilgisayar açtıysa "already exists" gelir, sorun değil
        if (!cevap.IsSuccessStatusCode && !metin.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            throw await HataAsync(cevap, metin);
        log?.LogInformation("Supabase Storage'da '{Klasor}' klasörü açıldı", ayar.Klasor);
    }

    private async Task<HttpResponseMessage> GonderAsync(HttpMethod yontem, string yol, byte[]? icerik, string? tur, CancellationToken ct)
    {
        using var istek = Istek(yontem, yol);
        if (icerik is not null)
        {
            istek.Content = new ByteArrayContent(icerik);
            istek.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(tur ?? "application/octet-stream");
        }
        return await http.SendAsync(istek, ct);
    }

    private HttpRequestMessage Istek(HttpMethod yontem, string yol)
    {
        if (!Hazir) throw new InvalidOperationException("Dosya deposu ayarlanmamış.");
        var istek = new HttpRequestMessage(yontem, $"{ayar.Adres}/storage/v1/{yol}");
        istek.Headers.Add("apikey", ayar.Anahtar);
        // Eski tip (JWT) service_role anahtarı Authorization'da da gönderilir; yeni "sb_secret_" anahtarı apikey'de yeter
        if (ayar.Anahtar!.StartsWith("eyJ", StringComparison.Ordinal))
            istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ayar.Anahtar);
        return istek;
    }

    private static string Kodla(string yol) => string.Join('/', yol.Split('/').Select(Uri.EscapeDataString));

    private async Task<Exception> HataAsync(HttpResponseMessage cevap, string? metin)
    {
        metin ??= await cevap.Content.ReadAsStringAsync();
        log?.LogError("Supabase Storage hatası {Kod}: {Metin}", (int)cevap.StatusCode, metin.Length > 300 ? metin[..300] : metin);
        return cevap.StatusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                new InvalidOperationException("Dosya deposuna erişilemedi: Supabase anahtarı kabul edilmedi. appsettings.Local.json'daki anahtarı kontrol et."),
            HttpStatusCode.RequestEntityTooLarge => new InvalidOperationException("Dosya Supabase'in kabul ettiği boyuttan büyük."),
            HttpStatusCode.NotFound => new InvalidOperationException("Dosya depoda bulunamadı; silinmiş olabilir."),
            _ when metin.Contains("not found", StringComparison.OrdinalIgnoreCase) => new InvalidOperationException("Dosya depoda bulunamadı; silinmiş olabilir."),
            _ => new InvalidOperationException($"Dosya deposu hata verdi ({(int)cevap.StatusCode}). Biraz sonra tekrar dene."),
        };
    }
}

/// <summary>Anahtar yazılmadıysa kullanılan boş depo; ekler bölümü nasıl açılacağını anlatır.</summary>
public sealed class KapaliDepo : IDosyaDeposu
{
    public bool Hazir => false;
    private static InvalidOperationException Hata() => new("Dosya ekleme için Supabase anahtarı henüz yazılmadı.");
    public Task YukleAsync(string yol, byte[] icerik, string icerikTuru, CancellationToken ct = default) => throw Hata();
    public Task<byte[]> IndirAsync(string yol, CancellationToken ct = default) => throw Hata();
    public Task SilAsync(string yol, CancellationToken ct = default) => throw Hata();
}
