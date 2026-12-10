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
    /// <summary>Yeni projede varsayılan iş akışı durumları.</summary>
    private static readonly (string Ad, string Renk, bool Kapanis)[] VarsayilanDurumlar =
    [
        ("Yapılacak", "#9E9E9E", false),
        ("Devam ediyor", "#2196F3", false),
        ("İncelemede", "#FF9800", false),
        ("Tamamlandı", "#4CAF50", true),
    ];

    public async Task<IReadOnlyList<ProjeOzetDto>> ListeleAsync(bool arsivDahil = false, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.Projeler.AsNoTracking()
            .Where(p => !p.SablonMu && (arsivDahil || !p.ArsivMi))
            .OrderBy(p => p.Ad)
            .Select(p => new ProjeOzetDto(
                p.Id, p.Kod, p.Ad,
                p.Portfoy != null ? p.Portfoy.Ad : null,
                p.Sahibi != null ? p.Sahibi.AdSoyad : null,
                p.BaslangicTarihi, p.BitisTarihi, p.Durum, p.Oncelik,
                p.Gorevler.Count(),
                p.Gorevler.Count(g => g.Durum != null && g.Durum.KapanisDurumuMu),
                p.ArsivMi))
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
            foreach (var (d, i) in VarsayilanDurumlar.Select((d, i) => (d, i)))
                proje.Durumlar.Add(new IsAkisiDurumu { Ad = d.Ad, Renk = d.Renk, KapanisDurumuMu = d.Kapanis, Sira = i });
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
