using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Dumen.Application.Dto;
using Dumen.Application.Servisler;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure.Dosyalar;

/// <summary>
/// Supabase Storage ayarı. Anahtar gizlidir: yalnızca sunucunun ortam değişkeninde durur.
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
/// Dosyalar buradan geçmez: masaüstüne tek dosyalık, süreli adresler verilir.
/// Ücretsiz planda toplam 1 GB alan ve dosya başına 50 MB sınır vardır.
/// </summary>
public sealed class SupabaseDeposu(DepoAyari ayar, HttpClient http, ILogger<SupabaseDeposu>? log = null) : IDosyaDeposu
{
    private const int IndirmeSuresiSaniye = 120;
    /// <summary>Tek istekte silinen en çok dosya.</summary>
    private const int EnCokSilinen = 500;

    public bool Hazir => ayar.Adres is not null && ayar.Anahtar is not null;

    private volatile bool klasorHazir;

    public async Task<string> YuklemeAdresiAsync(string yol, CancellationToken ct = default)
    {
        if (!klasorHazir)
        {
            await KlasorAcAsync(ct);
            klasorHazir = true;
        }
        return await ImzaliAdresAsync($"object/upload/sign/{ayar.Klasor}/{Kodla(yol)}", new { }, "url", ct);
    }

    public Task<string> IndirmeAdresiAsync(string yol, CancellationToken ct = default) =>
        ImzaliAdresAsync($"object/sign/{ayar.Klasor}/{Kodla(yol)}", new { expiresIn = IndirmeSuresiSaniye }, "signedURL", ct);

    public async Task<long?> BoyutAsync(string yol, CancellationToken ct = default)
    {
        using var istek = Istek(HttpMethod.Get, $"object/info/{ayar.Klasor}/{Kodla(yol)}");
        using var cevap = await http.SendAsync(istek, ct);
        var metin = await cevap.Content.ReadAsStringAsync(ct);
        if (!cevap.IsSuccessStatusCode)
            return cevap.StatusCode == HttpStatusCode.NotFound || metin.Contains("not found", StringComparison.OrdinalIgnoreCase)
                ? null : throw await HataAsync(cevap, metin);
        using var json = JsonDocument.Parse(metin);
        return json.RootElement.GetProperty("size").GetInt64();
    }

    /// <summary>Supabase'ten süreli adres ister; cevaptaki adres depo köküne göredir.</summary>
    private async Task<string> ImzaliAdresAsync(string yol, object govde, string alan, CancellationToken ct)
    {
        using var istek = Istek(HttpMethod.Post, yol);
        istek.Content = JsonContent.Create(govde);
        using var cevap = await http.SendAsync(istek, ct);
        var metin = await cevap.Content.ReadAsStringAsync(ct);
        if (!cevap.IsSuccessStatusCode) throw await HataAsync(cevap, metin);
        using var json = JsonDocument.Parse(metin);
        return $"{ayar.Adres}/storage/v1{json.RootElement.GetProperty(alan).GetString()}";
    }

    public async Task SilAsync(IReadOnlyCollection<string> yollar, CancellationToken ct = default)
    {
        foreach (var parca in yollar.Chunk(EnCokSilinen))
        {
            using var istek = Istek(HttpMethod.Delete, $"object/{ayar.Klasor}");
            istek.Content = JsonContent.Create(new { prefixes = parca });
            using var cevap = await http.SendAsync(istek, ct);
            if (!cevap.IsSuccessStatusCode) throw await HataAsync(cevap, null);
        }
    }

    private async Task KlasorAcAsync(CancellationToken ct)
    {
        using var istek = Istek(HttpMethod.Post, "bucket");
        istek.Content = JsonContent.Create(new { id = ayar.Klasor, name = ayar.Klasor, @public = false, file_size_limit = DosyaTurleri.EnBuyukBoyut });
        using var cevap = await http.SendAsync(istek, ct);
        var metin = await cevap.Content.ReadAsStringAsync(ct);
        // Aynı anda başka bir bilgisayar açtıysa "already exists" gelir, sorun değil
        if (!cevap.IsSuccessStatusCode && !metin.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            throw await HataAsync(cevap, metin);
        log?.LogInformation("Supabase Storage'da '{Klasor}' klasörü açıldı", ayar.Klasor);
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
                new InvalidOperationException("Dosya deposuna erişilemedi: sunucudaki Supabase anahtarı kabul edilmedi."),
            HttpStatusCode.RequestEntityTooLarge => new InvalidOperationException("Dosya Supabase'in kabul ettiği boyuttan büyük."),
            HttpStatusCode.NotFound => new InvalidOperationException("Dosya depoda bulunamadı; silinmiş olabilir."),
            _ when metin.Contains("not found", StringComparison.OrdinalIgnoreCase) => new InvalidOperationException("Dosya depoda bulunamadı; silinmiş olabilir."),
            _ => new InvalidOperationException($"Dosya deposu hata verdi ({(int)cevap.StatusCode}). Biraz sonra tekrar dene."),
        };
    }
}

/// <summary>Sunucuya Supabase anahtarı girilmediyse kullanılan boş depo; ekler bölümü kapalı görünür.</summary>
public sealed class KapaliDepo : IDosyaDeposu
{
    public bool Hazir => false;
    private static InvalidOperationException Hata() => new("Dosya ekleme henüz açık değil: sunucuya Supabase anahtarı girilmedi.");
    public Task<string> YuklemeAdresiAsync(string yol, CancellationToken ct = default) => throw Hata();
    public Task<string> IndirmeAdresiAsync(string yol, CancellationToken ct = default) => throw Hata();
    public Task<long?> BoyutAsync(string yol, CancellationToken ct = default) => throw Hata();
    public Task SilAsync(IReadOnlyCollection<string> yollar, CancellationToken ct = default) => throw Hata();
}
