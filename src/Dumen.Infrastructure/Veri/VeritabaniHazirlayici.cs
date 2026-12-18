using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure.Veri;

public sealed class VeritabaniHazirlayici(
    IDbContextFactory<DumenDbContext> fabrika,
    ILogger<VeritabaniHazirlayici> log) : IVeritabaniHazirlayici
{
    private DumenDbContext db = null!;

    public async Task HazirlaAsync(CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        db = baglam;

        if (db.Database.IsRelational())
            await db.Database.MigrateAsync(ct);
        else
            await db.Database.EnsureCreatedAsync(ct);

        // Hazır hesap yok: veritabanı ortak olduğu için herkes kendi hesabını açar, roller ekip kurulurken oluşur
        await YetkileriEkleAsync(ct);
        await AiVarsayilanlariniEkleAsync(ct);
    }

    private async Task YetkileriEkleAsync(CancellationToken ct)
    {
        var mevcut = await db.Yetkiler.ToDictionaryAsync(y => y.Kod, ct);
        foreach (var (kod, aciklama, _) in Yetkiler.Tumu)
        {
            if (mevcut.TryGetValue(kod, out var y)) y.Aciklama = aciklama;
            else db.Yetkiler.Add(new Yetki { Kod = kod, Aciklama = aciklama });
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task AiVarsayilanlariniEkleAsync(CancellationToken ct)
    {
        if (!await db.AiSaglayicilar.AnyAsync(ct))
        {
            db.AiSaglayicilar.Add(new AiSaglayici
            {
                Ad = "Yerel Ollama",
                Tur = AiSaglayiciTuru.Ollama,
                Model = "qwen2.5-coder:7b",
                Endpoint = "http://localhost:11434",
                VarsayilanMi = true,
            });
        }

        if (!await db.AiPromptSablonlari.AnyAsync(ct))
        {
            db.AiPromptSablonlari.Add(new AiPromptSablonu
            {
                Kod = "asistan.sistem",
                SistemPromptu =
                    "Sen Dümen proje yönetim uygulamasının asistanısın. Türkçe, kısa ve net yanıt ver. " +
                    "Proje ve görev verisine yalnızca sana verilen araçlarla eriş; bilmediğin veriyi uydurma. " +
                    "Veri değiştiren her işlemi önce kullanıcıya özetle ve onay iste.",
            });
        }
        await db.SaveChangesAsync(ct);
    }
}
