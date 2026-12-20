namespace Dumen.Application.Dto;

public sealed record DurumSayisi(string Ad, int Sayi);

/// <summary>Bir kişinin açık görevleri; Geciken, Acik sayısına dahildir.</summary>
public sealed record IsYukuDto(int? KisiId, string Ad, int Acik, int Geciken);

public sealed record RaporSonucu(
    int Toplam, int Biten, int Geciken, int YediGunIcinde,
    IReadOnlyList<ProjeOzetDto> Projeler,
    IReadOnlyList<DurumSayisi> Durumlar,
    IReadOnlyList<IsYukuDto> IsYuku,
    IReadOnlyList<GorevOzetDto> Gecikenler)
{
    public int Acik => Toplam - Biten;
    public int TamamlanmaYuzde => Toplam == 0 ? 0 : Biten * 100 / Toplam;
}

/// <summary>Raporlar ekranının ham verisi. Arşivdeki projeler ve görevleri yoktur; sayılar <see cref="Hesapla"/> ile çıkarılır.</summary>
public sealed record RaporDto(
    IReadOnlyList<ProjeOzetDto> Projeler,
    IReadOnlyList<GorevOzetDto> Gorevler,
    IReadOnlyList<string> DurumSirasi)
{
    public const string Durumsuz = "Durumu yok";
    public const string Atanmamis = "Atanmamış";

    /// <summary>projeId verilirse yalnızca o projenin, verilmezse bütün projelerin raporu.</summary>
    public RaporSonucu Hesapla(int? projeId = null)
    {
        var gorevler = Gorevler.Where(g => projeId is null || g.ProjeId == projeId).ToList();
        var acik = gorevler.Where(g => !g.KapaliMi).ToList();
        var bugun = DateTime.Today;

        var sayilar = gorevler.GroupBy(g => g.DurumAdi ?? Durumsuz).ToDictionary(g => g.Key, g => g.Count());
        var durumlar = DurumSirasi.Append(Durumsuz).Distinct().Where(sayilar.ContainsKey)
            .Select(d => new DurumSayisi(d, sayilar[d])).ToList();

        // En yüklü kişi üstte, atanmamış görevler en altta
        var isYuku = acik.GroupBy(g => g.AtananId)
            .Select(g => new IsYukuDto(g.Key, g.First().AtananAdi ?? Atanmamis, g.Count(), g.Count(x => x.GeciktiMi)))
            .OrderBy(k => k.KisiId is null).ThenByDescending(k => k.Acik).ThenBy(k => k.Ad, StringComparer.CurrentCulture)
            .ToList();

        return new RaporSonucu(
            gorevler.Count, gorevler.Count - acik.Count, acik.Count(g => g.GeciktiMi),
            acik.Count(g => g.BitisTarihi is { } t && t.Date >= bugun && t.Date <= bugun.AddDays(7)),
            Projeler.Where(p => projeId is null || p.Id == projeId).OrderBy(p => p.BitisTarihi ?? DateTime.MaxValue).ToList(),
            durumlar, isYuku,
            acik.Where(g => g.GeciktiMi).OrderBy(g => g.BitisTarihi).ThenBy(g => g.Id).ToList());
    }
}
