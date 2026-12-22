using Dumen.Application.Servisler;

namespace Dumen.Api;

/// <summary>Migration'ları ve ilk verileri bir kez uygular. Başarısız olursa sonraki istek yeniden dener.</summary>
public sealed class VeritabaniHazirligi(IServiceScopeFactory kapsamlar, ILogger<VeritabaniHazirligi> log)
{
    private readonly SemaphoreSlim kilit = new(1, 1);
    private volatile bool hazir;

    public async Task<bool> HazirMiAsync()
    {
        if (hazir) return true;
        await kilit.WaitAsync();
        try
        {
            if (hazir) return true;
            await using var kapsam = kapsamlar.CreateAsyncScope();
            await kapsam.ServiceProvider.GetRequiredService<IVeritabaniHazirlayici>().HazirlaAsync();
            return hazir = true;
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Veritabanı hazırlanamadı");
            return false;
        }
        finally
        {
            kilit.Release();
        }
    }
}
