using Dumen.Domain;

namespace Dumen.Application.Dto;

public sealed record GirisSonucu(bool Basarili, string? Hata = null, int? KullaniciId = null, string? AdSoyad = null)
{
    public static GirisSonucu Hatali(string hata) => new(false, hata);
}

public sealed record ProjeOzetDto(
    int Id, string Kod, string Ad, string? PortfoyAdi, string? SahibiAdi,
    DateTime? BaslangicTarihi, DateTime? BitisTarihi, ProjeDurumu Durum, Oncelik Oncelik,
    int GorevSayisi, int TamamlananGorevSayisi, bool ArsivMi)
{
    public int TamamlanmaYuzde => GorevSayisi == 0 ? 0 : TamamlananGorevSayisi * 100 / GorevSayisi;
}

public sealed record ProjeDetayDto(
    int Id, string Kod, string Ad, string? Aciklama, int? PortfoyId, int? SahibiId,
    DateTime? BaslangicTarihi, DateTime? BitisTarihi, decimal? Butce,
    ProjeDurumu Durum, Oncelik Oncelik, string? Renk, bool ArsivMi);

public sealed record SecenekDto(int Id, string Ad);

public sealed record ProjeSecenekleri(IReadOnlyList<SecenekDto> Kullanicilar, IReadOnlyList<SecenekDto> Portfoyler, bool ButceGorur);

public sealed record ProjeUyeDto(int KullaniciId, string AdSoyad, ProjeRolu Rol);

public sealed class ProjeKaydetDto
{
    /// <summary>Null ise üyelere dokunulmaz; doluysa proje üyeleri bu listeye eşitlenir.</summary>
    public List<ProjeUyeDto>? Uyeler { get; set; }

    public int Id { get; set; }
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    public int? PortfoyId { get; set; }
    public int? SahibiId { get; set; }
    public DateTime? BaslangicTarihi { get; set; }
    public DateTime? BitisTarihi { get; set; }
    public decimal? Butce { get; set; }
    public ProjeDurumu Durum { get; set; }
    public Oncelik Oncelik { get; set; } = Oncelik.Normal;
    public string? Renk { get; set; }
}

public sealed record GorevOzetDto(
    int Id, int ProjeId, string ProjeAdi, int? UstGorevId, string Baslik,
    int? DurumId, string? DurumAdi, bool KapaliMi, Oncelik Oncelik,
    int? AtananId, string? AtananAdi, DateTime? BaslangicTarihi, DateTime? BitisTarihi,
    decimal? TahminiSaat, int IlerlemeYuzde)
{
    public bool GeciktiMi => !KapaliMi && BitisTarihi is { } t && t.Date < DateTime.Today;
}

public sealed class GorevKaydetDto
{
    public int Id { get; set; }
    public int ProjeId { get; set; }
    public int? UstGorevId { get; set; }
    public string Baslik { get; set; } = "";
    public string? Aciklama { get; set; }
    public int? DurumId { get; set; }
    public Oncelik Oncelik { get; set; } = Oncelik.Normal;
    public int? AtananId { get; set; }
    public DateTime? BaslangicTarihi { get; set; }
    public DateTime? BitisTarihi { get; set; }
    public decimal? TahminiSaat { get; set; }
    public int IlerlemeYuzde { get; set; }
}
