using Dumen.Api;
using Dumen.Infrastructure.Veri;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Barındırma hizmeti dinlenecek portu PORT değişkeniyle bildirir
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Bağlantı adresi (şifreli) yalnızca sunucunun ConnectionStrings__Dumen ortam değişkeninde durur
var baglanti = builder.Configuration.GetConnectionString("Dumen");
if (!string.IsNullOrWhiteSpace(baglanti))
    builder.Services.AddSingleton(NpgsqlDataSource.Create(BaglantiGuvenligi.Uygula(baglanti)));
builder.Services.AddSingleton<BaglantiOlcumu>();

var app = builder.Build();

app.MapGet("/", () => "Dümen sunucusu çalışıyor.");
app.MapGet("/saglik", () => Results.Ok(new { durum = "calisiyor" }));
app.MapGet("/olcum", async (BaglantiOlcumu olcum, CancellationToken ct) =>
{
    var sonuc = await olcum.OlcAsync(ct);
    return Results.Json(sonuc, statusCode: sonuc.Basarili ? 200 : 503);
});

app.Run();
