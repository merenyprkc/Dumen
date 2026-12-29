using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed class GorevDetayServisi(IDbContextFactory<DumenDbContext> fabrika, IOturum oturum) : IGorevDetayServisi
{
    public async Task<IReadOnlyList<DurumDto>> DurumlariGetirAsync(int projeId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.IsAkisiDurumlari.AsNoTracking().Where(d => d.ProjeId == projeId && d.Proje.EkipId == oturum.EkipId)
            .OrderBy(d => d.Sira).ThenBy(d => d.Id)
            .Select(d => new DurumDto(d.Id, d.Ad, d.Sira, d.KapanisDurumuMu))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<KanbanGorevDto>> PanoGetirAsync(int projeId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await KanbanAsync(db, db.Gorevler.Where(g => g.ProjeId == projeId), ct);
    }

    public async Task<IReadOnlyList<KanbanGorevDto>> GorevlerimAsync(CancellationToken ct = default)
    {
        var ben = oturum.KullaniciId;
        var sinir = DateTime.Now.AddDays(-14);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await KanbanAsync(db, db.Gorevler.Where(g => g.AtananId == ben && !g.Proje.ArsivMi
            && (g.Durum == null || !g.Durum.KapanisDurumuMu || (g.GuncellemeTarihi ?? g.OlusturmaTarihi) >= sinir)), ct);
    }

    private static async Task<IReadOnlyList<KanbanGorevDto>> KanbanAsync(DumenDbContext db, IQueryable<Gorev> sorgu, CancellationToken ct)
    {
        sorgu = sorgu.AsNoTracking();
        var gorevler = await Sorgular.GorevOzeti(sorgu.OrderBy(g => g.Sira).ThenBy(g => g.Id)).ToListAsync(ct);
        var sayilar = await sorgu
            .Select(g => new
            {
                g.Id,
                Madde = g.KontrolListesi.Count(),
                Biten = g.KontrolListesi.Count(m => m.TamamlandiMi),
                Yorum = g.Yorumlar.Count(),
                Etiketler = g.Etiketler.Select(e => e.Ad).ToList(),
            })
            .ToDictionaryAsync(x => x.Id, ct);
        return gorevler.Select(g =>
        {
            var s = sayilar[g.Id];
            return new KanbanGorevDto(g, s.Madde, s.Biten, s.Yorum, s.Etiketler);
        }).ToList();
    }

    public async Task<GorevDetayDto?> DetayGetirAsync(int gorevId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var ozet = await Sorgular.GorevOzeti(db.Gorevler.AsNoTracking().Where(g => g.Id == gorevId)).SingleOrDefaultAsync(ct);
        if (ozet is null) return null;

        var g = await db.Gorevler.AsNoTracking().Where(x => x.Id == gorevId)
            .Select(x => new { x.Aciklama, x.OlusturanId, x.OlusturmaTarihi }).SingleAsync(ct);
        var olusturan = g.OlusturanId is { } oid
            ? await db.Kullanicilar.AsNoTracking().Where(k => k.Id == oid).Select(k => k.AdSoyad).SingleOrDefaultAsync(ct)
            : null;
        var maddeler = await db.KontrolListesiMaddeleri.AsNoTracking().Where(m => m.GorevId == gorevId)
            .OrderBy(m => m.Sira).ThenBy(m => m.Id)
            .Select(m => new KontrolMaddesiDto(m.Id, m.Metin, m.TamamlandiMi)).ToListAsync(ct);
        var ben = oturum.KullaniciId;
        var yorumlar = await db.Yorumlar.AsNoTracking().Where(y => y.GorevId == gorevId)
            .OrderBy(y => y.OlusturmaTarihi).ThenBy(y => y.Id)
            .Select(y => new YorumDto(y.Id, y.Kullanici.AdSoyad, y.Icerik, y.OlusturmaTarihi, y.KullaniciId == ben, y.AiUrettiMi))
            .ToListAsync(ct);
        var etiketler = await db.Gorevler.AsNoTracking().Where(x => x.Id == gorevId)
            .SelectMany(x => x.Etiketler.Select(e => e.Ad)).ToListAsync(ct);

        return new GorevDetayDto(ozet, g.Aciklama, olusturan, g.OlusturmaTarihi, maddeler, yorumlar, etiketler);
    }

    public async Task TasiAsync(int gorevId, int durumId, int? sira = null, CancellationToken ct = default)
    {
        // Durum değiştirmek için görev düzenleme ya da yalnızca durum değiştirme yetkisi yeter (Üye kendi görevini taşıyabilir)
        var yetki = oturum.YetkisiVarMi(Yetkiler.GorevDuzenle) ? Yetkiler.GorevDuzenle : Yetkiler.GorevDurumDegistir;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await db.Gorevler.SingleAsync(g => g.Id == gorevId, ct);
        oturum.GorevYetkisiGerekli(yetki, gorev.AtananId);
        var durum = await db.IsAkisiDurumlari.SingleAsync(d => d.Id == durumId && d.ProjeId == gorev.ProjeId, ct);

        // Hedef sütundaki diğer görevler sırasıyla; taşınan görev istenen yere girer, sıralar baştan numaralanır
        var sutun = await db.Gorevler.Where(g => g.ProjeId == gorev.ProjeId && g.DurumId == durumId && g.Id != gorevId)
            .OrderBy(g => g.Sira).ThenBy(g => g.Id).ToListAsync(ct);
        sutun.Insert(Math.Clamp(sira ?? sutun.Count, 0, sutun.Count), gorev);
        for (var i = 0; i < sutun.Count; i++) sutun[i].Sira = i;

        if (gorev.DurumId != durumId)
        {
            var eskiKapali = gorev.DurumId is { } eski && await db.IsAkisiDurumlari.AnyAsync(d => d.Id == eski && d.KapanisDurumuMu, ct);
            gorev.DurumId = durumId;
            if (durum.KapanisDurumuMu) gorev.IlerlemeYuzde = 100;
            else if (eskiKapali && gorev.IlerlemeYuzde == 100) gorev.IlerlemeYuzde = 0;
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task AtaAsync(int gorevId, int? kullaniciId, CancellationToken ct = default)
    {
        // Ekip Lideri yalnızca kendi alt ekibindekilere atayabilir
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, kullaniciId);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        if (kullaniciId is { } k) await Sorgular.EkipUyesiGerekliAsync(db, oturum, k, ct);
        var gorev = await db.Gorevler.SingleAsync(g => g.Id == gorevId, ct);
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, gorev.AtananId);
        gorev.AtananId = kullaniciId;
        await db.SaveChangesAsync(ct);
    }

    public Task OncelikAyarlaAsync(int gorevId, Oncelik oncelik, CancellationToken ct = default) =>
        Guncelle(gorevId, g => g.Oncelik = oncelik, ct);

    public Task SonTarihAyarlaAsync(int gorevId, DateTime? tarih, CancellationToken ct = default) =>
        Guncelle(gorevId, g =>
        {
            if (tarih is { } t && g.BaslangicTarihi?.Date > t.Date)
                throw new ArgumentException("Son tarih, başlangıç tarihinden önce olamaz.");
            g.BitisTarihi = tarih?.Date;
        }, ct);

    public Task TarihleriAyarlaAsync(int gorevId, DateTime? baslangic, DateTime? bitis, CancellationToken ct = default) =>
        Guncelle(gorevId, g =>
        {
            if (baslangic?.Date > bitis?.Date) throw new ArgumentException("Bitiş tarihi başlangıçtan önce olamaz.");
            g.BaslangicTarihi = baslangic?.Date;
            g.BitisTarihi = bitis?.Date;
        }, ct);

    public async Task<IReadOnlyList<KilometretasiDto>> KilometretaslariAsync(int projeId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.Kilometretaslari.AsNoTracking().Where(k => k.ProjeId == projeId && k.Proje.EkipId == oturum.EkipId).OrderBy(k => k.Tarih)
            .Select(k => new KilometretasiDto(k.Id, k.Ad, k.Tarih, k.TamamlandiMi)).ToListAsync(ct);
    }

    public async Task<int> KilometretasiEkleAsync(int projeId, string ad, DateTime tarih, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        if (string.IsNullOrWhiteSpace(ad)) throw new ArgumentException("Kilometre taşının adı boş olamaz.");
        await using var db = await fabrika.CreateDbContextAsync(ct);
        if (!await db.Projeler.AnyAsync(p => p.Id == projeId, ct)) throw new InvalidOperationException("Proje bulunamadı.");
        var k = new Kilometretasi { ProjeId = projeId, Ad = ad.Trim(), Tarih = tarih.Date };
        db.Kilometretaslari.Add(k);
        await db.SaveChangesAsync(ct);
        return k.Id;
    }

    public async Task KilometretasiSilAsync(int id, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        db.Kilometretaslari.Remove(await db.Kilometretaslari.SingleAsync(k => k.Id == id && k.Proje.EkipId == oturum.EkipId, ct));
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> KopyalaAsync(int gorevId, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var k = await db.Gorevler.Include(g => g.KontrolListesi).Include(g => g.Etiketler)
            .AsNoTracking().SingleAsync(g => g.Id == gorevId, ct);
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, k.AtananId);
        var sonSira = await db.Gorevler.Where(g => g.ProjeId == k.ProjeId && g.DurumId == k.DurumId)
            .MaxAsync(g => (int?)g.Sira, ct) ?? -1;
        var etiketIdleri = k.Etiketler.Select(e => e.Id).ToList();
        var kopya = new Gorev
        {
            ProjeId = k.ProjeId, UstGorevId = k.UstGorevId, Baslik = KopyaAdi(k.Baslik), Aciklama = k.Aciklama,
            DurumId = k.DurumId, Oncelik = k.Oncelik, AtananId = k.AtananId,
            BaslangicTarihi = k.BaslangicTarihi, BitisTarihi = k.BitisTarihi, TahminiSaat = k.TahminiSaat,
            IlerlemeYuzde = k.IlerlemeYuzde, StoryPoint = k.StoryPoint, KilometretasiMi = k.KilometretasiMi,
            Sira = sonSira + 1,
            KontrolListesi = k.KontrolListesi.Select(m => new KontrolListesiMaddesi { Metin = m.Metin, TamamlandiMi = m.TamamlandiMi, Sira = m.Sira }).ToList(),
            Etiketler = await db.Etiketler.Where(e => etiketIdleri.Contains(e.Id)).ToListAsync(ct),
        };
        db.Gorevler.Add(kopya);
        await db.SaveChangesAsync(ct);
        return kopya.Id;
    }

    private static string KopyaAdi(string baslik)
    {
        var ad = baslik + " (kopya)";
        return ad.Length <= 300 ? ad : ad[..300];
    }

    public async Task GeriYukleAsync(int gorevId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await db.Gorevler.IgnoreQueryFilters().SingleAsync(g => g.Id == gorevId && g.Proje.EkipId == oturum.EkipId && !g.Proje.SilindiMi, ct);
        if (gorev.OlusturanId != oturum.KullaniciId || !oturum.YetkisiVarMi(Yetkiler.GorevDuzenle))
            oturum.GorevYetkisiGerekli(Yetkiler.GorevSil, gorev.AtananId);
        gorev.SilindiMi = false;
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> MaddeEkleAsync(int gorevId, string metin, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        if (string.IsNullOrWhiteSpace(metin)) throw new ArgumentException("Alt görev boş olamaz.");
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var atanan = await db.Gorevler.Where(g => g.Id == gorevId).Select(g => new { g.AtananId }).SingleOrDefaultAsync(ct)
                     ?? throw new InvalidOperationException("Görev bulunamadı.");
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, atanan.AtananId);
        var sira = await db.KontrolListesiMaddeleri.Where(m => m.GorevId == gorevId).MaxAsync(m => (int?)m.Sira, ct) ?? -1;
        var madde = new KontrolListesiMaddesi { GorevId = gorevId, Metin = metin.Trim(), Sira = sira + 1 };
        db.KontrolListesiMaddeleri.Add(madde);
        await db.SaveChangesAsync(ct);
        return madde.Id;
    }

    public async Task MaddeAyarlaAsync(int maddeId, bool tamamlandi, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var madde = await Madde(db, maddeId, ct);
        madde.TamamlandiMi = tamamlandi;
        await db.SaveChangesAsync(ct);
    }

    public async Task MaddeSilAsync(int maddeId, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        db.KontrolListesiMaddeleri.Remove(await Madde(db, maddeId, ct));
        await db.SaveChangesAsync(ct);
    }

    public async Task YorumEkleAsync(int gorevId, string icerik, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.YorumEkle);
        if (string.IsNullOrWhiteSpace(icerik)) throw new ArgumentException("Yorum boş olamaz.");
        await using var db = await fabrika.CreateDbContextAsync(ct);
        if (!await db.Gorevler.AnyAsync(g => g.Id == gorevId, ct)) throw new InvalidOperationException("Görev bulunamadı.");
        db.Yorumlar.Add(new Yorum { GorevId = gorevId, KullaniciId = oturum.KullaniciId ?? throw new YetkiYokException(Yetkiler.YorumEkle), Icerik = icerik.Trim() });
        await db.SaveChangesAsync(ct);
    }

    public async Task EtiketleriAyarlaAsync(int gorevId, IEnumerable<string> adlar, CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        var istenen = adlar.Select(a => a.Trim()).Where(a => a.Length > 0)
            .Select(a => a.Length > 50 ? a[..50] : a)
            .Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await db.Gorevler.Include(g => g.Etiketler).SingleAsync(g => g.Id == gorevId, ct);
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, gorev.AtananId);
        var mevcut = await db.Etiketler.ToListAsync(ct);
        gorev.Etiketler.Clear();
        foreach (var ad in istenen)
        {
            var etiket = mevcut.FirstOrDefault(e => string.Equals(e.Ad, ad, StringComparison.CurrentCultureIgnoreCase));
            if (etiket is null)
            {
                etiket = new Etiket { Ad = ad };
                mevcut.Add(etiket);
            }
            gorev.Etiketler.Add(etiket);
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Alt maddeyi görevi üzerinden yükler; görev görünmüyorsa (başka ekip) bulunamaz.</summary>
    private async Task<KontrolListesiMaddesi> Madde(DumenDbContext db, int maddeId, CancellationToken ct)
    {
        var madde = await db.KontrolListesiMaddeleri.SingleAsync(m => m.Id == maddeId, ct);
        var gorev = await db.Gorevler.Where(g => g.Id == madde.GorevId).Select(g => new { g.AtananId }).SingleOrDefaultAsync(ct)
                    ?? throw new InvalidOperationException("Görev bulunamadı.");
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, gorev.AtananId);
        return madde;
    }

    private async Task Guncelle(int gorevId, Action<Gorev> degistir, CancellationToken ct)
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var gorev = await db.Gorevler.SingleAsync(g => g.Id == gorevId, ct);
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, gorev.AtananId);
        degistir(gorev);
        await db.SaveChangesAsync(ct);
    }
}
