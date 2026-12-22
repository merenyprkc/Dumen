using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed class GorevServisi(IDbContextFactory<DumenDbContext> fabrika, IOturum oturum) : IGorevServisi
{
    public async Task<IReadOnlyList<GorevOzetDto>> ProjeGorevleriAsync(int projeId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await Ozetle(db.Gorevler.AsNoTracking().Where(g => g.ProjeId == projeId))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<GorevOzetDto>> BanaAtananlarAsync(bool sadeceAcik = true, CancellationToken ct = default)
    {
        var id = oturum.KullaniciId;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var sorgu = db.Gorevler.AsNoTracking().Where(g => g.AtananId == id && !g.Proje.ArsivMi);
        if (sadeceAcik) sorgu = sorgu.Where(g => g.Durum == null || !g.Durum.KapanisDurumuMu);
        return await Ozetle(sorgu).ToListAsync(ct);
    }

    public async Task<GorevOzetDto?> GetirAsync(int id, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await Ozetle(db.Gorevler.AsNoTracking().Where(g => g.Id == id)).SingleOrDefaultAsync(ct);
    }

    public async Task<int> KaydetAsync(GorevKaydetDto dto, CancellationToken ct = default)
    {
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, dto.AtananId);
        if (string.IsNullOrWhiteSpace(dto.Baslik)) throw new ArgumentException("Görev başlığı boş olamaz.");
        if (dto.BaslangicTarihi > dto.BitisTarihi) throw new ArgumentException("Bitiş tarihi başlangıçtan önce olamaz.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        Gorev gorev;
        if (dto.AtananId is { } atanan) await EkipUyesiGerekliAsync(db, atanan, ct);
        if (dto.Id == 0)
        {
            if (!await db.Projeler.AnyAsync(p => p.Id == dto.ProjeId, ct)) throw new InvalidOperationException("Proje bulunamadı.");
            gorev = new Gorev { ProjeId = dto.ProjeId };
            // Durum verilmezse projenin ilk durumu (Yapılacak)
            dto.DurumId ??= await db.IsAkisiDurumlari.Where(d => d.ProjeId == dto.ProjeId)
                .OrderBy(d => d.Sira).Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);
            db.Gorevler.Add(gorev);
        }
        else
        {
            gorev = await db.Gorevler.SingleAsync(g => g.Id == dto.Id, ct);
            oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, gorev.AtananId);
        }

        // Durum ve üst görev aynı projeden olmalı
        if (dto.DurumId is { } durum && durum != gorev.DurumId && !await db.IsAkisiDurumlari.AnyAsync(d => d.Id == durum && d.ProjeId == gorev.ProjeId, ct))
            throw new ArgumentException("Durum bu projede bulunamadı.");
        if (dto.UstGorevId is { } ust && ust != gorev.UstGorevId && !await db.Gorevler.AnyAsync(g => g.Id == ust && g.ProjeId == gorev.ProjeId, ct))
            throw new ArgumentException("Üst görev bu projede bulunamadı.");

        gorev.UstGorevId = dto.UstGorevId;
        gorev.Baslik = dto.Baslik.Trim();
        gorev.Aciklama = dto.Aciklama;
        gorev.DurumId = dto.DurumId;
        gorev.Oncelik = dto.Oncelik;
        gorev.AtananId = dto.AtananId;
        gorev.BaslangicTarihi = dto.BaslangicTarihi;
        gorev.BitisTarihi = dto.BitisTarihi;
        gorev.TahminiSaat = dto.TahminiSaat;
        gorev.IlerlemeYuzde = Math.Clamp(dto.IlerlemeYuzde, 0, 100);

        await db.SaveChangesAsync(ct);
        return gorev.Id;
    }

    public async Task SilAsync(int id, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await db.Gorevler.SingleAsync(g => g.Id == id, ct);

        // Silme yetkisi olmayan yalnızca kendi oluşturduğu görevi silebilir
        if (gorev.OlusturanId != oturum.KullaniciId || !oturum.YetkisiVarMi(Yetkiler.GorevDuzenle))
            oturum.GorevYetkisiGerekli(Yetkiler.GorevSil, gorev.AtananId);

        db.Gorevler.Remove(gorev); // DenetimInterceptor yumuşak silmeye çevirir
        await db.SaveChangesAsync(ct);
    }

    private Task EkipUyesiGerekliAsync(DumenDbContext db, int kullaniciId, CancellationToken ct) =>
        Sorgular.EkipUyesiGerekliAsync(db, oturum, kullaniciId, ct);

    private static IQueryable<GorevOzetDto> Ozetle(IQueryable<Gorev> sorgu) =>
        Sorgular.GorevOzeti(sorgu.OrderBy(g => g.Sira).ThenBy(g => g.Id));
}
