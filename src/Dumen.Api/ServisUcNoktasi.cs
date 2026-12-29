using System.Reflection;
using System.Text.Json;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Application.Sunucu;
using Dumen.Infrastructure.Servisler;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Api;

/// <summary>
/// POST /api/{servis}/{metot}: <see cref="Sozlesme.Servisler"/> listesindeki servisleri çağırır. Oturum her istekte
/// anahtardan yeniden kurulur ve yetkiler veritabanından okunur; masaüstünün gönderdiği hiçbir yetki bilgisine güvenilmez.
/// </summary>
public static class ServisUcNoktasi
{
    public const string GirisSiniri = "giris";

    private sealed record Metot(Type Servis, MethodInfo Bilgi, ParameterInfo[] Parametreler, bool[] BosOlabilir, bool GirisGerekmez, bool EkipGerekmez);

    private static readonly Dictionary<string, Metot> Metotlar = MetotlariBul();

    private static Dictionary<string, Metot> MetotlariBul()
    {
        var bosluk = new NullabilityInfoContext();
        return Sozlesme.Servisler
            .SelectMany(s => s.GetMethods(), (s, m) => (Servis: s, Metot: m))
            .ToDictionary(x => $"{Sozlesme.ServisAdi(x.Servis)}/{x.Metot.Name}", x =>
            {
                var p = x.Metot.GetParameters();
                return new Metot(x.Servis, x.Metot, p,
                    p.Select(q => bosluk.Create(q).WriteState == NullabilityState.Nullable).ToArray(),
                    x.Metot.IsDefined(typeof(GirisGerekmezAttribute)), x.Metot.IsDefined(typeof(EkipGerekmezAttribute)));
            });
    }

    /// <summary>İstek giriş ya da kayıt için mi? (deneme sınırı yalnızca bunlara uygulanır)</summary>
    public static bool GirisMi(HttpContext c) =>
        Metotlar.TryGetValue($"{c.GetRouteValue("servis")}/{c.GetRouteValue("metot")}", out var m) && m.GirisGerekmez;

    /// <summary>İstek, e-posta gönderten şifre kodu isteği mi? (daha sıkı sınırlanır)</summary>
    public static bool KodIstegiMi(HttpContext c) =>
        GirisMi(c) && c.GetRouteValue("metot") is nameof(IKimlikServisi.SifreKoduGonderAsync);

    /// <summary>Sınır dolunca: kod isteklerinde ne kadar bekleneceği ayrıca söylenir.</summary>
    public static async ValueTask SinirDolduAsync(HttpContext c)
    {
        if (KodIstegiMi(c))
            await Hata(429, HataTuru.IslemYapilamadi, "Çok fazla kod istendi. Bir saat sonra tekrar dene.").ExecuteAsync(c);
    }

    public static async Task<IResult> CalistirAsync(
        string servis, string metot, HttpContext http, VeritabaniHazirligi hazirlik, ILoggerFactory gunluk)
    {
        if (!Metotlar.TryGetValue($"{servis}/{metot}", out var m))
            return Hata(404, HataTuru.IslemYapilamadi, "Sunucu bu işlemi tanımıyor. Dümen'in yeni sürümünü kurman gerekebilir.");
        if (!await hazirlik.HazirMiAsync())
            return Hata(503, HataTuru.HazirDegil, "Sunucu şu an veritabanına ulaşamıyor. Birkaç dakika sonra tekrar dene.");

        var ct = http.RequestAborted;
        try
        {
            var oturum = http.RequestServices.GetRequiredService<MasaustuOturum>();
            if (!m.GirisGerekmez && await OturumuKurAsync(http, m, ct) is { } red) return red;

            var argumanlar = await ArgumanlariOkuAsync(http, m, ct);
            var ilkSurum = oturum.Surum;
            var hedef = http.RequestServices.GetRequiredService(m.Servis);
            var gorev = (Task)m.Bilgi.Invoke(hedef, BindingFlags.DoNotWrapExceptions, null, argumanlar, null)!;
            await gorev;
            var sonuc = m.Bilgi.ReturnType.IsGenericType ? gorev.GetType().GetProperty("Result")!.GetValue(gorev) : null;

            string? anahtar = null;
            if (sonuc is GirisSonucu { Basarili: true })
                anahtar = await http.RequestServices.GetRequiredService<OturumServisi>().AcAsync(ct);
            var yeniOturum = oturum.Surum != ilkSurum && oturum.GirisYapildiMi
                ? oturum.Bilgi(http.RequestServices.GetRequiredService<IDosyaDeposu>().Hazir) : null;
            return Results.Json(new SunucuCevabi(
                sonuc is null ? null : JsonSerializer.SerializeToElement(sonuc, m.Bilgi.ReturnType.GetGenericArguments()[0], Sozlesme.Json),
                yeniOturum, anahtar), Sozlesme.Json);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return Results.StatusCode(499);
        }
        catch (Exception ex)
        {
            return HatayaCevir(ex, $"{servis}/{metot}", gunluk.CreateLogger("Dumen.Api"));
        }
    }

