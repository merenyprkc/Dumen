using System.Net.Http.Headers;
using Dumen.Application.Dto;
using Dumen.Application.Servisler;
using Microsoft.Extensions.Logging;

namespace Dumen.Istemci;

/// <summary>
/// Eklerin masaüstü tarafı: resmi burada küçültür, sunucudan izin alır ve dosyayı doğrudan depoya yükler ya da depodan
/// indirir. Dosyalar sunucudan geçmediği için ücretsiz sunucunun trafiği dolmaz.
/// </summary>
/// <param name="depo">Yalnızca depo adresleri için; sunucunun oturum anahtarını taşımaz.</param>
/// <param name="hazir">Sunucuda dosya deposu ayarlı mı?</param>
public sealed class EkServisi(IEkKayitServisi kayitlar, IResimDonusturucu resim, HttpClient depo, Func<bool> hazir, ILogger<EkServisi>? log = null) : IEkServisi
{
    public bool Hazir => hazir();

    public Task<IReadOnlyList<EkDto>> ListeleAsync(int gorevId, CancellationToken ct = default) => kayitlar.ListeleAsync(gorevId, ct);

    public Task SilAsync(int ekId, CancellationToken ct = default) => kayitlar.SilAsync(ekId, ct);

    public async Task<EkDto> YukleAsync(int gorevId, string dosyaAdi, byte[] icerik, CancellationToken ct = default)
    {
        if (DosyaTurleri.TurHatasi(dosyaAdi) is { } tur) throw new ArgumentException(tur);
        if (DosyaTurleri.Cevrilebilen.Contains(Path.GetExtension(dosyaAdi).ToLowerInvariant()) && resim.WebpYap(icerik) is { } webp)
        {
            icerik = webp;
            dosyaAdi = Path.ChangeExtension(dosyaAdi, ".webp");
        }
        if (DosyaTurleri.BoyutHatasi(icerik.Length) is { } hata) throw new ArgumentException(hata);

        var izin = await kayitlar.YuklemeIzniAsync(gorevId, dosyaAdi, icerik.Length, ct);
        using (var govde = new ByteArrayContent(icerik))
        {
            govde.Headers.ContentType = MediaTypeHeaderValue.Parse(DosyaTurleri.IcerikTuru(izin.Ad));
            using var cevap = await DepoyaGonderAsync(() => depo.PutAsync(izin.Adres, govde, ct), ct);
        }
        return await kayitlar.YuklemeyiBitirAsync(gorevId, izin.Ad, izin.Yol, ct);
    }

    public async Task<(string DosyaAdi, byte[] Icerik)> IndirAsync(int ekId, CancellationToken ct = default)
    {
        var izin = await kayitlar.IndirmeIzniAsync(ekId, ct);
        using var cevap = await DepoyaGonderAsync(() => depo.GetAsync(izin.Adres, ct), ct);
        return (izin.Ad, await cevap.Content.ReadAsByteArrayAsync(ct));
    }

    private async Task<HttpResponseMessage> DepoyaGonderAsync(Func<Task<HttpResponseMessage>> gonder, CancellationToken ct)
    {
        HttpResponseMessage cevap;
        try
        {
            cevap = await gonder();
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            log?.LogWarning(ex, "Dosya deposuna ulaşılamadı");
            throw new SunucuException("Dosya deposuna ulaşılamadı. İnternet bağlantını kontrol edip tekrar dene.");
        }
        if (cevap.IsSuccessStatusCode) return cevap;
        // Adres izin taşıdığı için günlüğe yazılmaz
        log?.LogWarning("Dosya deposu hatası {Kod}", (int)cevap.StatusCode);
        var kod = (int)cevap.StatusCode;
        cevap.Dispose();
        throw new SunucuException(kod is 400 or 404 ? "Dosya depoda bulunamadı; silinmiş olabilir." : $"Dosya deposu hata verdi ({kod}). Biraz sonra tekrar dene.");
    }
}
