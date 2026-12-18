using Dumen.Application.Oturum;
using Dumen.Domain.Ortak;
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

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData e, InterceptionResult<int> sonuc, CancellationToken ct = default)
    {
        Doldur(e.Context);
        return ValueTask.FromResult(sonuc);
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
