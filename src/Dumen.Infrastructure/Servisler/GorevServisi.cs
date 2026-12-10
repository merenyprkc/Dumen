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
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        if (string.IsNullOrWhiteSpace(dto.Baslik)) throw new ArgumentException("Görev başlığı boş olamaz.");
        if (dto.BaslangicTarihi > dto.BitisTarihi) throw new ArgumentException("Bitiş tarihi başlangıçtan önce olamaz.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        Gorev gorev;
        if (dto.Id == 0)
        {
            gorev = new Gorev { ProjeId = dto.ProjeId };
            // Durum verilmezse projenin ilk durumu (Yapılacak)
            dto.DurumId ??= await db.IsAkisiDurumlari.Where(d => d.ProjeId == dto.ProjeId)
                .OrderBy(d => d.Sira).Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);
            db.Gorevler.Add(gorev);
        }
        else
        {
            gorev = await db.Gorevler.SingleAsync(g => g.Id == dto.Id, ct);
        }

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

        // Ekip üyesi yalnızca kendi oluşturduğu görevi silebilir
        if (!oturum.YetkisiVarMi(Yetkiler.GorevSil) && gorev.OlusturanId != oturum.KullaniciId)
            throw new YetkiYokException(Yetkiler.GorevSil);

        db.Gorevler.Remove(gorev); // DenetimInterceptor yumuşak silmeye çevirir
        await db.SaveChangesAsync(ct);
    }

    private static IQueryable<GorevOzetDto> Ozetle(IQueryable<Gorev> sorgu) =>
        sorgu.OrderBy(g => g.Sira).ThenBy(g => g.Id)
            .Select(g => new GorevOzetDto(
                g.Id, g.ProjeId, g.Proje.Ad, g.UstGorevId, g.Baslik,
                g.DurumId, g.Durum != null ? g.Durum.Ad : null, g.Durum != null && g.Durum.KapanisDurumuMu,
                g.Oncelik, g.AtananId, g.Atanan != null ? g.Atanan.AdSoyad : null,
                g.BaslangicTarihi, g.BitisTarihi, g.TahminiSaat, g.IlerlemeYuzde));
}
