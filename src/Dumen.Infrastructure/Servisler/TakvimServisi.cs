using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed class TakvimServisi(IDbContextFactory<DumenDbContext> fabrika, IOturum oturum) : ITakvimServisi
{
    public async Task<TakvimDto> GetirAsync(DateTime ilkGun, DateTime sonGun, CancellationToken ct = default)
    {
        var bas = ilkGun.Date;
        var son = sonGun.Date.AddDays(1); // son gün dahil
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var projeler = Sorgular.GorunurProjeler(db, oturum);
        var projeIdleri = projeler.Select(p => p.Id);
        var gorevler = db.Gorevler.AsNoTracking().Where(g => projeIdleri.Contains(g.ProjeId));

        var ogeler = await gorevler.Where(g => g.BitisTarihi >= bas && g.BitisTarihi < son)
            .Select(g => new TakvimOgesi(TakvimOgeTuru.Gorev, g.Id, g.ProjeId, g.Baslik, g.Proje.Ad, g.BitisTarihi!.Value,
                g.Durum != null && g.Durum.KapanisDurumuMu, g.BaslangicTarihi, g.AtananId,
                g.Atanan != null ? g.Atanan.AdSoyad : null, g.Oncelik))
            .ToListAsync(ct);
        var taslar = await db.Kilometretaslari.AsNoTracking()
            .Where(k => k.Tarih >= bas && k.Tarih < son && projeIdleri.Contains(k.ProjeId))
            .Select(k => new TakvimOgesi(TakvimOgeTuru.Kilometretasi, k.Id, k.ProjeId, k.Ad, k.Proje.Ad, k.Tarih,
                k.TamamlandiMi, null, null, null, Oncelik.Normal))
            .ToListAsync(ct);
        var bitisler = await projeler.Where(p => p.BitisTarihi >= bas && p.BitisTarihi < son && p.Durum != ProjeDurumu.IptalEdildi)
            .Select(p => new TakvimOgesi(TakvimOgeTuru.ProjeBitisi, p.Id, p.Id, p.Ad, p.Ad, p.BitisTarihi!.Value,
                p.Durum == ProjeDurumu.Tamamlandi, null, null, null, Oncelik.Normal))
            .ToListAsync(ct);

        var tarihsiz = await gorevler.Where(g => g.BitisTarihi == null && (g.Durum == null || !g.Durum.KapanisDurumuMu))
            .Select(g => new TarihsizGorevDto(g.ProjeId, g.AtananId)).ToListAsync(ct);
        var secenekler = await projeler.OrderBy(p => p.Ad).Select(p => new SecenekDto(p.Id, p.Ad)).ToListAsync(ct);

        // Gün içinde: proje bitişi ve kilometre taşı üstte, sonra açık görevler (acil olan önce), bitenler en altta
        return new TakvimDto(
            ogeler.Concat(taslar).Concat(bitisler)
                .OrderBy(o => o.Tarih.Date).ThenByDescending(o => o.Tur).ThenBy(o => o.BittiMi)
                .ThenByDescending(o => o.Oncelik).ThenBy(o => o.Id).ToList(),
            secenekler, tarihsiz);
    }
}
