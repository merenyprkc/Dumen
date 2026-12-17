using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dumen.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Veri erişimi ve iş servislerini kaydeder (iki katmanlı yapı: istemci doğrudan SQL Server'a bağlanır).</summary>
    public static IServiceCollection AddDumenAltyapi(this IServiceCollection services, string baglantiDizesi)
    {
        services.AddSingleton<MasaustuOturum>();
        services.AddSingleton<IOturum>(sp => sp.GetRequiredService<MasaustuOturum>());
        services.AddSingleton<DenetimInterceptor>();

        services.AddDbContextFactory<DumenDbContext>((sp, o) => o
            .UseSqlServer(baglantiDizesi, sql => sql.EnableRetryOnFailure(3))
            .AddInterceptors(sp.GetRequiredService<DenetimInterceptor>()));

        services.AddSingleton<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();
        services.AddTransient<IVeritabaniHazirlayici, VeritabaniHazirlayici>();
        services.AddTransient<IKimlikServisi, KimlikServisi>();
        services.AddTransient<IProjeServisi, ProjeServisi>();
        services.AddTransient<IGorevServisi, GorevServisi>();
        services.AddTransient<IGorevDetayServisi, GorevDetayServisi>();
        services.AddTransient<IPanelServisi, PanelServisi>();
        services.AddTransient<IAyarServisi, AyarServisi>();
        services.AddTransient<IOrnekVeriServisi, OrnekVeriServisi>();
        return services;
    }
}
