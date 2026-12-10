using System.ComponentModel;
using Dumen.Application.Servisler;
using Microsoft.Extensions.AI;

namespace Dumen.AI;

/// <summary>
/// Dümen Asistanı'nın kullanabildiği araçlar (tool calling). Araçlar servis katmanını çağırır,
/// böylece kullanıcının yetkileriyle çalışır. Veri değiştiren araçlar onay akışıyla sonra eklenecek.
/// </summary>
public sealed class AsistanAraclari(IProjeServisi projeler, IGorevServisi gorevler)
{
    public IList<AITool> Tumu() =>
    [
        AIFunctionFactory.Create(ProjeleriListele, "ProjeleriListele"),
        AIFunctionFactory.Create(BanaAtananGorevler, "BanaAtananGorevler"),
        AIFunctionFactory.Create(ProjeGorevleri, "ProjeGorevleri"),
    ];

    [Description("Arşivde olmayan tüm projeleri kod, ad, durum ve tamamlanma yüzdesiyle listeler.")]
    private async Task<string> ProjeleriListele()
    {
        var liste = await projeler.ListeleAsync();
        if (liste.Count == 0) return "Hiç proje yok.";
        return string.Join("\n", liste.Select(p =>
            $"[{p.Id}] {p.Kod} - {p.Ad} | durum: {p.Durum} | bitiş: {p.BitisTarihi:dd.MM.yyyy} | %{p.TamamlanmaYuzde} tamam"));
    }

    [Description("Oturumdaki kullanıcıya atanmış açık görevleri listeler; gecikenleri işaretler.")]
    private async Task<string> BanaAtananGorevler()
    {
        var liste = await gorevler.BanaAtananlarAsync();
        if (liste.Count == 0) return "Size atanmış açık görev yok.";
        return string.Join("\n", liste.Select(GorevSatiri));
    }

    [Description("Verilen proje kimliğine (Id) ait tüm görevleri listeler.")]
    private async Task<string> ProjeGorevleri([Description("Projenin Id değeri")] int projeId)
    {
        var liste = await gorevler.ProjeGorevleriAsync(projeId);
        if (liste.Count == 0) return "Bu projede görev yok.";
        return string.Join("\n", liste.Select(GorevSatiri));
    }

    private static string GorevSatiri(Application.Dto.GorevOzetDto g) =>
        $"[{g.Id}] {g.Baslik} | proje: {g.ProjeAdi} | durum: {g.DurumAdi} | atanan: {g.AtananAdi ?? "-"}" +
        $" | bitiş: {g.BitisTarihi:dd.MM.yyyy}{(g.GeciktiMi ? " | GECİKTİ" : "")}";
}
