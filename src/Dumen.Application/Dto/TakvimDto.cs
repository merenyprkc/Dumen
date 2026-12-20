using Dumen.Domain;

namespace Dumen.Application.Dto;

public enum TakvimOgeTuru { Gorev, Kilometretasi, ProjeBitisi }

/// <summary>Takvimde bir güne düşen kayıt: görevin son tarihi, kilometre taşı ya da projenin bitişi.</summary>
public sealed record TakvimOgesi(
    TakvimOgeTuru Tur, int Id, int ProjeId, string Baslik, string ProjeAdi, DateTime Tarih, bool BittiMi,
    DateTime? Baslangic = null, int? AtananId = null, string? AtananAdi = null, Oncelik Oncelik = Oncelik.Normal)
{
    public bool GeciktiMi => !BittiMi && Tarih.Date < DateTime.Today;
}

/// <summary>Verilen tarih aralığının takvimi. TarihsizGorevler: son tarihi olmadığı için takvimde görünmeyen açık görevler.</summary>
public sealed record TakvimDto(
    IReadOnlyList<TakvimOgesi> Ogeler, IReadOnlyList<SecenekDto> Projeler, IReadOnlyList<TarihsizGorevDto> TarihsizGorevler);

public sealed record TarihsizGorevDto(int ProjeId, int? AtananId);
