using Dumen.Domain;

namespace Dumen.Application.Dto;

public sealed record KayitDto(string AdSoyad, string Eposta, string KullaniciAdi, string Sifre);

/// <summary>Ekip kurarken ya da Roller ekranında düzenlenen rol. Id 0 ise yeni roldür.</summary>
public sealed record RolTaslakDto(int Id, string Ad, RolKapsami Kapsam, IReadOnlyList<string> Yetkiler, bool YoneticiRoluMu = false)
{
    /// <summary>Ekip kurulurken önerilen roller; ilki kuranın rolüdür.</summary>
    public static IReadOnlyList<RolTaslakDto> Varsayilanlar() =>
        VarsayilanRoller.Tumu.Select((r, i) => new RolTaslakDto(0, r.Ad, r.Kapsam, r.Yetkiler, i == 0)).ToList();
}

public sealed record EkipSecenekDto(int Id, string Ad, string? RolAdi);

/// <summary>Kullanıcının onay bekleyen katılma isteği.</summary>
public sealed record BekleyenIstekDto(int UyelikId, string EkipAdi, DateTime Tarih);

public sealed record UyeDto(int UyelikId, int KullaniciId, string AdSoyad, string Eposta, int? RolId, string? RolAdi,
    int? AltEkipId, string? AltEkipAdi, bool BenMiyim);

public sealed record KatilmaIstegiDto(int UyelikId, string AdSoyad, string Eposta, DateTime Tarih);

/// <summary>Kullanıcının onaylama yetkisi olan bir ekibe gelmiş katılma isteği (bildirim için).</summary>
public sealed record IstekBildirimiDto(int UyelikId, int EkipId, string EkipAdi, string AdSoyad, DateTime Tarih);

public sealed record AltEkipDto(int Id, string Ad, int UyeSayisi, IReadOnlyList<string> Liderler);

public sealed record RolDto(int Id, string Ad, RolKapsami Kapsam, bool YoneticiRoluMu, IReadOnlyList<string> Yetkiler, int UyeSayisi);

public sealed record EkipDetayDto(
    int Id,
    string Ad,
    string DavetKodu,
    IReadOnlyList<UyeDto> Uyeler,
    IReadOnlyList<KatilmaIstegiDto> Istekler,
    IReadOnlyList<AltEkipDto> AltEkipler,
    IReadOnlyList<RolDto> Roller);
