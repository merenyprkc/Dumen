using Dumen.Domain;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace Dumen.AI;

public static class DependencyInjection
{
    /// <summary>
    /// IChatClient'ı kaydeder. Varsayılan sağlayıcı yerel Ollama'dır; tüm AI çağrıları bu soyutlamadan geçer.
    /// </summary>
    public static IServiceCollection AddDumenAI(this IServiceCollection services)
    {
        services.AddTransient<AsistanAraclari>();
        services.AddTransient<GunlukOzetServisi>();

        services.AddSingleton<IChatClient>(sp =>
        {
            var ayar = sp.GetRequiredService<IOptions<AiAyarlari>>().Value;
            IChatClient temel = ayar.Saglayici switch
            {
                AiSaglayiciTuru.Ollama => new OllamaApiClient(
                    new HttpClient { BaseAddress = new Uri(ayar.Endpoint), Timeout = TimeSpan.FromSeconds(ayar.ZamanAsimiSaniye) },
                    ayar.Model),
                _ => throw new NotSupportedException(
                    $"{ayar.Saglayici} sağlayıcısı henüz eklenmedi. Şimdilik Ollama kullanın."),
            };

            return new ChatClientBuilder(temel)
                .UseFunctionInvocation()
                .Build(sp);
        });

        // Asistan paneli: sistem promptu ve araçlar eklenmiş istemci
        services.AddSingleton(sp => new DumenAsistanIstemcisi(
            sp.GetRequiredService<IChatClient>(),
            sp.GetRequiredService<AsistanAraclari>(),
            VarsayilanSistemPromptu,
            sp.GetRequiredService<IOptions<AiAyarlari>>(),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<DumenAsistanIstemcisi>>()));

        return services;
    }

    // TODO: AiPromptSablonu tablosundan ("asistan.sistem") okunacak
    public const string VarsayilanSistemPromptu =
        "Sen Dümen proje yönetim uygulamasının asistanısın. Türkçe, kısa ve net yanıt ver. " +
        "Proje ve görev verisine yalnızca sana verilen araçlarla eriş; bilmediğin veriyi uydurma. " +
        "Veri değiştiren her işlemi önce kullanıcıya özetle ve onay iste.";
}
