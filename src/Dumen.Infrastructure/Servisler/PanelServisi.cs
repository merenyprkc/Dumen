using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed class PanelServisi(IDbContextFactory<DumenDbContext> fabrika, IOturum oturum) : IPanelServisi
{
    public async Task<PanelDto> GetirAsync(CancellationToken ct = default)
    {
        var id = oturum.KullaniciId ?? throw new InvalidOperationException("Oturum açık değil.");
        // Yönetici ve Ekip Lideri ekibin bütün projelerini görür; Üye yalnızca içinde yer aldığı projeleri
        var tumu = oturum.Kapsam != RolKapsami.Kendisi;
        var ekipId = oturum.EkipId ?? -1;

        var bugun = DateTime.Today;
        var haftaBasi = bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7)); // pazartesi

        await using var db = await fabrika.CreateDbContextAsync(ct);

        var gorunurProjeler = db.Projeler.AsNoTracking()
            .Where(p => !p.SablonMu && !p.ArsivMi &&
                        (tumu || p.SahibiId == id || p.Uyeler.Any(u => u.KullaniciId == id) || p.Gorevler.Any(g => g.AtananId == id)));
        var gorunurIdler = gorunurProjeler.Select(p => p.Id);

        var benimGorevlerim = db.Gorevler.AsNoTracking()
            .Where(g => g.AtananId == id && gorunurIdler.Contains(g.ProjeId));
        var acikGorevlerim = benimGorevlerim.Where(g => g.Durum == null || !g.Durum.KapanisDurumuMu);

        var kartlar = new PanelOzetKartlari(
            AcikGorev: await acikGorevlerim.CountAsync(ct),
            GecikenGorev: await acikGorevlerim.CountAsync(g => g.BitisTarihi != null && g.BitisTarihi < bugun, ct),
            BuHaftaBiten: await benimGorevlerim.CountAsync(
                g => g.Durum != null && g.Durum.KapanisDurumuMu && g.GuncellemeTarihi >= haftaBasi, ct),
            AktifProje: await gorunurProjeler.CountAsync(
                p => p.Durum == ProjeDurumu.Devam || p.Durum == ProjeDurumu.Planlaniyor, ct));

        var projeler = await Sorgular.ProjeOzeti(gorunurProjeler.OrderBy(p => p.Ad)).ToListAsync(ct);

        // Ekibin alt ekipleri; Üye yalnızca kendi alt ekibini görür
        var altEkipId = oturum.AltEkipId;
        var ekipler = await db.AltEkipler.AsNoTracking()
            .Where(a => a.EkipId == ekipId && (tumu || a.Id == altEkipId))
            .OrderBy(a => a.Ad)
            .Select(a => new EkipOzetDto(a.Id, a.Ad,
                a.Uyeler.Where(u => u.Durum == UyelikDurumu.Aktif && u.Rol != null && u.Rol.Kapsam == RolKapsami.AltEkip)
                    .Select(u => u.Kullanici.AdSoyad).FirstOrDefault(),
                a.Uyeler.Count(u => u.Durum == UyelikDurumu.Aktif)))
            .ToListAsync(ct);

        // Gecikenler en üstte, sonra bitiş tarihi yakın olanlar; tarihsizler en sonda
        var gorevler = await Sorgular.GorevOzeti(acikGorevlerim
                .OrderBy(g => g.BitisTarihi == null).ThenBy(g => g.BitisTarihi).ThenBy(g => g.Id))
            .Take(50).ToListAsync(ct);

        return new PanelDto(
            await AdSoyad(db, id, ct), tumu, kartlar, projeler, ekipler, gorevler,
            await YaklasanTarihler(db, gorunurIdler, acikGorevlerim, bugun, ct),
            await SonEtkinlikler(db, gorunurIdler, ct));
    }

    private static async Task<string> AdSoyad(DumenDbContext db, int id, CancellationToken ct) =>
        await db.Kullanicilar.AsNoTracking().Where(k => k.Id == id).Select(k => k.AdSoyad).SingleAsync(ct);

    private static async Task<IReadOnlyList<YaklasanTarihDto>> YaklasanTarihler(
        DumenDbContext db, IQueryable<int> projeIdleri, IQueryable<Domain.Varliklar.Gorev> acikGorevlerim,
        DateTime bugun, CancellationToken ct)
    {
        var kilometretaslari = await db.Kilometretaslari.AsNoTracking()
            .Where(k => !k.TamamlandiMi && k.Tarih >= bugun && k.Tarih <= bugun.AddDays(30) && projeIdleri.Contains(k.ProjeId))
            .Select(k => new YaklasanTarihDto(YaklasanTarihTuru.Kilometretasi, k.Ad, k.Proje.Ad, k.Tarih))
            .ToListAsync(ct);

        var gorevler = await acikGorevlerim
            .Where(g => g.BitisTarihi >= bugun && g.BitisTarihi <= bugun.AddDays(14))
            .Select(g => new YaklasanTarihDto(YaklasanTarihTuru.Gorev, g.Baslik, g.Proje.Ad, g.BitisTarihi!.Value))
            .ToListAsync(ct);

        return kilometretaslari.Concat(gorevler).OrderBy(t => t.Tarih).Take(8).ToList();
    }

    private static async Task<IReadOnlyList<SonEtkinlikDto>> SonEtkinlikler(
        DumenDbContext db, IQueryable<int> projeIdleri, CancellationToken ct)
    {
        var son = await db.Gorevler.AsNoTracking()
            .Where(g => projeIdleri.Contains(g.ProjeId) && g.GuncellemeTarihi != null)
            .OrderByDescending(g => g.GuncellemeTarihi)
            .Select(g => new
            {
                g.Baslik,
                Tarih = g.GuncellemeTarihi!.Value,
                g.GuncelleyenId,
                Kapali = g.Durum != null && g.Durum.KapanisDurumuMu,
            })
            .Take(6).ToListAsync(ct);

        var kisiIdleri = son.Select(s => s.GuncelleyenId).Where(x => x != null).Select(x => x!.Value).Distinct().ToList();
        var isimler = await db.Kullanicilar.AsNoTracking()
            .Where(k => kisiIdleri.Contains(k.Id)).ToDictionaryAsync(k => k.Id, k => k.AdSoyad, ct);

        return son.Select(s => new SonEtkinlikDto(
            s.GuncelleyenId is { } k && isimler.TryGetValue(k, out var ad) ? ad : "Biri",
            $"\"{s.Baslik}\" görevini {(s.Kapali ? "tamamladı" : "güncelledi")}",
            s.Tarih)).ToList();
    }
}
