using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure.Veri;

public sealed class VeritabaniHazirlayici(
    IDbContextFactory<DumenDbContext> fabrika,
    IPasswordHasher<Kullanici> hasher,
    ILogger<VeritabaniHazirlayici> log) : IVeritabaniHazirlayici
{
    public const string IlkYoneticiKullaniciAdi = "admin";
    /// <summary>İlk girişte değiştirilmesi beklenen başlangıç şifresi.</summary>
    public const string IlkYoneticiSifresi = "Dumen123!";

    private DumenDbContext db = null!;

    public async Task HazirlaAsync(CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        db = baglam;

        if (db.Database.IsRelational())
            await db.Database.MigrateAsync(ct);
        else
            await db.Database.EnsureCreatedAsync(ct);

        await YetkileriEkleAsync(ct);
        await RolleriEkleAsync(ct);
        await YoneticiyiEkleAsync(ct);
        await AiVarsayilanlariniEkleAsync(ct);
    }

    private async Task YetkileriEkleAsync(CancellationToken ct)
    {
        var mevcut = await db.Yetkiler.Select(y => y.Kod).ToListAsync(ct);
        foreach (var (kod, aciklama) in Yetkiler.Tumu.Where(y => !mevcut.Contains(y.Kod)))
            db.Yetkiler.Add(new Yetki { Kod = kod, Aciklama = aciklama });
        await db.SaveChangesAsync(ct);
    }

    private async Task RolleriEkleAsync(CancellationToken ct)
    {
        // Dokümandaki yetki matrisinin kod karşılığı
        var matris = new Dictionary<string, string[]>
        {
            [SistemRolleri.SistemYoneticisi] = Yetkiler.Tumu.Select(y => y.Kod).ToArray(),
            [SistemRolleri.PortfoyYoneticisi] =
            [
                Yetkiler.PortfoyYonet, Yetkiler.ProjeOlustur, Yetkiler.ProjeAyarYonet, Yetkiler.GorevDuzenle,
                Yetkiler.GorevSil, Yetkiler.YorumEkle, Yetkiler.ZamanKaydiGir, Yetkiler.ButceGor,
                Yetkiler.AiKullan, Yetkiler.AiTopluDegisiklik
            ],
            [SistemRolleri.ProjeYoneticisi] =
            [
                Yetkiler.ProjeOlustur, Yetkiler.ProjeAyarYonet, Yetkiler.GorevDuzenle, Yetkiler.GorevSil,
                Yetkiler.YorumEkle, Yetkiler.ZamanKaydiGir, Yetkiler.ButceGor, Yetkiler.AiKullan,
                Yetkiler.AiTopluDegisiklik
            ],
            [SistemRolleri.EkipUyesi] =
            [
                Yetkiler.GorevDuzenle, Yetkiler.YorumEkle, Yetkiler.ZamanKaydiGir, Yetkiler.AiKullan
            ],
            [SistemRolleri.Izleyici] = [Yetkiler.AiKullan],
        };

        var yetkiler = await db.Yetkiler.ToDictionaryAsync(y => y.Kod, ct);
        var roller = await db.Roller.Include(r => r.Yetkiler).ToListAsync(ct);

        foreach (var (ad, kodlar) in matris)
        {
            if (roller.Any(r => r.Ad == ad)) continue;
            var rol = new Rol { Ad = ad, SistemRoluMu = true };
            foreach (var kod in kodlar) rol.Yetkiler.Add(yetkiler[kod]);
            db.Roller.Add(rol);
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task YoneticiyiEkleAsync(CancellationToken ct)
    {
        if (await db.Kullanicilar.IgnoreQueryFilters().AnyAsync(ct)) return;

        var yonetici = new Kullanici
        {
            AdSoyad = "Sistem Yöneticisi",
            KullaniciAdi = IlkYoneticiKullaniciAdi,
            Eposta = "admin@dumen.local",
            Unvan = "Yönetici",
        };
        yonetici.SifreHash = hasher.HashPassword(yonetici, IlkYoneticiSifresi);
        yonetici.Roller.Add(await db.Roller.SingleAsync(r => r.Ad == SistemRolleri.SistemYoneticisi, ct));
        db.Kullanicilar.Add(yonetici);
        await db.SaveChangesAsync(ct);
        log.LogInformation("İlk yönetici hesabı oluşturuldu: {KullaniciAdi}", IlkYoneticiKullaniciAdi);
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
