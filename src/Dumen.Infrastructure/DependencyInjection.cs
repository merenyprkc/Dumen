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
    /// <summary>Veri erişimi ve iş servislerini kaydeder (iki katmanlı yapı: istemci doğrudan PostgreSQL'e, ör. Supabase'e bağlanır).</summary>
    public static IServiceCollection AddDumenAltyapi(this IServiceCollection services, string baglantiDizesi) =>
        services.AddDumenAltyapi(o => o.UseNpgsql(BaglantiGuvenligi.Uygula(baglantiDizesi), pg => pg.EnableRetryOnFailure(3)));

    /// <summary>Veritabanı sağlayıcısı dışarıdan verilir (testler ve ekran denemeleri bellek içi veritabanı kullanır).</summary>
    public static IServiceCollection AddDumenAltyapi(this IServiceCollection services, Action<DbContextOptionsBuilder> saglayici)
    {
        services.AddSingleton<MasaustuOturum>();
        services.AddSingleton<IOturum>(sp => sp.GetRequiredService<MasaustuOturum>());
        services.AddSingleton<DenetimInterceptor>();

        services.AddDbContextFactory<DumenDbContext>((sp, o) =>
        {
            saglayici(o);
            o.AddInterceptors(sp.GetRequiredService<DenetimInterceptor>());
        });

        services.AddSingleton<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();
        services.AddTransient<IVeritabaniHazirlayici, VeritabaniHazirlayici>();
        services.AddTransient<IKimlikServisi, KimlikServisi>();
        services.AddTransient<IEkipServisi, EkipServisi>();
        services.AddTransient<IProjeServisi, ProjeServisi>();
        services.AddTransient<IGorevServisi, GorevServisi>();
        services.AddTransient<IGorevDetayServisi, GorevDetayServisi>();
        services.AddTransient<IPanelServisi, PanelServisi>();
        services.AddTransient<ITakvimServisi, TakvimServisi>();
        services.AddTransient<IRaporServisi, RaporServisi>();
        services.AddTransient<IAyarServisi, AyarServisi>();
        services.AddTransient<IOrnekVeriServisi, OrnekVeriServisi>();
        return services;
    }
}
