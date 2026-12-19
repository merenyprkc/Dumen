using Dumen.Application.Oturum;
using Dumen.Domain.Ortak;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Servisler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Dumen.Infrastructure.Veri;

/// <summary>
/// Kaydetmeden önce oluşturan/güncelleyen alanlarını doldurur ve fiziksel silmeyi yumuşak silmeye çevirir.
/// </summary>
public sealed class DenetimInterceptor(IOturum oturum) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData e, InterceptionResult<int> sonuc)
    {
        Doldur(e.Context);
        return sonuc;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData e, InterceptionResult<int> sonuc, CancellationToken ct = default)
    {
        await YetkiGuncelOlmaliAsync(e.Context, ct);
        Doldur(e.Context);
        return sonuc;
    }

    /// <summary>
    /// Yetkiler girişte okunup bellekte tutulur. Ekipten çıkarılan ya da rolü değişen kişi açık kalan pencereden
    /// kayıt yapamasın diye proje ve görev verisi kaydedilmeden önce üyelik veritabanından doğrulanır.
    /// Hesap ve ekip kayıtlarını ilgili servisler kendileri denetler.
    /// </summary>
    private async Task YetkiGuncelOlmaliAsync(DbContext? db, CancellationToken ct)
    {
        if (db is not DumenDbContext dumen || oturum.EkipId is null) return;
        var denetlenecek = db.ChangeTracker.Entries<VarlikTabani>().Any(g =>
            g.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
            && g.Entity is not (Kullanici or Ekip or EkipUyeligi or AltEkip or Rol or Yetki));
        if (denetlenecek && !await EkipOturumu.GuncelMiAsync(dumen, oturum, ct))
            throw new YetkiYokException("", EkipOturumu.DegistiMesaji);
    }

    private void Doldur(DbContext? db)
    {
        if (db is null) return;
        var simdi = DateTime.Now;
        var kullaniciId = oturum.KullaniciId;

        foreach (var giris in db.ChangeTracker.Entries<VarlikTabani>())
        {
            switch (giris.State)
            {
                case EntityState.Added:
                    giris.Entity.OlusturmaTarihi = simdi;
                    giris.Entity.OlusturanId ??= kullaniciId;
                    // Yeni proje, portföy ve etiket oturumdaki ekibe girer
                    if (giris.Entity is IEkipVarligi ev && ev.EkipId == 0)
                        ev.EkipId = oturum.EkipId ?? throw new InvalidOperationException("Önce bir ekibe katılmalısınız.");
                    break;
                case EntityState.Modified:
                    giris.Entity.GuncellemeTarihi = simdi;
                    giris.Entity.GuncelleyenId = kullaniciId;
                    break;
                case EntityState.Deleted:
                    giris.State = EntityState.Modified;
                    giris.Entity.SilindiMi = true;
                    giris.Entity.GuncellemeTarihi = simdi;
                    giris.Entity.GuncelleyenId = kullaniciId;
                    break;
            }
        }
    }
}
