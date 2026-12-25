using Dumen.Domain.Varliklar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dumen.Infrastructure.Veri;

internal sealed class KullaniciYapilandirma : IEntityTypeConfiguration<Kullanici>
{
    public void Configure(EntityTypeBuilder<Kullanici> b)
    {
        b.Property(x => x.AdSoyad).HasMaxLength(150).IsRequired();
        b.Property(x => x.Eposta).HasMaxLength(200).IsRequired();
        b.Property(x => x.KullaniciAdi).HasMaxLength(50).IsRequired();
        b.Property(x => x.SifreHash).HasMaxLength(500);
        b.Property(x => x.Unvan).HasMaxLength(100);
        b.Property(x => x.Tema).HasMaxLength(100);
        b.Property(x => x.SaatlikUcret).HasPrecision(18, 2);
        b.Property(x => x.HaftalikKapasiteSaat).HasPrecision(5, 2);
        b.HasIndex(x => x.KullaniciAdi).IsUnique();
        b.HasIndex(x => x.Eposta).IsUnique();
    }
}

internal sealed class OturumAnahtariYapilandirma : IEntityTypeConfiguration<OturumAnahtari>
{
    public void Configure(EntityTypeBuilder<OturumAnahtari> b)
    {
        b.Property(x => x.Ozet).HasMaxLength(64).IsRequired();
        b.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId);
        b.HasIndex(x => x.Ozet).IsUnique();
        // Kullanıcıdaki yumuşak silme filtresiyle aynı: silinen hesabın oturumu da geçersizdir
        b.HasQueryFilter(x => !x.Kullanici.SilindiMi);
    }
}

internal sealed class SifreSifirlamaKoduYapilandirma : IEntityTypeConfiguration<SifreSifirlamaKodu>
{
    public void Configure(EntityTypeBuilder<SifreSifirlamaKodu> b)
    {
        b.Property(x => x.Ozet).HasMaxLength(500).IsRequired();
        b.Property(x => x.SatirSurumu).IsRowVersion();
        b.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId);
        b.HasQueryFilter(x => !x.Kullanici.SilindiMi);
    }
}

internal sealed class EkipYapilandirma : IEntityTypeConfiguration<Ekip>
{
    public void Configure(EntityTypeBuilder<Ekip> b)
    {
        b.Property(x => x.Ad).HasMaxLength(100).IsRequired();
        b.Property(x => x.Aciklama).HasMaxLength(500);
        b.Property(x => x.DavetKodu).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.DavetKodu).IsUnique();
    }
}

internal sealed class AltEkipYapilandirma : IEntityTypeConfiguration<AltEkip>
{
    public void Configure(EntityTypeBuilder<AltEkip> b)
    {
        b.Property(x => x.Ad).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.Ekip).WithMany(x => x.AltEkipler).HasForeignKey(x => x.EkipId);
    }
}

internal sealed class EkipUyeligiYapilandirma : IEntityTypeConfiguration<EkipUyeligi>
{
    public void Configure(EntityTypeBuilder<EkipUyeligi> b)
    {
        b.HasOne(x => x.Ekip).WithMany(x => x.Uyelikler).HasForeignKey(x => x.EkipId);
        b.HasOne(x => x.Kullanici).WithMany(x => x.Uyelikler).HasForeignKey(x => x.KullaniciId);
        b.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.RolId);
        b.HasOne(x => x.AltEkip).WithMany(x => x.Uyeler).HasForeignKey(x => x.AltEkipId);
        b.HasIndex(x => new { x.EkipId, x.KullaniciId }).IsUnique().HasFilter(Silinmemis);
    }

    internal const string Silinmemis = "\"SilindiMi\" = false";
}

internal sealed class RolYapilandirma : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> b)
    {
        b.Property(x => x.Ad).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.Ekip).WithMany(x => x.Roller).HasForeignKey(x => x.EkipId);
        b.HasIndex(x => new { x.EkipId, x.Ad }).IsUnique().HasFilter(EkipUyeligiYapilandirma.Silinmemis);
        b.HasMany(x => x.Yetkiler).WithMany(x => x.Roller).UsingEntity("RolYetki");
    }
}

internal sealed class YetkiYapilandirma : IEntityTypeConfiguration<Yetki>
{
    public void Configure(EntityTypeBuilder<Yetki> b)
    {
        b.Property(x => x.Kod).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Kod).IsUnique();
    }
}

internal sealed class PortfoyYapilandirma : IEntityTypeConfiguration<Portfoy>
{
    public void Configure(EntityTypeBuilder<Portfoy> b)
    {
        b.Property(x => x.Ad).HasMaxLength(150).IsRequired();
        b.HasOne(x => x.Sorumlu).WithMany().HasForeignKey(x => x.SorumluId);
        b.HasOne<Ekip>().WithMany().HasForeignKey(x => x.EkipId);
    }
}