    private static async Task<IResult?> OturumuKurAsync(HttpContext http, Metot m, CancellationToken ct)
    {
        const string on = "Bearer ";
        var baslik = http.Request.Headers.Authorization.ToString();
        int? ekipId = int.TryParse(http.Request.Headers[Sozlesme.EkipBasligi], out var e) ? e : null;
        if (!baslik.StartsWith(on, StringComparison.Ordinal)
            || !await http.RequestServices.GetRequiredService<OturumServisi>().DogrulaAsync(baslik[on.Length..], ekipId, ct))
            return Hata(401, HataTuru.OturumYok, "Oturumun süresi doldu. Dümen'i kapatıp yeniden giriş yap.");

        if (ekipId is not null && !m.EkipGerekmez && http.RequestServices.GetRequiredService<IOturum>().EkipId is null)
            throw new YetkiYokException("", EkipOturumu.DegistiMesaji);
        return null;
    }

    private static async Task<object?[]> ArgumanlariOkuAsync(HttpContext http, Metot m, CancellationToken ct)
    {
        using var json = await JsonDocument.ParseAsync(http.Request.Body, cancellationToken: ct);
        if (json.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("Nesne bekleniyordu.");
        return m.Parametreler.Select((p, i) =>
        {
            if (p.ParameterType == typeof(CancellationToken)) return ct;
            var deger = json.RootElement.TryGetProperty(p.Name!, out var alan) ? alan.Deserialize(p.ParameterType, Sozlesme.Json)
                : p.HasDefaultValue ? p.DefaultValue : null;
            if (deger is null && !m.BosOlabilir[i]) throw new JsonException($"{p.Name} eksik.");
            return deger;
        }).ToArray();
    }

    /// <summary>
    /// Servislerin kullanıcıya yazdığı mesajlar aynen gönderilir. Kütüphanelerden gelen hatalar sunucunun iç bilgisini
    /// taşıyabileceği için yalnızca günlüğe yazılır.
    /// </summary>
    private static IResult HatayaCevir(Exception ex, string islem, ILogger log)
    {
        var bizden = ex.Source?.StartsWith("Dumen.", StringComparison.Ordinal) == true;
        switch (ex)
        {
            case YetkiYokException y:
                return Results.Json(new SunucuHatasi(HataTuru.YetkiYok, y.Message, y.YetkiKodu), Sozlesme.Json, statusCode: 403);
            case ArgumentException when bizden:
                return Hata(400, HataTuru.Gecersiz, ex.Message);
            case InvalidOperationException when bizden:
                return Hata(409, HataTuru.IslemYapilamadi, ex.Message);
            case JsonException or BadHttpRequestException:
                log.LogWarning(ex, "{Islem}: istek okunamadı", islem);
                return Hata(400, HataTuru.Beklenmeyen, "Sunucu isteği anlayamadı. Dümen'in yeni sürümünü kurman gerekebilir.");
            case DbUpdateConcurrencyException:
                return Hata(409, HataTuru.IslemYapilamadi, "Bu kaydı aynı anda başka biri değiştirdi. Ekranı yenileyip tekrar dene.");
            case InvalidOperationException when ex.Message.StartsWith("Sequence contains no", StringComparison.Ordinal):
                return Hata(409, HataTuru.IslemYapilamadi, "Kayıt bulunamadı; silinmiş olabilir.");
            default:
                log.LogError(ex, "{Islem}: beklenmeyen hata", islem);
                return Hata(500, HataTuru.Beklenmeyen, "Sunucuda beklenmeyen bir hata oluştu. Biraz sonra tekrar dene.");
        }
    }

    private static IResult Hata(int kod, HataTuru tur, string mesaj) =>
        Results.Json(new SunucuHatasi(tur, mesaj), Sozlesme.Json, statusCode: kod);
}
