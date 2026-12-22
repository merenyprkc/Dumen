using Dumen.Domain;

namespace Dumen.Application.Oturum;

/// <summary>Oturumun sunucudan masaüstüne gönderilen hali. Masaüstü bunu yalnızca ekranı düzenlemek için kullanır; yetkiyi sunucu denetler.</summary>
public sealed record OturumBilgisi(
    int KullaniciId, string AdSoyad, int? EkipId, string? EkipAdi, string? RolAdi, RolKapsami Kapsam, int? AltEkipId,
    IReadOnlyList<int> AltEkipUyeleri, IReadOnlyList<string> Yetkiler, bool EklerHazir = false)
{
    /// <summary>Ekip, kapsam ya da yetkiler farklı mı? (rolüm değişmiş ya da ekipten çıkarılmış olabilirim)</summary>
    public bool YetkilerAyniMi(IOturum oturum) =>
        EkipId == oturum.EkipId && Kapsam == oturum.Kapsam && AltEkipId == oturum.AltEkipId
        && Domain.Yetkiler.Tumu.All(y => Yetkiler.Contains(y.Kod) == oturum.YetkisiVarMi(y.Kod));
}