internal sealed class ProjeYapilandirma : IEntityTypeConfiguration<Proje>
{
    public void Configure(EntityTypeBuilder<Proje> b)
    {
        b.Property(x => x.Kod).HasMaxLength(20).IsRequired();
        b.Property(x => x.Ad).HasMaxLength(200).IsRequired();
        b.Property(x => x.Butce).HasPrecision(18, 2);
        b.Property(x => x.Renk).HasMaxLength(20);
        b.HasIndex(x => new { x.EkipId, x.Kod }).IsUnique().HasFilter(EkipUyeligiYapilandirma.Silinmemis);
        b.HasOne<Ekip>().WithMany().HasForeignKey(x => x.EkipId);
        b.HasOne(x => x.Portfoy).WithMany(x => x.Projeler).HasForeignKey(x => x.PortfoyId);
        b.HasOne(x => x.Sahibi).WithMany().HasForeignKey(x => x.SahibiId);
    }
}

internal sealed class ProjeUyesiYapilandirma : IEntityTypeConfiguration<ProjeUyesi>
{
    public void Configure(EntityTypeBuilder<ProjeUyesi> b)
    {
        b.HasOne(x => x.Proje).WithMany(x => x.Uyeler).HasForeignKey(x => x.ProjeId);
        b.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId);
        b.HasIndex(x => new { x.ProjeId, x.KullaniciId }).IsUnique().HasFilter(EkipUyeligiYapilandirma.Silinmemis);
    }
}

internal sealed class IsAkisiDurumuYapilandirma : IEntityTypeConfiguration<IsAkisiDurumu>
{
    public void Configure(EntityTypeBuilder<IsAkisiDurumu> b)
    {
        b.Property(x => x.Ad).HasMaxLength(50).IsRequired();
        b.Property(x => x.Renk).HasMaxLength(20);
        b.HasOne(x => x.Proje).WithMany(x => x.Durumlar).HasForeignKey(x => x.ProjeId);
    }
}

internal sealed class KilometretasiYapilandirma : IEntityTypeConfiguration<Kilometretasi>
{
    public void Configure(EntityTypeBuilder<Kilometretasi> b)
    {
        b.Property(x => x.Ad).HasMaxLength(200).IsRequired();
        b.HasOne(x => x.Proje).WithMany(x => x.Kilometretaslari).HasForeignKey(x => x.ProjeId);
    }
}

internal sealed class GorevYapilandirma : IEntityTypeConfiguration<Gorev>
{
    public void Configure(EntityTypeBuilder<Gorev> b)
    {
        b.Property(x => x.Baslik).HasMaxLength(300).IsRequired();
        b.Property(x => x.TahminiSaat).HasPrecision(8, 2);
        b.Property(x => x.GerceklesenSaat).HasPrecision(8, 2);
        b.HasOne(x => x.Proje).WithMany(x => x.Gorevler).HasForeignKey(x => x.ProjeId);
        b.HasOne(x => x.UstGorev).WithMany(x => x.AltGorevler).HasForeignKey(x => x.UstGorevId);
        b.HasOne(x => x.Durum).WithMany().HasForeignKey(x => x.DurumId);
        b.HasOne(x => x.Atanan).WithMany().HasForeignKey(x => x.AtananId);
        b.HasMany(x => x.Etiketler).WithMany(x => x.Gorevler).UsingEntity("GorevEtiket");
        b.HasIndex(x => new { x.ProjeId, x.DurumId });
        b.HasIndex(x => x.AtananId);
    }
}

internal sealed class GorevBagimliligiYapilandirma : IEntityTypeConfiguration<GorevBagimliligi>
{
    public void Configure(EntityTypeBuilder<GorevBagimliligi> b)
    {
        b.HasOne(x => x.OncekiGorev).WithMany().HasForeignKey(x => x.OncekiGorevId);
        b.HasOne(x => x.SonrakiGorev).WithMany().HasForeignKey(x => x.SonrakiGorevId);
    }
}

internal sealed class KontrolListesiMaddesiYapilandirma : IEntityTypeConfiguration<KontrolListesiMaddesi>
{
    public void Configure(EntityTypeBuilder<KontrolListesiMaddesi> b)
    {
        b.Property(x => x.Metin).HasMaxLength(500).IsRequired();
        b.HasOne(x => x.Gorev).WithMany(x => x.KontrolListesi).HasForeignKey(x => x.GorevId);
    }
}

