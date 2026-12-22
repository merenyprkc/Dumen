using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

/// <summary>Birden fazla serviste kullanılan ortak sorgu parçaları ve varsayılan değerler.</summary>
internal static class Sorgular
{
    /// <summary>Yeni projede varsayılan iş akışı durumları.</summary>
    public static readonly (string Ad, string Renk, bool Kapanis)[] VarsayilanDurumlar =
    [
        ("Yapılacak", "#9E9E9E", false),
        ("Devam ediyor", "#2196F3", false),
        ("İncelemede", "#FF9800", false),
        ("Tamamlandı", "#4CAF50", true),
    ];

    public static void VarsayilanDurumlariEkle(Proje proje)
    {
        for (var i = 0; i < VarsayilanDurumlar.Length; i++)
        {
            var d = VarsayilanDurumlar[i];
            proje.Durumlar.Add(new IsAkisiDurumu { Ad = d.Ad, Renk = d.Renk, KapanisDurumuMu = d.Kapanis, Sira = i });
        }
    }

    /// <summary>
    /// Pano, takvim ve raporlarda görünen projeler (arşiv ve şablonlar hariç). Yönetici ve Ekip Lideri ekibin bütün
    /// projelerini görür; Üye yalnızca içinde yer aldığı projeleri.
    /// </summary>
    public static IQueryable<Proje> GorunurProjeler(DumenDbContext db, IOturum oturum)
    {
        var id = oturum.KullaniciId;
        var tumu = oturum.Kapsam != RolKapsami.Kendisi;
        return db.Projeler.AsNoTracking().Where(p => !p.SablonMu && !p.ArsivMi &&
            (tumu || p.SahibiId == id || p.Uyeler.Any(u => u.KullaniciId == id) || p.Gorevler.Any(g => g.AtananId == id)));
    }

    public static IQueryable<ProjeOzetDto> ProjeOzeti(IQueryable<Proje> sorgu) =>
        sorgu.Select(p => new ProjeOzetDto(
            p.Id, p.Kod, p.Ad,
            p.Portfoy != null ? p.Portfoy.Ad : null,
            p.Sahibi != null ? p.Sahibi.AdSoyad : null,
            p.BaslangicTarihi, p.BitisTarihi, p.Durum, p.Oncelik,
            p.Gorevler.Count(),
            p.Gorevler.Count(g => g.Durum != null && g.Durum.KapanisDurumuMu),
            p.ArsivMi));

    /// <summary>Sıralama yapmadan görev özetine çevirir; sıralamayı çağıran belirler.</summary>
    public static IQueryable<GorevOzetDto> GorevOzeti(IQueryable<Gorev> sorgu) =>
        sorgu.Select(g => new GorevOzetDto(
            g.Id, g.ProjeId, g.Proje.Ad, g.UstGorevId, g.Baslik,
            g.DurumId, g.Durum != null ? g.Durum.Ad : null, g.Durum != null && g.Durum.KapanisDurumuMu,
            g.Oncelik, g.AtananId, g.Atanan != null ? g.Atanan.AdSoyad : null,
            g.BaslangicTarihi, g.BitisTarihi, g.TahminiSaat, g.IlerlemeYuzde));

    /// <summary>Görev yalnızca ekibin aktif üyelerine atanabilir.</summary>
    public static async Task EkipUyesiGerekliAsync(DumenDbContext db, IOturum oturum, int kullaniciId, CancellationToken ct)
    {
        var ekipId = oturum.EkipGerekli();
        if (!await db.EkipUyelikleri.AnyAsync(u => u.EkipId == ekipId && u.KullaniciId == kullaniciId && u.Durum == UyelikDurumu.Aktif, ct))
            throw new ArgumentException("Görev yalnızca ekibin üyelerine atanabilir.");
    }

    /// <summary>Proje sahibi ve üyeleri de ekipten olmalı; yoksa numara deneyerek başka ekiplerdeki kişilerin adı görülebilir.</summary>
    public static async Task HepsiEkiptenOlmaliAsync(DumenDbContext db, int ekipId, IEnumerable<int> kullanicilar, CancellationToken ct)
    {
        var istenen = kullanicilar.Distinct().ToList();
        var ekipten = await db.EkipUyelikleri.CountAsync(
            u => u.EkipId == ekipId && u.Durum == UyelikDurumu.Aktif && istenen.Contains(u.KullaniciId), ct);
        if (ekipten != istenen.Count) throw new ArgumentException("Projeye yalnızca ekibin üyeleri eklenebilir.");
    }
}
