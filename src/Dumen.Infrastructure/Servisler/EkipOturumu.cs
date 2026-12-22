using Dumen.Application.Oturum;
using Dumen.Domain;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

/// <summary>Kullanıcının bir ekipteki rolünü, kapsamını ve yetkilerini oturuma yükler.</summary>
public static class EkipOturumu
{
    public const string DegistiMesaji = "Ekipteki yetkilerin değişti ya da artık bu ekipte değilsin. Ekran birazdan yenilenecek, sonra tekrar dene.";

    /// <summary>Oturumdaki rol ve yetkiler veritabanındakiyle hâlâ aynı mı? Üye çıkarılmış ya da rolü değişmiş olabilir.</summary>
    public static async Task<bool> GuncelMiAsync(DumenDbContext db, IOturum oturum, CancellationToken ct)
    {
        if (oturum.EkipId is not { } ekipId) return true;
        var u = await db.EkipUyelikleri.AsNoTracking()
            .Where(x => x.EkipId == ekipId && x.KullaniciId == oturum.KullaniciId && x.Durum == UyelikDurumu.Aktif)
            .Select(x => new
            {
                x.AltEkipId,
                Kapsam = x.Rol != null ? x.Rol.Kapsam : RolKapsami.Kendisi,
                Yetkiler = x.Rol != null ? x.Rol.Yetkiler.Select(y => y.Kod).ToList() : new List<string>(),
            })
            .FirstOrDefaultAsync(ct);
        return u is not null && u.Kapsam == oturum.Kapsam && u.AltEkipId == oturum.AltEkipId
               && Yetkiler.Tumu.All(y => u.Yetkiler.Contains(y.Kod) == oturum.YetkisiVarMi(y.Kod));
    }

    private sealed record Uyelik(int EkipId, string EkipAdi, int? AltEkipId, string? RolAdi, RolKapsami Kapsam, List<string> Yetkiler);

    private static IQueryable<Uyelik> Uyelikler(DumenDbContext db, int kullaniciId, int? ekipId = null) =>
        db.EkipUyelikleri.AsNoTracking()
            .Where(u => u.KullaniciId == kullaniciId && u.Durum == UyelikDurumu.Aktif && !u.Ekip.SilindiMi && (ekipId == null || u.EkipId == ekipId))
            .Select(u => new Uyelik(u.EkipId, u.Ekip.Ad, u.AltEkipId,
                u.Rol != null ? u.Rol.Ad : null,
                u.Rol != null ? u.Rol.Kapsam : RolKapsami.Kendisi,
                u.Rol != null ? u.Rol.Yetkiler.Select(y => y.Kod).ToList() : new List<string>()));

    private static async Task GirAsync(DumenDbContext db, MasaustuOturum oturum, Uyelik u, CancellationToken ct)
    {
        var altEkipUyeleri = u.AltEkipId is { } alt
            ? await db.EkipUyelikleri.AsNoTracking()
                .Where(x => x.AltEkipId == alt && x.Durum == UyelikDurumu.Aktif).Select(x => x.KullaniciId).ToListAsync(ct)
            : [];
        oturum.EkibeGir(u.EkipId, u.EkipAdi, u.RolAdi, u.Kapsam, u.AltEkipId, altEkipUyeleri, u.Yetkiler);
    }

    /// <summary>Yalnızca verilen ekibi açar. Kullanıcı o ekipte değilse oturum ekipsiz kalır; başka ekibe geçilmez.</summary>
    public static async Task AcAsync(DumenDbContext db, MasaustuOturum oturum, int ekipId, CancellationToken ct)
    {
        if (oturum.KullaniciId is { } ben && await Uyelikler(db, ben, ekipId).FirstOrDefaultAsync(ct) is { } u)
            await GirAsync(db, oturum, u, ct);
        else
            oturum.EktenCik();
    }

    /// <summary>
    /// istenenEkipId verilmezse kullanıcının son çalıştığı ekip, o da yoksa ilk aktif üyeliği açılır.
    /// Aktif üyeliği yoksa oturum ekipsiz kalır ve false döner.
    /// </summary>
    public static async Task<bool> YukleAsync(DumenDbContext db, MasaustuOturum oturum, int? istenenEkipId, CancellationToken ct)
    {
        if (oturum.KullaniciId is not { } ben) return false;

        var uyelikler = await Uyelikler(db, ben).ToListAsync(ct);
        var son = await db.Kullanicilar.Where(k => k.Id == ben).Select(k => k.SonEkipId).SingleAsync(ct);
        var istenen = istenenEkipId ?? son;
        var secilen = uyelikler.FirstOrDefault(u => u.EkipId == istenen) ?? uyelikler.OrderBy(u => u.EkipAdi).FirstOrDefault();
        if (secilen is null)
        {
            oturum.EktenCik();
            return false;
        }

        await GirAsync(db, oturum, secilen, ct);

        if (son != secilen.EkipId)
        {
            var k = await db.Kullanicilar.SingleAsync(x => x.Id == ben, ct);
            k.SonEkipId = secilen.EkipId;
            await db.SaveChangesAsync(ct);
        }
        return true;
    }
}
