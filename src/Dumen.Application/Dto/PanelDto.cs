using Dumen.Domain;

namespace Dumen.Application.Dto;

public sealed record PanelOzetKartlari(int AcikGorev, int GecikenGorev, int BuHaftaBiten, int AktifProje);

public sealed record EkipOzetDto(int Id, string Ad, string? YoneticiAdi, int UyeSayisi);

public enum YaklasanTarihTuru { Kilometretasi, Gorev }

public sealed record YaklasanTarihDto(YaklasanTarihTuru Tur, string Baslik, string ProjeAdi, DateTime Tarih)
{
    public string TurAdi => Tur == YaklasanTarihTuru.Kilometretasi ? "Kilometre taşı" : "Görev";
}

public sealed record SonEtkinlikDto(string Kisi, string Metin, DateTime Tarih);

/// <summary>Ana panelin tüm verisi. Kapsam (hepsi / sadece benim) servis katmanında belirlenir.</summary>
public sealed record PanelDto(
    string AdSoyad,
    bool TumunuGorebilir,
    PanelOzetKartlari Kartlar,
    IReadOnlyList<ProjeOzetDto> Projeler,
    IReadOnlyList<EkipOzetDto> Ekipler,
    IReadOnlyList<GorevOzetDto> Gorevler,
    IReadOnlyList<YaklasanTarihDto> YaklasanTarihler,
    IReadOnlyList<SonEtkinlikDto> SonEtkinlikler)
{
    public bool BosMu => Projeler.Count == 0 && Ekipler.Count == 0 && Gorevler.Count == 0;

    private static DateTime HaftaSonu => DateTime.Today.AddDays(7 - ((int)DateTime.Today.DayOfWeek + 6) % 7 - 1); // pazar

    /// <summary>Bu hafta (bugünden pazara kadar) teslim edilmesi gereken açık görevlerim.</summary>
    public IReadOnlyList<GorevOzetDto> BuHaftakiTeslimler => Gorevler
        .Where(g => g.BitisTarihi is { } t && t.Date >= DateTime.Today && t.Date <= HaftaSonu)
        .OrderBy(g => g.BitisTarihi).ToList();

    /// <summary>Bu ay bitiş tarihi olan, henüz tamamlanmamış projeler.</summary>
    public int BuAyBitenProje => Projeler.Count(p =>
        p.Durum is not (ProjeDurumu.Tamamlandi or ProjeDurumu.IptalEdildi) &&
        p.BitisTarihi is { } t && t.Year == DateTime.Today.Year && t.Month == DateTime.Today.Month);

    /// <summary>Yapay zeka kapalıyken veya cevap vermezken gösterilen, kuralla yazılmış kısa özet.</summary>
    public string KisaOzet()
    {
        var k = Kartlar;
        if (k.AcikGorev == 0) return "Üzerinde açık görev yok.";

        var s = $"{k.AcikGorev} açık görevin var";
        if (k.GecikenGorev > 0)
        {
            var enAcil = Gorevler.Where(g => g.GeciktiMi).OrderBy(g => g.BitisTarihi).FirstOrDefault();
            s += $", {k.GecikenGorev} tanesi gecikti" + (enAcil is null ? "" : $" (en eskisi: \"{enAcil.Baslik}\")");
        }
        return s + ".";
    }
}
