using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed class ProjeServisi(IDbContextFactory<DumenDbContext> fabrika, IOturum oturum) : IProjeServisi
{
    public async Task<IReadOnlyList<ProjeOzetDto>> ListeleAsync(bool arsivDahil = false, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await Sorgular.ProjeOzeti(db.Projeler.AsNoTracking()
                .Where(p => !p.SablonMu && (arsivDahil || !p.ArsivMi))
                .OrderBy(p => p.Ad))
            .ToListAsync(ct);
    }

    public async Task<ProjeDetayDto?> GetirAsync(int id, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.Projeler.AsNoTracking().Where(p => p.Id == id)
            .Select(p => new ProjeDetayDto(p.Id, p.Kod, p.Ad, p.Aciklama, p.PortfoyId, p.SahibiId,
                p.BaslangicTarihi, p.BitisTarihi, p.Butce, p.Durum, p.Oncelik, p.Renk, p.ArsivMi))
            .SingleOrDefaultAsync(ct);
    }

    public async Task<int> KaydetAsync(ProjeKaydetDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Ad)) throw new ArgumentException("Proje adı boş olamaz.");
        if (string.IsNullOrWhiteSpace(dto.Kod)) throw new ArgumentException("Proje kodu boş olamaz.");
        if (dto.BaslangicTarihi > dto.BitisTarihi) throw new ArgumentException("Bitiş tarihi başlangıçtan önce olamaz.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        Proje proje;
        if (dto.Id == 0)
        {
            oturum.YetkiGerekli(Yetkiler.ProjeOlustur);
            proje = new Proje { SahibiId = dto.SahibiId ?? oturum.KullaniciId };
            Sorgular.VarsayilanDurumlariEkle(proje);
            if (oturum.KullaniciId is { } kid)
                proje.Uyeler.Add(new ProjeUyesi { KullaniciId = kid, ProjeRolu = ProjeRolu.Yonetici });
            db.Projeler.Add(proje);
        }
        else
        {
            oturum.YetkiGerekli(Yetkiler.ProjeAyarYonet);
            proje = await db.Projeler.SingleAsync(p => p.Id == dto.Id, ct);
            proje.SahibiId = dto.SahibiId;
        }

        proje.Kod = dto.Kod.Trim().ToUpperInvariant();
        proje.Ad = dto.Ad.Trim();
        proje.Aciklama = dto.Aciklama;
        proje.PortfoyId = dto.PortfoyId;
        proje.BaslangicTarihi = dto.BaslangicTarihi;
        proje.BitisTarihi = dto.BitisTarihi;
        proje.Butce = dto.Butce;
        proje.Durum = dto.Durum;
        proje.Oncelik = dto.Oncelik;
        proje.Renk = dto.Renk;

        await db.SaveChangesAsync(ct);
        return proje.Id;
    }

    public async Task ArsivleAsync(int id, bool arsiv, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.ProjeAyarYonet);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var proje = await db.Projeler.SingleAsync(p => p.Id == id, ct);
        proje.ArsivMi = arsiv;
        await db.SaveChangesAsync(ct);
    }
}
