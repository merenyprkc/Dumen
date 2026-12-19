using System.Globalization;
using System.Text;
using Dumen.Application.Dto;
using Dumen.Domain;

namespace Dumen.AI;

/// <summary>Kayıtların modele verilen kısa yazılı hali.</summary>
internal static class AsistanMetni
{
    public static string Tarih(DateTime? t) => t is { } x ? x.ToString(x.Year == DateTime.Today.Year ? "d MMMM dddd" : "d MMMM yyyy dddd", AsistanBaglami.Tr) : "yok";

    public static string Durum(ProjeDurumu d) => d switch
    {
        ProjeDurumu.Planlaniyor => "planlanıyor",
        ProjeDurumu.Devam => "devam ediyor",
        ProjeDurumu.Beklemede => "beklemede",
        ProjeDurumu.Tamamlandi => "tamamlandı",
        _ => "iptal edildi",
    };

    public static string Oncelik(Oncelik o) => o switch
    {
        Domain.Oncelik.Dusuk => "Düşük",
        Domain.Oncelik.Yuksek => "Yüksek",
        Domain.Oncelik.Acil => "Acil",
        _ => "Normal",
    };

    public static bool ProjeGeciktiMi(ProjeOzetDto p) =>
        p.Durum is not (ProjeDurumu.Tamamlandi or ProjeDurumu.IptalEdildi) && p.BitisTarihi?.Date < DateTime.Today;

    public static string Gorev(GorevOzetDto g, bool atanan = true) =>
        $"- {g.Baslik} (no {g.Id}), {g.ProjeAdi}, {g.DurumAdi ?? "durumsuz"}" + (atanan ? $", atanan {g.AtananAdi ?? "kimse"}" : "") +
        (g.Oncelik == Domain.Oncelik.Normal ? "" : $", {Oncelik(g.Oncelik)} öncelik") +
        (g.BitisTarihi is null ? ", tarihsiz" : $", bitiş {Tarih(g.BitisTarihi)}") +
        (g.GeciktiMi ? $", {(DateTime.Today - g.BitisTarihi!.Value.Date).Days} GÜN GECİKTİ" : "");
}

/// <summary>Adları büyük/küçük harfe ve Türkçe karakterlere takılmadan eşleştirir ("ayse" → "Ayşe Yılmaz").</summary>
internal static class AsistanArama
{
    public static string Sadelestir(string s) => new(s.Trim().ToLower(AsistanBaglami.Tr)
        .Replace('ı', 'i').Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());

    public static bool Esit(string a, string b) => Sadelestir(a) == Sadelestir(b);
    public static bool Icerir(string metin, string parca) => Sadelestir(metin).Contains(Sadelestir(parca));

    /// <summary>Önce tam eşleşme, yoksa içinde geçen. Birden fazla kayıt uyuyorsa null (yanlış kayıt seçilmesin).</summary>
    public static T? Bul<T>(IReadOnlyList<T> liste, Func<T, string> ad, string aranan) where T : class
    {
        if (string.IsNullOrWhiteSpace(aranan)) return null;
        var tam = liste.Where(x => Esit(ad(x), aranan)).ToList();
        if (tam.Count > 0) return tam.Count == 1 ? tam[0] : null;
        var parca = liste.Where(x => Icerir(ad(x), aranan)).ToList();
        return parca.Count == 1 ? parca[0] : null;
    }
}

