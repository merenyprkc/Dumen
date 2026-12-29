using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Ortak;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure.Servisler;

public sealed class ProjeServisi(
    IDbContextFactory<DumenDbContext> fabrika, IOturum oturum, IDosyaDeposu depo,
    ILogger<ProjeServisi>? log = null) : IProjeServisi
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
        var butceGorur = oturum.YetkisiVarMi(Yetkiler.ButceGor);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.Projeler.AsNoTracking().Where(p => p.Id == id)
            .Select(p => new ProjeDetayDto(p.Id, p.Kod, p.Ad, p.Aciklama, p.PortfoyId, p.SahibiId,
                p.BaslangicTarihi, p.BitisTarihi, butceGorur ? p.Butce : null, p.Durum, p.Oncelik, p.Renk, p.ArsivMi))
            .SingleOrDefaultAsync(ct);
    }

    public async Task<int> KaydetAsync(ProjeKaydetDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Ad)) throw new ArgumentException("Proje adı boş olamaz.");
        if (string.IsNullOrWhiteSpace(dto.Kod)) throw new ArgumentException("Proje kodu boş olamaz.");
        if (dto.BaslangicTarihi > dto.BitisTarihi) throw new ArgumentException("Bitiş tarihi başlangıçtan önce olamaz.");

        var ekipId = oturum.EkipGerekli();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var kod = dto.Kod.Trim().ToUpperInvariant();
        if (await db.Projeler.IgnoreQueryFilters().AnyAsync(p => !p.SilindiMi && p.EkipId == ekipId && p.Kod == kod && p.Id != dto.Id, ct))
            throw new ArgumentException($"'{kod}' kodlu başka bir proje zaten var.");

        Proje proje;
        int? eskiSahip = null;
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
            eskiSahip = proje.SahibiId;
            proje.SahibiId = dto.SahibiId;
        }

        // Eskiden ekipte olup ayrılmış kişiler projede kalabilir; yalnızca yeni eklenenler denetlenir
        var eskiler = dto.Id == 0 ? [] : await db.ProjeUyeleri.IgnoreQueryFilters().Where(u => u.ProjeId == dto.Id).Select(u => u.KullaniciId).ToListAsync(ct);
        if (eskiSahip is { } es) eskiler.Add(es);
        var yeniler = (dto.Uyeler ?? []).Select(u => u.KullaniciId).ToList();
        if (dto.SahibiId is { } sahip) yeniler.Add(sahip);
        await Sorgular.HepsiEkiptenOlmaliAsync(db, ekipId, yeniler.Except(eskiler), ct);
        if (dto.PortfoyId is { } portfoy && !await db.Portfoyler.AnyAsync(x => x.Id == portfoy, ct))
            throw new ArgumentException("Portföy bulunamadı.");

        proje.Kod = dto.Kod.Trim().ToUpperInvariant();
        proje.Ad = dto.Ad.Trim();
        proje.Aciklama = dto.Aciklama;
        proje.PortfoyId = dto.PortfoyId;
        proje.BaslangicTarihi = dto.BaslangicTarihi;
        proje.BitisTarihi = dto.BitisTarihi;
        if (oturum.YetkisiVarMi(Yetkiler.ButceGor)) proje.Butce = dto.Butce; // göremeyen değiştiremez, eski değer korunur
        proje.Durum = dto.Durum;
        proje.Oncelik = dto.Oncelik;
        proje.Renk = dto.Renk;

        if (dto.Uyeler is not null)
            await UyeleriEsitleAsync(db, proje, dto.Id == 0, dto.Uyeler, ct);

        await db.SaveChangesAsync(ct);
        return proje.Id;
    }

    /// <summary>
    /// Proje üyelerini istenen listeye eşitler. Önceden çıkarılmış (yumuşak silinmiş) üye tekrar eklenirse
    /// yeni kayıt açmak yerine eski kayıt geri getirilir. Proje en az bir yönetici ile kalmalıdır.
    /// </summary>
    private static async Task UyeleriEsitleAsync(DumenDbContext db, Proje proje, bool yeniProje, List<ProjeUyeDto> istenen, CancellationToken ct)
    {
        var istenenler = istenen.GroupBy(u => u.KullaniciId).ToDictionary(g => g.Key, g => g.Last().Rol);
        if (!istenenler.Values.Any(r => r == ProjeRolu.Yonetici))
            throw new ArgumentException("Projede en az bir yönetici olmalı.");

        var mevcut = yeniProje
            ? proje.Uyeler.ToList()
            : await db.ProjeUyeleri.IgnoreQueryFilters().Where(u => u.ProjeId == proje.Id).ToListAsync(ct);

        foreach (var uye in mevcut)
        {
            if (istenenler.Remove(uye.KullaniciId, out var rol))
            {
                uye.SilindiMi = false;
                uye.ProjeRolu = rol;
            }
            else if (yeniProje)
                proje.Uyeler.Remove(uye);
            else if (!uye.SilindiMi)
                uye.SilindiMi = true;
        }

        foreach (var (kullaniciId, rol) in istenenler)
            proje.Uyeler.Add(new ProjeUyesi { KullaniciId = kullaniciId, ProjeRolu = rol });
    }

    public async Task<ProjeSecenekleri> SecenekleriGetirAsync(CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        // Yalnızca ekibin aktif üyeleri
        var ekipId = oturum.EkipId ?? -1;
        var kullanicilar = await db.EkipUyelikleri.AsNoTracking()
            .Where(u => u.EkipId == ekipId && u.Durum == UyelikDurumu.Aktif && u.Kullanici.AktifMi)
            .OrderBy(u => u.Kullanici.AdSoyad).Select(u => new SecenekDto(u.KullaniciId, u.Kullanici.AdSoyad)).ToListAsync(ct);
        var portfoyler = await db.Portfoyler.AsNoTracking()
            .OrderBy(p => p.Ad).Select(p => new SecenekDto(p.Id, p.Ad)).ToListAsync(ct);
        return new ProjeSecenekleri(kullanicilar, portfoyler, oturum.YetkisiVarMi(Yetkiler.ButceGor));
    }

    public async Task<IReadOnlyList<ProjeUyeDto>> UyeleriGetirAsync(int projeId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.ProjeUyeleri.AsNoTracking().Where(u => u.ProjeId == projeId && u.Proje.EkipId == oturum.EkipId)
            .OrderBy(u => u.Kullanici.AdSoyad)
            .Select(u => new ProjeUyeDto(u.KullaniciId, u.Kullanici.AdSoyad, u.ProjeRolu))
            .ToListAsync(ct);
    }

    public async Task ArsivleAsync(int id, bool arsiv, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.ProjeAyarYonet);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var proje = await db.Projeler.SingleAsync(p => p.Id == id, ct);
        proje.ArsivMi = arsiv;
        await db.SaveChangesAsync(ct);
    }

    public async Task SilAsync(int id, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.ProjeAyarYonet);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var proje = await db.Projeler.SingleAsync(p => p.Id == id, ct);

        // Daha önce tek tek silinmiş görevler de alınır: geri yüklenebilsinler diye dosyaları depoda duruyor.
        // Filtre kapalı, çünkü silen kişi görmediği görevleri de silmeli; proje yukarıda ekibe göre denetlendi.
        var gorevIdleri = db.Gorevler.IgnoreQueryFilters().Where(g => g.ProjeId == id).Select(g => g.Id);
        var ekler = await db.Ekler.Where(e =>
            (e.IliskiliTur == IliskiliTur.Gorev && gorevIdleri.Contains(e.IliskiliId))
            || (e.IliskiliTur == IliskiliTur.Proje && e.IliskiliId == id)).ToListAsync(ct);

        List<VarlikTabani> silinecekler =
        [
            proje, .. ekler,
            .. await db.Gorevler.IgnoreQueryFilters().Where(g => g.ProjeId == id && !g.SilindiMi).ToListAsync(ct),
            .. await db.Yorumlar.IgnoreQueryFilters().Where(y => gorevIdleri.Contains(y.GorevId) && !y.SilindiMi).ToListAsync(ct),
            .. await db.KontrolListesiMaddeleri.IgnoreQueryFilters().Where(m => gorevIdleri.Contains(m.GorevId) && !m.SilindiMi).ToListAsync(ct),
            .. await db.ProjeUyeleri.Where(u => u.ProjeId == id).ToListAsync(ct),
            .. await db.IsAkisiDurumlari.Where(d => d.ProjeId == id).ToListAsync(ct),
            .. await db.Kilometretaslari.Where(k => k.ProjeId == id).ToListAsync(ct),
        ];
        foreach (var varlik in silinecekler) varlik.SilindiMi = true;
        await db.SaveChangesAsync(ct); // hepsi tek işlemde: yarım silinmiş proje kalmaz

        if (ekler.Count == 0) return;
        try { await depo.SilAsync(ekler.Select(e => e.DepolamaYolu).ToList(), CancellationToken.None); }
        catch (Exception ex) { log?.LogWarning(ex, "Silinen projenin ({Proje}) {Sayi} dosyası depodan silinemedi", id, ekler.Count); }
    }
}
