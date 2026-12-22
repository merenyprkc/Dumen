using System.Reflection;
using System.Text.Json;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Application.Sunucu;

namespace Dumen.Istemci;

/// <summary>
/// Servis arayüzünü sunucu çağrısına çevirir: arayüze eklenen her metot, burada ek kod yazmadan sunucudan çalışır.
/// Bütün metotlar Task ya da Task&lt;T&gt; döndürmelidir.
/// </summary>
public class SunucuVekili : DispatchProxy
{
    private static readonly MethodInfo GenelCagri = typeof(SunucuVekili).GetMethod(nameof(CagirAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private SunucuBaglantisi _sunucu = null!;
    private IOturum _oturum = null!;
    private string _servis = "";

    public static T Olustur<T>(SunucuBaglantisi sunucu, IOturum oturum) where T : class
    {
        var arayuz = Create<T, SunucuVekili>();
        var v = (SunucuVekili)(object)arayuz;
        v._sunucu = sunucu;
        v._oturum = oturum;
        v._servis = Sozlesme.ServisAdi(typeof(T));
        return arayuz;
    }

    protected override object? Invoke(MethodInfo? metot, object?[]? args)
    {
        // Sunucudaki yetkiler hep günceldir; eskiyebilecek olan buradaki kopyadır
        if (metot!.Name == nameof(IEkipServisi.OturumGuncelMiAsync)) return OturumGuncelMiAsync((CancellationToken)args![0]!);

        var ct = CancellationToken.None;
        var argumanlar = new Dictionary<string, object?>();
        foreach (var (p, deger) in metot.GetParameters().Zip(args ?? []))
        {
            if (deger is CancellationToken c) ct = c;
            else argumanlar[p.Name!] = deger;
        }
        return metot.ReturnType == typeof(Task)
            ? _sunucu.CagirAsync(_servis, metot.Name, argumanlar, ct)
            : GenelCagri.MakeGenericMethod(metot.ReturnType.GetGenericArguments()[0]).Invoke(this, [metot.Name, argumanlar, ct]);
    }

    private async Task<T?> CagirAsync<T>(string metot, IReadOnlyDictionary<string, object?> argumanlar, CancellationToken ct)
    {
        var sonuc = await _sunucu.CagirAsync(_servis, metot, argumanlar, ct);
        return sonuc is { } s ? s.Deserialize<T>(Sozlesme.Json) : default;
    }

    private async Task<bool> OturumGuncelMiAsync(CancellationToken ct)
    {
        if (_oturum.EkipId is null) return true;
        var guncel = await _sunucu.CagirAsync("OturumServisi", nameof(IOturumServisi.GetirAsync), new Dictionary<string, object?>(), ct);
        return guncel?.Deserialize<OturumBilgisi>(Sozlesme.Json)?.YetkilerAyniMi(_oturum) == true;
    }
}
