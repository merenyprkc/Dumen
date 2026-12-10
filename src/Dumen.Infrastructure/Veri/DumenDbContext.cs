using System.Linq.Expressions;
using Dumen.Domain.Ortak;
using Dumen.Domain.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Veri;

/// <summary>
/// Dümen veritabanı. Denetim alanları ve yumuşak silme <see cref="DenetimInterceptor"/> ile doldurulur.
/// Masaüstünde her işlem için IDbContextFactory ile kısa ömürlü bir örnek açılır.
/// </summary>
public class DumenDbContext(DbContextOptions<DumenDbContext> options) : DbContext(options)
{
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Ekip> Ekipler => Set<Ekip>();
    public DbSet<Rol> Roller => Set<Rol>();
    public DbSet<Yetki> Yetkiler => Set<Yetki>();
    public DbSet<Portfoy> Portfoyler => Set<Portfoy>();
    public DbSet<Proje> Projeler => Set<Proje>();
    public DbSet<ProjeUyesi> ProjeUyeleri => Set<ProjeUyesi>();
    public DbSet<IsAkisiDurumu> IsAkisiDurumlari => Set<IsAkisiDurumu>();
    public DbSet<Kilometretasi> Kilometretaslari => Set<Kilometretasi>();
    public DbSet<Gorev> Gorevler => Set<Gorev>();
    public DbSet<GorevBagimliligi> GorevBagimliliklari => Set<GorevBagimliligi>();
    public DbSet<KontrolListesiMaddesi> KontrolListesiMaddeleri => Set<KontrolListesiMaddesi>();
    public DbSet<Etiket> Etiketler => Set<Etiket>();
    public DbSet<Yorum> Yorumlar => Set<Yorum>();
    public DbSet<Ek> Ekler => Set<Ek>();
    public DbSet<ZamanKaydi> ZamanKayitlari => Set<ZamanKaydi>();
    public DbSet<OzelAlan> OzelAlanlar => Set<OzelAlan>();
    public DbSet<OzelAlanDegeri> OzelAlanDegerleri => Set<OzelAlanDegeri>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
    public DbSet<EtkinlikKaydi> EtkinlikKayitlari => Set<EtkinlikKaydi>();
    public DbSet<AiSaglayici> AiSaglayicilar => Set<AiSaglayici>();
    public DbSet<AiPromptSablonu> AiPromptSablonlari => Set<AiPromptSablonu>();
    public DbSet<AiIstekKaydi> AiIstekKayitlari => Set<AiIstekKaydi>();
    public DbSet<AiKota> AiKotalari => Set<AiKota>();
    public DbSet<AiOneri> AiOnerileri => Set<AiOneri>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ApplyConfigurationsFromAssembly(typeof(DumenDbContext).Assembly);

        // Tüm VarlikTabani türleri için ortak kurallar: rowversion ve yumuşak silme filtresi
        foreach (var tur in b.Model.GetEntityTypes().Where(t => typeof(VarlikTabani).IsAssignableFrom(t.ClrType)))
        {
            b.Entity(tur.ClrType).Property(nameof(VarlikTabani.RowVersion)).IsRowVersion();

            var p = Expression.Parameter(tur.ClrType, "e");
            var filtre = Expression.Lambda(
                Expression.Not(Expression.Property(p, nameof(VarlikTabani.SilindiMi))), p);
            b.Entity(tur.ClrType).HasQueryFilter(filtre);
        }

        // Zincirleme silme kapalı; kayıtlar yumuşak silinir
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