internal sealed class EtiketYapilandirma : IEntityTypeConfiguration<Etiket>
{
    public void Configure(EntityTypeBuilder<Etiket> b)
    {
        b.Property(x => x.Ad).HasMaxLength(50).IsRequired();
        b.Property(x => x.Renk).HasMaxLength(20);
        b.HasOne<Ekip>().WithMany().HasForeignKey(x => x.EkipId);
    }
}

internal sealed class YorumYapilandirma : IEntityTypeConfiguration<Yorum>
{
    public void Configure(EntityTypeBuilder<Yorum> b)
    {
        b.Property(x => x.Icerik).IsRequired();
        b.HasOne(x => x.Gorev).WithMany(x => x.Yorumlar).HasForeignKey(x => x.GorevId);
        b.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId);
    }
}

internal sealed class EkYapilandirma : IEntityTypeConfiguration<Ek>
{
    public void Configure(EntityTypeBuilder<Ek> b)
    {
        b.Property(x => x.DosyaAdi).HasMaxLength(260).IsRequired();
        b.Property(x => x.DepolamaYolu).HasMaxLength(500).IsRequired();
        b.HasIndex(x => new { x.IliskiliTur, x.IliskiliId });
    }
}

internal sealed class ZamanKaydiYapilandirma : IEntityTypeConfiguration<ZamanKaydi>
{
    public void Configure(EntityTypeBuilder<ZamanKaydi> b)
    {
        b.Property(x => x.Aciklama).HasMaxLength(500);
        b.HasOne(x => x.Gorev).WithMany(x => x.ZamanKayitlari).HasForeignKey(x => x.GorevId);
        b.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId);
    }
}

internal sealed class OzelAlanYapilandirma : IEntityTypeConfiguration<OzelAlan>
{
    public void Configure(EntityTypeBuilder<OzelAlan> b)
    {
        b.Property(x => x.Ad).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.Proje).WithMany().HasForeignKey(x => x.ProjeId);
    }
}

internal sealed class OzelAlanDegeriYapilandirma : IEntityTypeConfiguration<OzelAlanDegeri>
{
    public void Configure(EntityTypeBuilder<OzelAlanDegeri> b)
    {
        b.HasOne(x => x.OzelAlan).WithMany().HasForeignKey(x => x.OzelAlanId);
        b.HasOne(x => x.Gorev).WithMany().HasForeignKey(x => x.GorevId);
    }
}

internal sealed class BildirimYapilandirma : IEntityTypeConfiguration<Bildirim>
{
    public void Configure(EntityTypeBuilder<Bildirim> b)
    {
        b.Property(x => x.Baslik).HasMaxLength(200).IsRequired();
        b.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId);
        b.HasIndex(x => new { x.KullaniciId, x.OkunduMu });
    }
}

internal sealed class EtkinlikKaydiYapilandirma : IEntityTypeConfiguration<EtkinlikKaydi>
{
    public void Configure(EntityTypeBuilder<EtkinlikKaydi> b)
    {
        b.Property(x => x.Islem).HasMaxLength(50).IsRequired();
        b.Property(x => x.VarlikTuru).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.VarlikTuru, x.VarlikId });
    }
}

internal sealed class AiSaglayiciYapilandirma : IEntityTypeConfiguration<AiSaglayici>
{
    public void Configure(EntityTypeBuilder<AiSaglayici> b)
    {
        b.Property(x => x.Ad).HasMaxLength(100).IsRequired();
        b.Property(x => x.Model).HasMaxLength(200).IsRequired();
        b.Property(x => x.Endpoint).HasMaxLength(300);
        b.Property(x => x.AnahtarReferansi).HasMaxLength(200);
    }
}

internal sealed class AiPromptSablonuYapilandirma : IEntityTypeConfiguration<AiPromptSablonu>
{
    public void Configure(EntityTypeBuilder<AiPromptSablonu> b)
    {
        b.Property(x => x.Kod).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.Kod, x.Surum }).IsUnique();
    }
}

internal sealed class AiIstekKaydiYapilandirma : IEntityTypeConfiguration<AiIstekKaydi>
{
    public void Configure(EntityTypeBuilder<AiIstekKaydi> b)
    {
        b.Property(x => x.Ozellik).HasMaxLength(100).IsRequired();
        b.Property(x => x.Model).HasMaxLength(200).IsRequired();
        b.HasIndex(x => new { x.KullaniciId, x.Tarih });
    }
}

internal sealed class AiOneriYapilandirma : IEntityTypeConfiguration<AiOneri>
{
    public void Configure(EntityTypeBuilder<AiOneri> b)
    {
        b.Property(x => x.Tur).HasMaxLength(50).IsRequired();
        b.Property(x => x.OnerilenIcerikJson).IsRequired();
    }
}
