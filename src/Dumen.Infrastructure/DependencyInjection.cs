using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Dosyalar;
using Dumen.Infrastructure.Epostalar;
using Dumen.Infrastructure.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Veri erişimi ve iş servislerini kaydeder (sunucuda çalışır; PostgreSQL'e, ör. Supabase'e bağlanır).</summary>
    public static IServiceCollection AddDumenAltyapi(this IServiceCollection services, string baglantiDizesi) =>
        services.AddDumenAltyapi(o => o.UseNpgsql(BaglantiGuvenligi.Uygula(baglantiDizesi), pg => pg.EnableRetryOnFailure(3)));

    /// <summary>Veritabanı sağlayıcısı dışarıdan verilir (testler ve ekran denemeleri bellek içi veritabanı kullanır).</summary>
    public static IServiceCollection AddDumenAltyapi(this IServiceCollection services, Action<DbContextOptionsBuilder> saglayici)
    {
        // Her isteğin kendi oturumu vardır; oturumu kullanan her şey isteğe özel olmalı
        services.AddScoped<MasaustuOturum>();
        services.AddScoped<IOturum>(sp => sp.GetRequiredService<MasaustuOturum>());
        services.AddScoped<DenetimInterceptor>();

        services.AddDbContextFactory<DumenDbContext>((sp, o) =>
        {
            saglayici(o);
            o.AddInterceptors(sp.GetRequiredService<DenetimInterceptor>());
        }, ServiceLifetime.Scoped);

        services.AddSingleton<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();
        services.AddTransient<IVeritabaniHazirlayici, VeritabaniHazirlayici>();
        services.AddTransient<IKimlikServisi, KimlikServisi>();
        services.AddTransient<OturumServisi>();
        services.AddTransient<IOturumServisi>(sp => sp.GetRequiredService<OturumServisi>());
        services.AddTransient<IEkipServisi, EkipServisi>();
        services.AddTransient<IProjeServisi, ProjeServisi>();
        services.AddTransient<IGorevServisi, GorevServisi>();
        services.AddTransient<IGorevDetayServisi, GorevDetayServisi>();
        services.AddTransient<IPanelServisi, PanelServisi>();
        services.AddTransient<ITakvimServisi, TakvimServisi>();
        services.AddTransient<IRaporServisi, RaporServisi>();
        services.AddTransient<IAyarServisi, AyarServisi>();
        services.AddTransient<IOrnekVeriServisi, OrnekVeriServisi>();
        services.AddTransient<IEkKayitServisi, EkKayitServisi>();
        services.TryAddSingleton<IDosyaDeposu, KapaliDepo>(); // anahtar yazılınca AddDumenDosyaDeposu ile değişir
        services.TryAddSingleton<IEpostaGonderici, KapaliEposta>(); // anahtar yazılınca AddDumenEposta ile değişir
        return services;
    }

    /// <summary>Şifre sıfırlama kodları için Brevo. Anahtar ya da gönderen adresi yoksa şifre sıfırlama kapalı kalır.</summary>
    public static IServiceCollection AddDumenEposta(this IServiceCollection services, string? anahtar, string? gonderen)
    {
        if (string.IsNullOrWhiteSpace(anahtar) || string.IsNullOrWhiteSpace(gonderen)) return services;
        services.RemoveAll<IEpostaGonderici>();
        services.AddSingleton<IEpostaGonderici>(sp => new BrevoGonderici(anahtar.Trim(), gonderen.Trim(),
            new HttpClient { Timeout = TimeSpan.FromSeconds(30) }, sp.GetService<ILogger<BrevoGonderici>>()));
        return services;
    }

    /// <summary>Ekler için Supabase Storage. Anahtar yoksa ekler bölümü kapalı kalır.</summary>
    public static IServiceCollection AddDumenDosyaDeposu(this IServiceCollection services, DepoAyari ayar)
    {
        if (ayar.Adres is null || ayar.Anahtar is null) return services;
        services.RemoveAll<IDosyaDeposu>();
        services.AddSingleton<IDosyaDeposu>(sp => new SupabaseDeposu(ayar,
            new HttpClient { Timeout = TimeSpan.FromSeconds(30) }, sp.GetService<ILogger<SupabaseDeposu>>()));
        return services;
    }
}
