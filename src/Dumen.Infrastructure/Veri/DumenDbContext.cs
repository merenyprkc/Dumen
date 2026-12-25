using System.Linq.Expressions;
using Dumen.Application.Oturum;
using Dumen.Domain;
using Dumen.Domain.Ortak;
using Dumen.Domain.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Veri;

/// <summary>
/// Dümen veritabanı. Denetim alanları ve yumuşak silme <see cref="DenetimInterceptor"/> ile doldurulur.
/// Her işlem için IDbContextFactory ile kısa ömürlü bir örnek açılır.
/// Proje, görev, portföy ve etiketler yalnızca oturumdaki ekibe göre süzülür; "Üye" gibi yalnızca kendi
/// görevlerini gören roller başkasının görevini hiç görmez.
/// </summary>
public class DumenDbContext(DbContextOptions<DumenDbContext> options, IOturum? oturum = null) : DbContext(options)
{
    // Sorgu filtrelerinde kullanılır; EF her sorguda o anki bağlamın değerini okur
    private int AktifEkipId => oturum?.EkipId ?? -1;
    private bool SadeceKendiGorevleri => oturum?.Kapsam == RolKapsami.Kendisi;
    private int? Ben => oturum?.KullaniciId;

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<OturumAnahtari> OturumAnahtarlari => Set<OturumAnahtari>();
    public DbSet<SifreSifirlamaKodu> SifreSifirlamaKodlari => Set<SifreSifirlamaKodu>();
    public DbSet<Ekip> Ekipler => Set<Ekip>();
    public DbSet<AltEkip> AltEkipler => Set<AltEkip>();
    public DbSet<EkipUyeligi> EkipUyelikleri => Set<EkipUyeligi>();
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

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        // Tarihler yerel saat olarak saklanır (DateTime.Now); PostgreSQL'de saat dilimsiz sütun
        c.Properties<DateTime>().HaveColumnType("timestamp without time zone");
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ApplyConfigurationsFromAssembly(typeof(DumenDbContext).Assembly);

        // Tüm VarlikTabani türleri için ortak kurallar: sürüm (eş zamanlılık) ve yumuşak silme filtresi
        foreach (var tur in b.Model.GetEntityTypes().Where(t => typeof(VarlikTabani).IsAssignableFrom(t.ClrType)))
        {
            b.Entity(tur.ClrType).Property(nameof(VarlikTabani.SatirSurumu)).IsRowVersion();

            var p = Expression.Parameter(tur.ClrType, "e");
            var filtre = Expression.Lambda(
                Expression.Not(Expression.Property(p, nameof(VarlikTabani.SilindiMi))), p);
            b.Entity(tur.ClrType).HasQueryFilter(filtre);
        }

        // Ekibe ait kayıtlar: yalnızca oturumdaki ekibinki görünür
        b.Entity<Proje>().HasQueryFilter(x => !x.SilindiMi && x.EkipId == AktifEkipId);
        b.Entity<Portfoy>().HasQueryFilter(x => !x.SilindiMi && x.EkipId == AktifEkipId);
        b.Entity<Etiket>().HasQueryFilter(x => !x.SilindiMi && x.EkipId == AktifEkipId);
        b.Entity<Gorev>().HasQueryFilter(x => !x.SilindiMi && x.Proje.EkipId == AktifEkipId
                                              && (!SadeceKendiGorevleri || x.AtananId == Ben));

        // Zincirleme silme kapalı; kayıtlar yumuşak silinir
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
