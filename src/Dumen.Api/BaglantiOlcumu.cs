using System.Diagnostics;
using Npgsql;

namespace Dumen.Api;

public sealed record OlcumSonucu(
    bool Basarili, double? IlkBaglantiMs, double? OrtancaSorguMs, double? EnYavasSorguMs, string? Hata, DateTime OlcumZamani);

/// <summary>
/// Sunucu ile veritabanı arasındaki süreyi ölçer. Adres herkese açık olduğu için sonuç kısa süre saklanır
/// (üst üste istek veritabanını yormaz) ve hata ayrıntısı yanıta değil günlüğe yazılır.
/// </summary>
public sealed class BaglantiOlcumu(IServiceProvider servisler, ILogger<BaglantiOlcumu> log)
{
    private const int SorguSayisi = 10;
    private static readonly TimeSpan SaklamaSuresi = TimeSpan.FromSeconds(15);

    private readonly SemaphoreSlim kilit = new(1, 1);
    private OlcumSonucu? son;

    public async Task<OlcumSonucu> OlcAsync(CancellationToken ct)
    {
        await kilit.WaitAsync(ct);
        try
        {
            if (son is not null && DateTime.UtcNow - son.OlcumZamani < SaklamaSuresi) return son;
            return son = await YeniOlcumAsync(ct);
        }
        finally
        {
            kilit.Release();
        }
    }

    private async Task<OlcumSonucu> YeniOlcumAsync(CancellationToken ct)
    {
        if (servisler.GetService<NpgsqlDataSource>() is not { } kaynak)
            return Hatali("Bağlantı adresi ayarlanmamış (ConnectionStrings__Dumen).");
        try
        {
            var sayac = Stopwatch.StartNew();
            await using var baglanti = await kaynak.OpenConnectionAsync(ct);
            var ilkBaglanti = sayac.Elapsed.TotalMilliseconds;

            var sureler = new List<double>(SorguSayisi);
            for (var i = 0; i < SorguSayisi; i++)
            {
                sayac.Restart();
                await using var komut = new NpgsqlCommand("SELECT 1", baglanti);
                await komut.ExecuteScalarAsync(ct);
                sureler.Add(sayac.Elapsed.TotalMilliseconds);
            }
            sureler.Sort();
            return new(true, Math.Round(ilkBaglanti, 1), Math.Round(sureler[SorguSayisi / 2], 1),
                Math.Round(sureler[^1], 1), null, DateTime.UtcNow);
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or System.Net.Sockets.SocketException)
        {
            log.LogError(ex, "Veritabanına bağlanılamadı");
            return Hatali("Veritabanına bağlanılamadı. Ayrıntı sunucu günlüğünde.");
        }
    }

    private static OlcumSonucu Hatali(string mesaj) => new(false, null, null, null, mesaj, DateTime.UtcNow);
}
