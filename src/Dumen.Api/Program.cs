using System.Globalization;
using System.Threading.RateLimiting;
using Dumen.Api;
using Dumen.Infrastructure;
using Dumen.Infrastructure.Dosyalar;
using Npgsql;

// Mesajlardaki sayı ve tarihler ile ad karşılaştırmaları Türkçe kurallara göre
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");

var builder = WebApplication.CreateBuilder(args);

// Barındırma hizmeti dinlenecek portu PORT değişkeniyle bildirir
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
// Dosyalar sunucudan geçmediği için istekler küçüktür
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 1024 * 1024);

// Şifre ve anahtarlar yalnızca sunucunun ortam değişkenlerinde durur: ConnectionStrings__Dumen, Supabase__Anahtar, Eposta__Anahtar
var baglanti = builder.Configuration.GetConnectionString("Dumen");
if (string.IsNullOrWhiteSpace(baglanti))
    throw new InvalidOperationException("Veritabanı bağlantı adresi yok. ConnectionStrings__Dumen ortam değişkenini ekleyin.");
var ayar = new NpgsqlConnectionStringBuilder(baglanti);
ayar.GssEncryptionMode = GssEncryptionMode.Disable; // Supabase kullanmıyor; her bağlantıda boşuna denenmesin
ayar.MaxPoolSize = Math.Min(ayar.MaxPoolSize, 10); // Supabase'in ücretsiz planında bağlantı sayısı sınırlı

builder.Services.AddDumenAltyapi(ayar.ConnectionString);
builder.Services.AddDumenDosyaDeposu(DepoAyari.Olustur(
    builder.Configuration["Supabase:Adres"], builder.Configuration["Supabase:Anahtar"], baglanti));
builder.Services.AddDumenEposta(builder.Configuration["Eposta:Anahtar"], builder.Configuration["Eposta:Gonderen"]);
builder.Services.AddSingleton<VeritabaniHazirligi>();
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
// Şifre denemelerini yavaşlatır; hesap kilidi ayrıca KimlikServisi'nde
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = (c, _) => ServisUcNoktasi.SinirDolduAsync(c.HttpContext);
    o.AddPolicy(ServisUcNoktasi.GirisSiniri, c => ServisUcNoktasi.KodIstegiMi(c)
        // Tek kişi günlük e-posta hakkını bitiremesin ve başkalarına toplu e-posta gönderemesin
        ? RateLimitPartition.GetFixedWindowLimiter("kod:" + IstemciAdresi.Bul(c), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromHours(1),
        })
        : RateLimitPartition.GetFixedWindowLimiter(
        ServisUcNoktasi.GirisMi(c) ? IstemciAdresi.Bul(c) : "",
        anahtar => new FixedWindowRateLimiterOptions
        {
            PermitLimit = anahtar.Length > 0 ? 60 : int.MaxValue,
            Window = TimeSpan.FromMinutes(1),
        }));
});

var app = builder.Build();
app.UseResponseCompression();
app.UseRateLimiter();

app.MapGet("/", () => "Dümen sunucusu çalışıyor.");
app.MapGet("/saglik", () => Results.Ok(new { durum = "calisiyor" }));
app.MapPost("/api/{servis}/{metot}", ServisUcNoktasi.CalistirAsync).RequireRateLimiting(ServisUcNoktasi.GirisSiniri);

// Tablolar açılışta güncellenir; veritabanına o an ulaşılamazsa sunucu yine açılır ve ilk istekte tekrar dener
_ = app.Services.GetRequiredService<VeritabaniHazirligi>().HazirMiAsync();

app.Run();

/// <summary>Testlerin sunucuyu başlatabilmesi için.</summary>
public partial class Program;
