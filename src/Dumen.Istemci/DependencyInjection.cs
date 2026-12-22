using System.Net;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dumen.Istemci;

public static class DependencyInjection
{
    /// <summary>Dümen sunucusu. Gizli değildir: şifre ve anahtarlar yalnızca sunucuda durur.</summary>
    public const string VarsayilanAdres = "https://dumen-1jkm.onrender.com";

    /// <summary>Bütün iş servislerini sunucu üzerinden çalışacak şekilde kaydeder.</summary>
    /// <param name="adres">Boşsa <see cref="VarsayilanAdres"/>. Geliştirirken yerel sunucu verilebilir.</param>
    public static IServiceCollection AddDumenIstemci(this IServiceCollection services, string? adres = null)
    {
        var kok = new Uri((string.IsNullOrWhiteSpace(adres) ? VarsayilanAdres : adres).TrimEnd('/') + "/");
        // Şifre ve oturum anahtarı internette açık gitmesin; şifresiz bağlantı yalnızca bu bilgisayardaki sunucuya
        if (kok.Scheme != Uri.UriSchemeHttps && !kok.IsLoopback)
            throw new InvalidOperationException("Sunucu adresi https ile başlamalı.");

        services.AddSingleton<MasaustuOturum>();
        services.AddSingleton<IOturum>(sp => sp.GetRequiredService<MasaustuOturum>());
        services.AddSingleton(sp => new SunucuBaglantisi(
            new HttpClient(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All, PooledConnectionLifetime = TimeSpan.FromMinutes(10) })
            {
                BaseAddress = kok,
                Timeout = TimeSpan.FromMinutes(2), // uyuyan sunucunun açılması bir dakika sürebilir
            },
            sp.GetRequiredService<MasaustuOturum>(), sp.GetService<ILogger<SunucuBaglantisi>>()));

        Vekil<IKimlikServisi>();
        Vekil<IOturumServisi>();
        Vekil<IEkipServisi>();
        Vekil<IProjeServisi>();
        Vekil<IGorevServisi>();
        Vekil<IGorevDetayServisi>();
        Vekil<IAyarServisi>();
        Vekil<IPanelServisi>();
        Vekil<ITakvimServisi>();
        Vekil<IRaporServisi>();
        Vekil<IOrnekVeriServisi>();
        Vekil<IEkKayitServisi>();

        services.AddSingleton<IResimDonusturucu, ResimDonusturucu>();
        services.AddSingleton<IEkServisi>(sp => new EkServisi(
            sp.GetRequiredService<IEkKayitServisi>(), sp.GetRequiredService<IResimDonusturucu>(),
            new HttpClient { Timeout = TimeSpan.FromMinutes(5) },
            () => sp.GetRequiredService<SunucuBaglantisi>().EklerHazir, sp.GetService<ILogger<EkServisi>>()));
        return services;

        void Vekil<T>() where T : class =>
            services.AddSingleton(sp => SunucuVekili.Olustur<T>(sp.GetRequiredService<SunucuBaglantisi>(), sp.GetRequiredService<MasaustuOturum>()));
    }
}
