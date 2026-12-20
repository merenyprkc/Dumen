using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed class RaporServisi(IDbContextFactory<DumenDbContext> fabrika, IOturum oturum) : IRaporServisi
{
    public async Task<RaporDto> GetirAsync(CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var projeler = Sorgular.GorunurProjeler(db, oturum);
        var projeIdleri = projeler.Select(p => p.Id);

        var durumlar = await db.IsAkisiDurumlari.AsNoTracking().Where(d => projeIdleri.Contains(d.ProjeId))
            .GroupBy(d => d.Ad).Select(g => new { Ad = g.Key, Sira = g.Min(d => d.Sira) })
            .OrderBy(d => d.Sira).ThenBy(d => d.Ad).ToListAsync(ct);

        return new RaporDto(
            await Sorgular.ProjeOzeti(projeler.OrderBy(p => p.Ad)).ToListAsync(ct),
            await Sorgular.GorevOzeti(db.Gorevler.AsNoTracking().Where(g => projeIdleri.Contains(g.ProjeId))).ToListAsync(ct),
            durumlar.Select(d => d.Ad).ToList());
    }
}