/// <summary>Proje sayılarını ve risk işaretlerini hesaplar. Hesabı model değil kod yapar; model yalnızca anlatır.</summary>
internal static class AsistanRaporu
{
    public static string Yaz(ProjeOzetDto p, IReadOnlyList<GorevOzetDto> gorevler, IReadOnlyList<KilometretasiDto> taslar)
    {
        var bugun = DateTime.Today;
        var acik = gorevler.Where(g => !g.KapaliMi).ToList();
        var s = new StringBuilder();
        s.AppendLine($"PROJE: {p.Ad} | {AsistanMetni.Durum(p.Durum)} | {gorevler.Count - acik.Count}/{gorevler.Count} görev bitti | " +
                     $"başlangıç: {AsistanMetni.Tarih(p.BaslangicTarihi)} | bitiş: {AsistanMetni.Tarih(p.BitisTarihi)}");
        s.AppendLine("Durumlara göre: " + (gorevler.Count == 0 ? "görev yok" :
            string.Join(", ", gorevler.GroupBy(g => g.DurumAdi ?? "durumsuz").Select(g => $"{g.Key} {g.Count()}"))));
        if (acik.Count > 0)
            s.AppendLine("Açık iş yükü: " + string.Join(", ", acik.GroupBy(g => g.AtananAdi ?? "atanmamış")
                .OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()} (geciken {g.Count(x => x.GeciktiMi)})")));
        foreach (var t in taslar.Where(t => !t.TamamlandiMi))
            s.AppendLine($"Kilometre taşı: {t.Ad}, {AsistanMetni.Tarih(t.Tarih)}{(t.Tarih.Date < bugun ? ", GECİKTİ" : "")}");

        var riskler = Riskler(p, gorevler, acik, bugun);
        s.AppendLine(riskler.Count == 0 ? "Riskler: belirgin bir risk yok." : "Riskler:");
        foreach (var r in riskler) s.AppendLine("- " + r);
        return s.ToString();
    }

    private static List<string> Riskler(ProjeOzetDto p, IReadOnlyList<GorevOzetDto> hepsi, List<GorevOzetDto> acik, DateTime bugun)
    {
        var r = new List<string>();
        var tamam = hepsi.Count == 0 ? 0 : (hepsi.Count - acik.Count) * 100 / hepsi.Count;
        if (AsistanMetni.ProjeGeciktiMi(p) && acik.Count > 0)
            r.Add($"Projenin bitiş tarihi {(bugun - p.BitisTarihi!.Value.Date).Days} gün önce geçti, {acik.Count} görev hâlâ açık.");
        else if (p is { BaslangicTarihi: { } bas, BitisTarihi: { } bit } && bit.Date > bas.Date && bugun > bas.Date && acik.Count > 0)
        {
            var gecen = (int)((bugun - bas.Date).TotalDays * 100 / (bit.Date - bas.Date).TotalDays);
            if (gecen - tamam >= 20) r.Add($"Sürenin yüzde {gecen} kadarı geçti ama görevlerin yalnızca yüzde {tamam} kadarı bitti.");
        }

        r.AddRange(acik.Where(g => g.GeciktiMi).OrderBy(g => g.BitisTarihi).Take(10)
            .Select(g => $"\"{g.Baslik}\" {(bugun - g.BitisTarihi!.Value.Date).Days} gün gecikti, atanan: {g.AtananAdi ?? "kimse"}."));
        r.AddRange(acik.Where(g => g.BitisTarihi is { } t && t.Date >= bugun && t.Date <= bugun.AddDays(3) && g.IlerlemeYuzde < 50).Take(10)
            .Select(g => $"\"{g.Baslik}\" {AsistanMetni.Tarih(g.BitisTarihi)} günü bitmeli, durumu {g.DurumAdi ?? "belirsiz"}, atanan: {g.AtananAdi ?? "kimse"}."));
        if (p.BitisTarihi is { } son)
            r.AddRange(acik.Where(g => g.BitisTarihi?.Date > son.Date).Take(5)
                .Select(g => $"\"{g.Baslik}\" görevinin son tarihi projenin bitişinden sonra."));
        if (acik.Count(g => g.AtananId is null) is > 0 and var sahipsiz) r.Add($"{sahipsiz} açık görev kimseye atanmamış.");
        if (acik.Count(g => g.BitisTarihi is null) is > 0 and var tarihsiz) r.Add($"{tarihsiz} açık görevin son tarihi yok.");

        var kisiler = acik.Where(g => g.AtananId is not null).GroupBy(g => g.AtananAdi).OrderByDescending(g => g.Count()).ToList();
        if (kisiler.Count > 1 && kisiler[0].Count() >= 5 && kisiler[0].Count() * 2 > acik.Count)
            r.Add($"Açık işlerin yarısından fazlası {kisiler[0].Key} üzerinde ({kisiler[0].Count()}/{acik.Count}).");
        return r;
    }
}
