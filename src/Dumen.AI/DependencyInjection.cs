using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dumen.AI;

public static class DependencyInjection
{
    /// <summary>
    /// Asistanı kaydeder. Bütün yapay zeka çağrıları IChatClient'tan geçer; sağlayıcıyı <see cref="YonlendirenIstemci"/> seçer.
    /// IAsistanAyarDeposu ve IAsistanOnayi'yi uygulama (arayüz) katmanı sağlar.
    /// </summary>
    public static IServiceCollection AddDumenAI(this IServiceCollection services)
    {
        services.AddTransient<AsistanAraclari>();
        services.AddTransient<AsistanBaglami>();
        services.AddTransient(sp => new GunlukOzetServisi(sp.GetRequiredService<IChatClient>(),
            sp.GetRequiredService<IOptions<AiAyarlari>>(), sp.GetService<ILogger<GunlukOzetServisi>>(), sp.GetRequiredService<AsistanDurumu>()));
        services.AddSingleton<AsistanBaglantisi>();
        services.AddSingleton<AsistanDurumu>();
        services.AddSingleton<YonlendirenIstemci>();

        services.AddSingleton<IChatClient>(sp =>
            new ChatClientBuilder(sp.GetRequiredService<YonlendirenIstemci>())
                .UseFunctionInvocation(configure: f =>
                {
                    f.MaximumIterationsPerRequest = 8;
                    f.IncludeDetailedErrors = true; // model eksik bilgiyi görüp çağrıyı düzeltebilsin
                })
                .Build(sp));

        // Asistan paneli: talimat, güncel bilgiler ve araçlar eklenmiş istemci
        services.AddSingleton(sp => new DumenAsistanIstemcisi(
            sp.GetRequiredService<IChatClient>(),
            sp.GetRequiredService<AsistanAraclari>(),
            sp.GetRequiredService<AsistanBaglami>(),
            sp.GetRequiredService<IAsistanAyarDeposu>(),
            sp.GetRequiredService<IOptions<AiAyarlari>>(),
            sp.GetService<ILogger<DumenAsistanIstemcisi>>(),
            sp.GetRequiredService<AsistanDurumu>()));

        return services;
    }
}
