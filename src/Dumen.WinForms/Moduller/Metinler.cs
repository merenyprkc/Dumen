using Dumen.Domain;

namespace Dumen.WinForms.Moduller;

/// <summary>Sayılan değerlerin ekranda görünen Türkçe adları.</summary>
internal static class Metinler
{
    public static string Durum(ProjeDurumu d) => d switch
    {
        ProjeDurumu.Planlaniyor => "Planlanıyor",
        ProjeDurumu.Devam => "Devam ediyor",
        ProjeDurumu.Beklemede => "Beklemede",
        ProjeDurumu.Tamamlandi => "Tamamlandı",
        ProjeDurumu.IptalEdildi => "İptal edildi",
        _ => d.ToString(),
    };

    public static string Oncelik(Oncelik o) => o switch
    {
        Domain.Oncelik.Dusuk => "Düşük",
        Domain.Oncelik.Normal => "Normal",
        Domain.Oncelik.Yuksek => "Yüksek",
        Domain.Oncelik.Acil => "Acil",
        _ => o.ToString(),
    };
}
