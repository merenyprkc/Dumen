using Dumen.Domain;

namespace Dumen.Application.Dto;

/// <summary>Projenin iş akışı durumu (Kanban sütunu).</summary>
public sealed record DurumDto(int Id, string Ad, int Sira, bool KapanisMi);

/// <summary>Kanban kartı: görev özeti ve kartta gösterilen sayılar.</summary>
public sealed record KanbanGorevDto(
    GorevOzetDto Gorev, int MaddeSayisi, int TamamlananMadde, int YorumSayisi, IReadOnlyList<string> Etiketler);

/// <summary>Zaman çizelgesindeki kilometre taşı.</summary>
public sealed record KilometretasiDto(int Id, string Ad, DateTime Tarih, bool TamamlandiMi);

public sealed record KontrolMaddesiDto(int Id, string Metin, bool TamamlandiMi);

public sealed record YorumDto(int Id, string Yazar, string Icerik, DateTime Tarih, bool BenimMi, bool AiMi);

/// <summary>Görev detayı penceresi için her şey.</summary>
public sealed record GorevDetayDto(
    GorevOzetDto Ozet, string? Aciklama, string? OlusturanAdi, DateTime OlusturmaTarihi,
    IReadOnlyList<KontrolMaddesiDto> Maddeler, IReadOnlyList<YorumDto> Yorumlar, IReadOnlyList<string> Etiketler)
{
    public GorevKaydetDto KaydetDto() => new()
    {
        Id = Ozet.Id, ProjeId = Ozet.ProjeId, UstGorevId = Ozet.UstGorevId, Baslik = Ozet.Baslik, Aciklama = Aciklama,
        DurumId = Ozet.DurumId, Oncelik = Ozet.Oncelik, AtananId = Ozet.AtananId,
        BaslangicTarihi = Ozet.BaslangicTarihi, BitisTarihi = Ozet.BitisTarihi,
        TahminiSaat = Ozet.TahminiSaat, IlerlemeYuzde = Ozet.IlerlemeYuzde,
    };
}
