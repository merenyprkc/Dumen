using System.Security.Cryptography;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

public sealed class EkipServisi(IDbContextFactory<DumenDbContext> fabrika, MasaustuOturum oturum) : IEkipServisi
{
    // Karışabilecek harfler (0/O, 1/I/L) yok
    private const string KodHarfleri = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    private const int KodUzunlugu = 8;
    private const int EnCokYanlisKod = 5;
    private static readonly TimeSpan YanlisKodSuresi = TimeSpan.FromMinutes(15);
    private const string YanlisKodIslemi = "Ekip.YanlisKod";

    private int Ben => oturum.KullaniciId ?? throw new InvalidOperationException("Oturum açık değil.");

    // ---------- Kurma, katılma, geçiş ----------

    public async Task<int> KurAsync(string ad, IReadOnlyList<RolTaslakDto>? roller = null, CancellationToken ct = default)
    {
        var ben = Ben;
        ad = AdKontrol(ad, "Ekibin adı");
        roller = roller is { Count: > 0 } ? roller : VarsayilanTaslaklar();
        if (roller.Select(r => r.Ad.Trim()).Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != roller.Count)
            throw new ArgumentException("Aynı adda iki rol olamaz.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        var yetkiler = await db.Yetkiler.ToDictionaryAsync(y => y.Kod, ct);
        var ekip = new Ekip { Ad = ad, DavetKodu = await YeniKodAsync(db, ct) };

        // İlk rol ekibi kuranındır; işaretlenmemişse en çok yetkisi olan seçilir. Yönetici rolü her zaman tam yetkilidir.
        var yonetici = roller.FirstOrDefault(r => r.YoneticiRoluMu) ?? roller.OrderByDescending(r => r.Yetkiler.Count).First();
        Rol? kurucuRolu = null;
        foreach (var t in roller)
        {
            var rol = new Rol { Ekip = ekip, Ad = AdKontrol(t.Ad, "Rolün adı"), Kapsam = t.Kapsam, YoneticiRoluMu = t == yonetici };
            if (rol.YoneticiRoluMu) rol.Kapsam = RolKapsami.TumEkip;
            var kodlar = rol.YoneticiRoluMu ? Yetkiler.Tumu.Select(y => y.Kod) : t.Yetkiler;
            foreach (var kod in kodlar.Distinct())
                if (yetkiler.TryGetValue(kod, out var y)) rol.Yetkiler.Add(y);
            ekip.Roller.Add(rol);
            if (rol.YoneticiRoluMu) kurucuRolu = rol;
        }

        ekip.Uyelikler.Add(new EkipUyeligi { KullaniciId = ben, Rol = kurucuRolu, Durum = UyelikDurumu.Aktif });
        db.Ekipler.Add(ekip);
        await db.SaveChangesAsync(ct);

        await EkipOturumu.YukleAsync(db, oturum, ekip.Id, ct);
        return ekip.Id;
    }

    public static IReadOnlyList<RolTaslakDto> VarsayilanTaslaklar() =>
        VarsayilanRoller.Tumu.Select((r, i) => new RolTaslakDto(0, r.Ad, r.Kapsam, r.Yetkiler, i == 0)).ToList();

    public async Task<string> KatilAsync(string davetKodu, CancellationToken ct = default)
    {
        var ben = Ben;
        var kod = KoduDuzelt(davetKodu);
        if (kod.Length == 0) throw new ArgumentException("Davet kodunu yaz.");

        await using var db = await fabrika.CreateDbContextAsync(ct);
        // Kod tahmin edilemesin diye yanlış denemeler sayılır
        var simdi = await SunucuSaati.GetirAsync(db, ct);
        var sinir = simdi - YanlisKodSuresi;
        if (await db.EtkinlikKayitlari.CountAsync(k => k.Islem == YanlisKodIslemi && k.KullaniciId == ben && k.Tarih > sinir, ct) >= EnCokYanlisKod)
            throw new ArgumentException($"Çok fazla yanlış kod denedin. {YanlisKodSuresi.TotalMinutes:0} dakika sonra tekrar dene.");
        var ekip = await db.Ekipler.SingleOrDefaultAsync(e => e.DavetKodu == kod, ct);
        if (ekip is null)
        {
            db.EtkinlikKayitlari.Add(new EtkinlikKaydi { KullaniciId = ben, Islem = YanlisKodIslemi, VarlikTuru = nameof(Kullanici), VarlikId = ben, Tarih = simdi });
            await db.SaveChangesAsync(ct);
            throw new ArgumentException("Bu kodla bir ekip bulunamadı. Kodu ekip yöneticisinden tekrar iste.");
        }

        var uyelik = await db.EkipUyelikleri.SingleOrDefaultAsync(u => u.EkipId == ekip.Id && u.KullaniciId == ben, ct);
        if (uyelik?.Durum == UyelikDurumu.Aktif) throw new ArgumentException($"Zaten \"{ekip.Ad}\" ekibindesin.");
        if (uyelik?.Durum == UyelikDurumu.Bekliyor) throw new ArgumentException($"\"{ekip.Ad}\" ekibine isteğin zaten gönderildi, onay bekleniyor.");

        if (uyelik is null)
            db.EkipUyelikleri.Add(new EkipUyeligi { EkipId = ekip.Id, KullaniciId = ben, Durum = UyelikDurumu.Bekliyor });
        else
        {
            // Daha önce reddedildiyse yeniden istek olarak açılır
            uyelik.Durum = UyelikDurumu.Bekliyor;
            uyelik.RolId = null;
            uyelik.AltEkipId = null;
        }
        await db.SaveChangesAsync(ct);
        return ekip.Ad;
    }

    public async Task<BekleyenIstekDto?> BekleyenIstegimAsync(CancellationToken ct = default)
    {
        var ben = Ben;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.EkipUyelikleri.AsNoTracking()
            .Where(u => u.KullaniciId == ben && u.Durum == UyelikDurumu.Bekliyor)
            .OrderByDescending(u => u.GuncellemeTarihi ?? u.OlusturmaTarihi)
            .Select(u => new BekleyenIstekDto(u.Id, u.Ekip.Ad, u.GuncellemeTarihi ?? u.OlusturmaTarihi))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<BekleyenIstekDto>> BekleyenIsteklerimAsync(CancellationToken ct = default)
    {
        var ben = Ben;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.EkipUyelikleri.AsNoTracking()
            .Where(u => u.KullaniciId == ben && u.Durum == UyelikDurumu.Bekliyor)
            .OrderBy(u => u.Ekip.Ad)
            .Select(u => new BekleyenIstekDto(u.Id, u.Ekip.Ad, u.GuncellemeTarihi ?? u.OlusturmaTarihi))
            .ToListAsync(ct);
    }

    public async Task IstegiGeriCekAsync(int uyelikId, CancellationToken ct = default)
    {
        var ben = Ben;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var u = await db.EkipUyelikleri.SingleAsync(x => x.Id == uyelikId && x.KullaniciId == ben && x.Durum == UyelikDurumu.Bekliyor, ct);
        db.EkipUyelikleri.Remove(u);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<EkipSecenekDto>> EkiplerimAsync(CancellationToken ct = default)
    {
        var ben = Ben;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.EkipUyelikleri.AsNoTracking()
            .Where(u => u.KullaniciId == ben && u.Durum == UyelikDurumu.Aktif)
            .OrderBy(u => u.Ekip.Ad)
            .Select(u => new EkipSecenekDto(u.EkipId, u.Ekip.Ad, u.Rol != null ? u.Rol.Ad : null))
            .ToListAsync(ct);
    }

    public async Task EkibeGecAsync(int ekipId, CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        if (!await EkipOturumu.YukleAsync(db, oturum, ekipId, ct) || oturum.EkipId != ekipId)
            throw new ArgumentException("Bu ekibin üyesi değilsin.");
    }

    public async Task OturumuYenileAsync(CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await EkipOturumu.YukleAsync(db, oturum, oturum.EkipId, ct);
    }

    // ---------- Ekip ekranı ----------

    public async Task<EkipDetayDto> GetirAsync(CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        var ben = Ben;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var ekip = await db.Ekipler.AsNoTracking().SingleAsync(e => e.Id == ekipId, ct);

        var uyelikler = await db.EkipUyelikleri.AsNoTracking()
            .Where(u => u.EkipId == ekipId && u.Durum != UyelikDurumu.Reddedildi)
            .Select(u => new
            {
                u.Id, u.KullaniciId, u.Kullanici.AdSoyad, u.Kullanici.Eposta, u.Durum, u.RolId,
                RolAdi = u.Rol != null ? u.Rol.Ad : null,
                LiderMi = u.Rol != null && u.Rol.Kapsam == RolKapsami.AltEkip,
                // Sıralama: önce Yönetici, sonra kapsamı geniş roller, en sonda rolü olmayanlar
                RolSirasi = u.Rol == null ? 9 : u.Rol.YoneticiRoluMu ? 0 : 1 + (int)u.Rol.Kapsam,
                u.AltEkipId,
                AltEkipAdi = u.AltEkip != null ? u.AltEkip.Ad : null,
                Tarih = u.GuncellemeTarihi ?? u.OlusturmaTarihi,
            })
            .ToListAsync(ct);

        var uyeler = uyelikler.Where(u => u.Durum == UyelikDurumu.Aktif)
            .OrderBy(u => u.RolSirasi).ThenBy(u => u.RolAdi).ThenBy(u => u.AdSoyad)
            .Select(u => new UyeDto(u.Id, u.KullaniciId, u.AdSoyad, u.Eposta, u.RolId, u.RolAdi, u.AltEkipId, u.AltEkipAdi, u.KullaniciId == ben))
            .ToList();
        var istekler = uyelikler.Where(u => u.Durum == UyelikDurumu.Bekliyor).OrderBy(u => u.Tarih)
            .Select(u => new KatilmaIstegiDto(u.Id, u.AdSoyad, u.Eposta, u.Tarih)).ToList();

        var altEkipler = (await db.AltEkipler.AsNoTracking().Where(a => a.EkipId == ekipId).OrderBy(a => a.Ad)
                .Select(a => new { a.Id, a.Ad }).ToListAsync(ct))
            .Select(a =>
            {
                var bu = uyelikler.Where(u => u.Durum == UyelikDurumu.Aktif && u.AltEkipId == a.Id).ToList();
                return new AltEkipDto(a.Id, a.Ad, bu.Count, bu.Where(u => u.LiderMi).Select(u => u.AdSoyad).ToList());
            }).ToList();

        var roller = (await db.Roller.AsNoTracking().Where(r => r.EkipId == ekipId)
                .Select(r => new { r.Id, r.Ad, r.Kapsam, r.YoneticiRoluMu, Yetkiler = r.Yetkiler.Select(y => y.Kod).ToList() })
                .ToListAsync(ct))
            .OrderByDescending(r => r.YoneticiRoluMu).ThenBy(r => r.Kapsam).ThenBy(r => r.Ad)
            .Select(r => new RolDto(r.Id, r.Ad, r.Kapsam, r.YoneticiRoluMu, r.Yetkiler,
                uyelikler.Count(u => u.Durum == UyelikDurumu.Aktif && u.RolId == r.Id)))
            .ToList();

        return new EkipDetayDto(ekip.Id, ekip.Ad, ekip.DavetKodu, uyeler, istekler, altEkipler, roller);
    }

    public async Task<IReadOnlyList<SecenekDto>> UyeSecenekleriAsync(CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.EkipUyelikleri.AsNoTracking()
            .Where(u => u.EkipId == ekipId && u.Durum == UyelikDurumu.Aktif && u.Kullanici.AktifMi)
            .OrderBy(u => u.Kullanici.AdSoyad)
            .Select(u => new SecenekDto(u.KullaniciId, u.Kullanici.AdSoyad))
            .ToListAsync(ct);
    }

    public async Task<int> BekleyenIstekSayisiAsync(CancellationToken ct = default)
    {
        if (oturum.EkipId is not { } ekipId || !oturum.YetkisiVarMi(Yetkiler.UyeOnayla)) return 0;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.EkipUyelikleri.CountAsync(u => u.EkipId == ekipId && u.Durum == UyelikDurumu.Bekliyor, ct);
    }

    public async Task<IReadOnlyList<IstekBildirimiDto>> OnayimiBekleyenlerAsync(CancellationToken ct = default)
    {
        var ben = Ben;
        await using var db = await fabrika.CreateDbContextAsync(ct);
        // Yetki oturumdan değil veritabanından okunur: rol başka bir pencerede değişmiş olabilir
        var ekipler = db.EkipUyelikleri
            .Where(u => u.KullaniciId == ben && u.Durum == UyelikDurumu.Aktif && u.Rol != null
                        && u.Rol.Yetkiler.Any(y => y.Kod == Yetkiler.UyeOnayla))
            .Select(u => u.EkipId);
        return await db.EkipUyelikleri.AsNoTracking()
            .Where(u => u.Durum == UyelikDurumu.Bekliyor && ekipler.Contains(u.EkipId))
            .OrderBy(u => u.GuncellemeTarihi ?? u.OlusturmaTarihi)
            .Select(u => new IstekBildirimiDto(u.Id, u.EkipId, u.Ekip.Ad, u.Kullanici.AdSoyad, u.GuncellemeTarihi ?? u.OlusturmaTarihi))
            .ToListAsync(ct);
    }

    public async Task IstegiYanitlaAsync(int uyelikId, bool onay, int? rolId = null, int? altEkipId = null, CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await YetkiGerekliAsync(db, Yetkiler.UyeOnayla, ct);
        var u = await db.EkipUyelikleri.SingleAsync(x => x.Id == uyelikId && x.EkipId == ekipId && x.Durum == UyelikDurumu.Bekliyor, ct);
        if (!onay)
        {
            u.Durum = UyelikDurumu.Reddedildi;
            await db.SaveChangesAsync(ct);
            return;
        }

        // Rol verilmezse en kısıtlı rol (ör. Üye)
        var roller = await db.Roller.Where(r => r.EkipId == ekipId).Include(r => r.Yetkiler).ToListAsync(ct);
        var rol = rolId is { } rid
            ? roller.SingleOrDefault(r => r.Id == rid) ?? throw new ArgumentException("Rol bulunamadı.")
            : roller.Where(r => !r.YoneticiRoluMu).OrderByDescending(r => r.Kapsam).ThenBy(r => r.Yetkiler.Count).FirstOrDefault();
        await RoluYonetebilmeliAsync(db, ekipId, rol?.Id, ct);
        if (altEkipId is { } a && !await db.AltEkipler.AnyAsync(x => x.Id == a && x.EkipId == ekipId, ct))
            throw new ArgumentException("Alt ekip bulunamadı.");

        u.Durum = UyelikDurumu.Aktif;
        u.Rol = rol;
        u.AltEkipId = altEkipId;
        await db.SaveChangesAsync(ct);
    }

    public async Task UyeyiGuncelleAsync(int uyelikId, int? rolId, int? altEkipId, CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await YetkiGerekliAsync(db, Yetkiler.UyeYonet, ct);
        var u = await db.EkipUyelikleri.Include(x => x.Rol)
            .SingleAsync(x => x.Id == uyelikId && x.EkipId == ekipId && x.Durum == UyelikDurumu.Aktif, ct);

        if (rolId != u.RolId)
        {
            var yeni = rolId is { } rid
                ? await db.Roller.SingleOrDefaultAsync(r => r.Id == rid && r.EkipId == ekipId, ct) ?? throw new ArgumentException("Rol bulunamadı.")
                : null;
            await RoluYonetebilmeliAsync(db, ekipId, yeni?.Id, ct);
            if (u.KullaniciId != Ben) await RoluYonetebilmeliAsync(db, ekipId, u.RolId, ct);
            if (u.Rol?.YoneticiRoluMu == true && yeni?.YoneticiRoluMu != true)
                await SonYoneticiDegilAsync(db, ekipId, u.Id, ct);
            u.Rol = yeni;
            u.RolId = yeni?.Id;
        }
        if (altEkipId is { } a && !await db.AltEkipler.AnyAsync(x => x.Id == a && x.EkipId == ekipId, ct))
            throw new ArgumentException("Alt ekip bulunamadı.");
        u.AltEkipId = altEkipId;
        await db.SaveChangesAsync(ct);

        if (u.KullaniciId == Ben || oturum.AltEkipId is not null) await EkipOturumu.YukleAsync(db, oturum, ekipId, ct);
    }

    public async Task UyeyiCikarAsync(int uyelikId, CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var u = await db.EkipUyelikleri.Include(x => x.Rol)
            .SingleAsync(x => x.Id == uyelikId && x.EkipId == ekipId && x.Durum == UyelikDurumu.Aktif, ct);
        // Kendi isteğiyle ayrılmak yetki gerektirmez
        if (u.KullaniciId != Ben)
        {
            await YetkiGerekliAsync(db, Yetkiler.UyeYonet, ct);
            await RoluYonetebilmeliAsync(db, ekipId, u.RolId, ct);
        }
        if (u.Rol?.YoneticiRoluMu == true) await SonYoneticiDegilAsync(db, ekipId, u.Id, ct);

        db.EkipUyelikleri.Remove(u);
        await db.SaveChangesAsync(ct);
        if (u.KullaniciId == Ben) await EkipOturumu.YukleAsync(db, oturum, null, ct);
    }

    private static async Task SonYoneticiDegilAsync(DumenDbContext db, int ekipId, int haricUyelikId, CancellationToken ct)
    {
        var baskaYonetici = await db.EkipUyelikleri.AnyAsync(x => x.EkipId == ekipId && x.Id != haricUyelikId
            && x.Durum == UyelikDurumu.Aktif && x.Rol != null && x.Rol.YoneticiRoluMu, ct);
        if (!baskaYonetici)
            throw new ArgumentException("Ekibin son yöneticisi bu rolden çıkarılamaz. Önce başka birini yönetici yap.");
    }

    // ---------- Alt ekipler ----------

    public async Task<int> AltEkipKaydetAsync(int id, string ad, CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        ad = AdKontrol(ad, "Alt ekibin adı");
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await YetkiGerekliAsync(db, Yetkiler.AltEkipYonet, ct);
        if (await db.AltEkipler.AnyAsync(a => a.EkipId == ekipId && a.Id != id && a.Ad == ad, ct))
            throw new ArgumentException($"\"{ad}\" adında bir alt ekip zaten var.");

        var alt = id == 0 ? db.AltEkipler.Add(new AltEkip { EkipId = ekipId }).Entity
            : await db.AltEkipler.SingleAsync(a => a.Id == id && a.EkipId == ekipId, ct);
        alt.Ad = ad;
        await db.SaveChangesAsync(ct);
        return alt.Id;
    }

    public async Task AltEkipSilAsync(int id, CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await YetkiGerekliAsync(db, Yetkiler.AltEkipYonet, ct);
        var alt = await db.AltEkipler.SingleAsync(a => a.Id == id && a.EkipId == ekipId, ct);
        // Üyeler ekipte kalır, yalnızca alt ekipten çıkar
        foreach (var u in await db.EkipUyelikleri.Where(u => u.AltEkipId == id).ToListAsync(ct))
            u.AltEkipId = null;
        db.AltEkipler.Remove(alt);
        await db.SaveChangesAsync(ct);
        if (oturum.AltEkipId == id) await EkipOturumu.YukleAsync(db, oturum, ekipId, ct);
    }

    // ---------- Roller ----------

    public async Task<int> RolKaydetAsync(RolTaslakDto t, CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        var ad = AdKontrol(t.Ad, "Rolün adı");
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await YetkiGerekliAsync(db, Yetkiler.RolYonet, ct);
        if (await db.Roller.AnyAsync(r => r.EkipId == ekipId && r.Id != t.Id && r.Ad == ad, ct))
            throw new ArgumentException($"\"{ad}\" adında bir rol zaten var.");

        var rol = t.Id == 0 ? db.Roller.Add(new Rol { EkipId = ekipId }).Entity
            : await db.Roller.Include(r => r.Yetkiler).SingleAsync(r => r.Id == t.Id && r.EkipId == ekipId, ct);
        if (t.Id != 0) await RoluYonetebilmeliAsync(db, ekipId, rol.Id, ct);
        rol.Ad = ad;
        // Yönetici rolünün yalnızca adı değişir; yetkileri ve kapsamı hep tamdır
        if (!rol.YoneticiRoluMu)
        {
            var istenen = t.Yetkiler.ToHashSet();
            // Yeni eklenen yetki ve genişletilen kapsam, rolü düzenleyende de olmalı
            var eklenen = istenen.Except(rol.Yetkiler.Select(y => y.Kod)).ToList();
            if (eklenen.Any(k => !oturum.YetkisiVarMi(k)) || (t.Kapsam < oturum.Kapsam && (t.Id == 0 || t.Kapsam < rol.Kapsam)))
                throw new YetkiYokException(Yetkiler.RolYonet, "Kendinde olmayan bir yetkiyi ya da senden geniş bir kapsamı role veremezsin.");
            rol.Kapsam = t.Kapsam;
            var yetkiler = await db.Yetkiler.Where(y => istenen.Contains(y.Kod)).ToListAsync(ct);
            rol.Yetkiler.Clear();
            foreach (var y in yetkiler) rol.Yetkiler.Add(y);
        }
        await db.SaveChangesAsync(ct);
        await EkipOturumu.YukleAsync(db, oturum, ekipId, ct); // kendi rolü değişmiş olabilir
        return rol.Id;
    }

    public async Task RolSilAsync(int id, CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await YetkiGerekliAsync(db, Yetkiler.RolYonet, ct);
        var rol = await db.Roller.SingleAsync(r => r.Id == id && r.EkipId == ekipId, ct);
        if (rol.YoneticiRoluMu) throw new ArgumentException("Yönetici rolü silinemez.");
        await RoluYonetebilmeliAsync(db, ekipId, id, ct);
        var sayi = await db.EkipUyelikleri.CountAsync(u => u.RolId == id && u.Durum == UyelikDurumu.Aktif, ct);
        if (sayi > 0) throw new ArgumentException($"Bu rolde {sayi} kişi var. Önce onlara başka bir rol ver.");
        db.Roller.Remove(rol);
        await db.SaveChangesAsync(ct);
    }

    // ---------- Ekip ayarları ----------

    public async Task<string> DavetKodunuYenileAsync(CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await YetkiGerekliAsync(db, Yetkiler.EkipAyarYonet, ct);
        var ekip = await db.Ekipler.SingleAsync(e => e.Id == ekipId, ct);
        ekip.DavetKodu = await YeniKodAsync(db, ct);
        await db.SaveChangesAsync(ct);
        return ekip.DavetKodu;
    }

    public async Task AdDegistirAsync(string ad, CancellationToken ct = default)
    {
        var ekipId = oturum.EkipGerekli();
        ad = AdKontrol(ad, "Ekibin adı");
        await using var db = await fabrika.CreateDbContextAsync(ct);
        await YetkiGerekliAsync(db, Yetkiler.EkipAyarYonet, ct);
        (await db.Ekipler.SingleAsync(e => e.Id == ekipId, ct)).Ad = ad;
        await db.SaveChangesAsync(ct);
        await EkipOturumu.YukleAsync(db, oturum, ekipId, ct);
    }

    // ---------- Yardımcılar ----------

    /// <summary>Yetkiyi denetler; oturumdaki yetkiler eskimişse (rol değişmiş, üye çıkarılmış) işlemi durdurur.</summary>
    private async Task YetkiGerekliAsync(DumenDbContext db, string yetki, CancellationToken ct)
    {
        if (!await EkipOturumu.GuncelMiAsync(db, oturum, ct)) throw new YetkiYokException(yetki, EkipOturumu.DegistiMesaji);
        oturum.YetkiGerekli(yetki);
    }

    /// <summary>
    /// Kimse kendisinden yetkili bir rolü veremez, değiştiremez ve o roldeki kişiyi yönetemez; yoksa yalnızca üye ya da
    /// rol yönetebilen biri kendini tam yetkili yapabilir. Ekibin en kısıtlı rolü (ör. Üye) her zaman verilebilir.
    /// </summary>
    private async Task RoluYonetebilmeliAsync(DumenDbContext db, int ekipId, int? rolId, CancellationToken ct)
    {
        if (rolId is null) return;
        var roller = await db.Roller.AsNoTracking().Where(r => r.EkipId == ekipId)
            .Select(r => new { r.Id, r.YoneticiRoluMu, r.Kapsam, Yetkiler = r.Yetkiler.Select(y => y.Kod).ToList() }).ToListAsync(ct);
        var rol = roller.Single(r => r.Id == rolId);
        var enKisitli = roller.Where(r => !r.YoneticiRoluMu).OrderByDescending(r => r.Kapsam).ThenBy(r => r.Yetkiler.Count).FirstOrDefault();
        if (rol.Id == enKisitli?.Id && !rol.Yetkiler.Any(YonetimYetkisiMi)) return;
        if (rol.Kapsam < oturum.Kapsam || rol.Yetkiler.Any(y => !oturum.YetkisiVarMi(y)))
            throw new YetkiYokException(Yetkiler.UyeYonet, "Bu rolün yetkileri seninkinden fazla. Bunu yalnızca daha yetkili biri yapabilir.");
    }

    private static bool YonetimYetkisiMi(string kod) => kod.StartsWith("Ekip.", StringComparison.Ordinal);

    public async Task<bool> OturumGuncelMiAsync(CancellationToken ct = default)
    {
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await EkipOturumu.GuncelMiAsync(db, oturum, ct);
    }

    private static string AdKontrol(string ad, string neyin)
    {
        ad = ad.Trim();
        if (ad.Length == 0) throw new ArgumentException($"{neyin} boş olamaz.");
        if (ad.Length > 100) throw new ArgumentException($"{neyin} en fazla 100 karakter olabilir.");
        return ad;
    }

    /// <summary>"dmn 4k7p9xwb", "DMN-4K7P9XWB" gibi yazımları aynı koda çevirir. Eski 4 harfli kodlar da geçerlidir.</summary>
    public static string KoduDuzelt(string kod)
    {
        var temiz = new string(kod.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        return temiz.Length is 7 or 3 + KodUzunlugu && temiz.StartsWith("DMN") ? $"DMN-{temiz[3..]}" : temiz.Length > 0 ? kod.Trim().ToUpperInvariant() : "";
    }

    private static async Task<string> YeniKodAsync(DumenDbContext db, CancellationToken ct)
    {
        while (true)
        {
            var kod = "DMN-" + new string(Enumerable.Range(0, KodUzunlugu).Select(_ => KodHarfleri[RandomNumberGenerator.GetInt32(KodHarfleri.Length)]).ToArray());
            if (!await db.Ekipler.IgnoreQueryFilters().AnyAsync(e => e.DavetKodu == kod, ct)) return kod;
        }
    }
}
