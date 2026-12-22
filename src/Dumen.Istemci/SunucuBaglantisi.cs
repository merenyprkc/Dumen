using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Dumen.Application.Oturum;
using Dumen.Application.Sunucu;
using Microsoft.Extensions.Logging;

namespace Dumen.Istemci;

/// <summary>Sunucuya ulaşılamadı ya da sunucu cevap veremedi. Mesajı kullanıcıya olduğu gibi gösterilir.</summary>
public sealed class SunucuException(string mesaj) : HttpRequestException(mesaj);

/// <summary>Dümen sunucusuna giden istekler. Oturum anahtarı yalnızca bellekte tutulur, diske yazılmaz.</summary>
public sealed class SunucuBaglantisi(HttpClient http, MasaustuOturum oturum, ILogger<SunucuBaglantisi>? log = null)
{
    private const string UlasilamadiMesaji = "Sunucuya ulaşılamadı. İnternet bağlantını kontrol edip tekrar dene.";

    private string? _anahtar;

    /// <summary>Sunucu en az bir kez cevap verdi mi? Ücretsiz sunucu bir süre kullanılmayınca uyur, ilk açılış bir dakika sürebilir.</summary>
    public bool Uyanik { get; private set; }

    /// <summary>Sunucuda dosya deposu ayarlı mı? Girişte öğrenilir.</summary>
    public bool EklerHazir { get; private set; }

    /// <summary>Sunucu cevap verene kadar bekler (en çok iki dakika).</summary>
    public async Task UyandirAsync(CancellationToken ct = default)
    {
        using var sure = CancellationTokenSource.CreateLinkedTokenSource(ct);
        sure.CancelAfter(TimeSpan.FromMinutes(2));
        while (!Uyanik)
        {
            try
            {
                using var cevap = await http.GetAsync("saglik", sure.Token);
                if (cevap.IsSuccessStatusCode) { Uyanik = true; return; }
                log?.LogInformation("Sunucu henüz hazır değil: {Kod}", (int)cevap.StatusCode);
            }
            catch (HttpRequestException ex) { log?.LogInformation(ex, "Sunucuya henüz ulaşılamadı"); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new SunucuException(UlasilamadiMesaji); }

            try { await Task.Delay(TimeSpan.FromSeconds(3), sure.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new SunucuException(UlasilamadiMesaji); }
        }
    }

    public async Task<JsonElement?> CagirAsync(string servis, string metot, IReadOnlyDictionary<string, object?> argumanlar, CancellationToken ct)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, $"api/{servis}/{metot}");
        istek.Content = JsonContent.Create(argumanlar, options: Sozlesme.Json);
        if (_anahtar is not null) istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _anahtar);
        if (oturum.EkipId is { } ekipId) istek.Headers.Add(Sozlesme.EkipBasligi, ekipId.ToString(System.Globalization.CultureInfo.InvariantCulture));

        HttpStatusCode kod;
        string metin;
        try
        {
            using var cevap = await http.SendAsync(istek, ct);
            kod = cevap.StatusCode;
            metin = await cevap.Content.ReadAsStringAsync(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            log?.LogWarning(ex, "{Servis}/{Metot}: sunucuya ulaşılamadı", servis, metot);
            throw new SunucuException(UlasilamadiMesaji);
        }

        if ((int)kod is < 200 or >= 300) throw HataOlustur(kod, metin);
        Uyanik = true;
        var c = Oku<SunucuCevabi>(metin) ?? throw new SunucuException("Sunucudan beklenmeyen bir cevap geldi.");
        if (c.Anahtar is not null) _anahtar = c.Anahtar;
        if (c.Oturum is { } o)
        {
            EklerHazir = o.EklerHazir;
            oturum.Uygula(o);
        }
        return c.Sonuc;
    }

    /// <summary>Oturumu hem burada hem sunucuda kapatır. Sunucuya ulaşılamazsa anahtar bir hafta içinde kendiliğinden geçersiz olur.</summary>
    public async Task CikisYapAsync()
    {
        if (_anahtar is null) return;
        try
        {
            using var sure = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await CagirAsync("OturumServisi", "CikisYapAsync", new Dictionary<string, object?>(), sure.Token);
        }
        catch (Exception ex) { log?.LogWarning(ex, "Oturum sunucuda kapatılamadı"); }
        _anahtar = null;
        oturum.Kapat();
    }

    private Exception HataOlustur(HttpStatusCode kod, string metin)
    {
        var h = Oku<SunucuHatasi>(metin);
        log?.LogWarning("Sunucu hatası {Kod}: {Mesaj}", (int)kod, h?.Mesaj ?? "(cevap okunamadı)");
        return h?.Tur switch
        {
            HataTuru.YetkiYok => new YetkiYokException(h.YetkiKodu ?? "", h.Mesaj),
            HataTuru.Gecersiz => new ArgumentException(h.Mesaj),
            HataTuru.IslemYapilamadi => new InvalidOperationException(h.Mesaj),
            not null => new SunucuException(h.Mesaj),
            null when kod == HttpStatusCode.TooManyRequests => new SunucuException("Çok fazla deneme yapıldı. Bir dakika bekleyip tekrar dene."),
            null => new SunucuException("Sunucu şu an cevap veremiyor. Bir dakika sonra tekrar dene."),
        };
    }

    private static T? Oku<T>(string metin) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(metin, Sozlesme.Json); }
        catch (JsonException) { return null; } // ör. barındırma hizmetinin kendi hata sayfası
    }
}
