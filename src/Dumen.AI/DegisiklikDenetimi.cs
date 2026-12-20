using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace Dumen.AI;

/// <summary>
/// Küçük yerel modeller bazen aracı hiç çağırmadan "görevi ekledim" yazar. Bu denetim, söylenenle gerçekten yapılanı
/// karşılaştırır: değişiklik yapan bir araç başarıyla çalışmadıysa "yapıldı" cevabı kullanıcıya gösterilmez.
/// </summary>
internal static partial class DegisiklikDenetimi
{
    private static readonly HashSet<string> DegistirenAraclar = ["GorevOlustur", "AltGorevEkle", "GorevGuncelle"];

    public const string Uyari = "\n\n(Bunu uygun aracı çağırarak yap. Eksik bilgi varsa yalnızca onu sor.)";

    // Metinler AsistanArama.Sadelestir'den geçer: küçük harf, Türkçe işaretler yok
    [GeneratedRegex(@"\b(ekle|olustur|guncelle|degistir|ata|bol|tasi|isaretle|ayarla|kaydet|ertele|yap|al|cek|kaldir)" +
                    @"((r|er|ir|ar|ur|yebilir|yabilir|abilir|ebilir) ?(mi|mu)\w*|yelim|yalim|elim|alim|sene|sana|yin|in|iver)?\b|\b(olsun|\w+[ae]?(nsin|lsin|lsun))\b")]
    private static partial Regex Istek();

    [GeneratedRegex(@"\b(ekle|olustur|guncelle|degistir|ata|bol|tasi|isaretle|ayarla|kaydet|kaydol|ertele|planla)\w{0,4}?(dim|dum|tim|tum|di|du|ti|tu|mistir|mustur|mis|mus)\b")]
    private static partial Regex Iddia();

    /// <summary>
    /// Son mesaj bir değişiklik isteği mi? Asistanın sorusuna ("Hangi projeye?") verilen yanıt ve yapılamayan bir isteğin
    /// düzeltmesi ("Test Hesap.") de istek sayılır.
    /// </summary>
    public static bool IstekMi(IReadOnlyList<ChatMessage> mesajlar)
    {
        var i = mesajlar.ToList().FindLastIndex(m => m.Role == ChatRole.User);
        if (i < 0) return false;
        var son = AsistanArama.Sadelestir(mesajlar[i].Text);
        if (Istek().IsMatch(son)) return true;
        if (son.EndsWith('?') || i == 0 || mesajlar[i - 1].Role != ChatRole.Assistant) return false;
        return mesajlar[i - 1].Text.TrimEnd().EndsWith('?')
               || (i > 1 && Istek().IsMatch(AsistanArama.Sadelestir(mesajlar[i - 2].Text)) && !YapildiDiyorMu(mesajlar[i - 1].Text));
    }

    /// <summary>Kullanıcının son isteği; asistanın sorusuna verdiği kısa yanıtlar ("Dümen projesine") asıl istekle birleştirilir.</summary>
    public static IReadOnlyList<string> IstekMetinleri(IEnumerable<ChatMessage> mesajlar)
    {
        var sonuc = new List<string>();
        foreach (var m in mesajlar.Reverse())
        {
            if (m.Role == ChatRole.Assistant && YapildiDiyorMu(m.Text)) break;
            if (m.Role != ChatRole.User || string.IsNullOrWhiteSpace(m.Text)) continue;
            sonuc.Add(m.Text.Replace(Uyari, ""));
            if (Istek().IsMatch(AsistanArama.Sadelestir(sonuc[^1]))) break;
        }
        return sonuc;
    }

    /// <summary>
    /// İkinci deneme için mesajlar. Model geçmişteki "görev eklendi" cevaplarını taklit edip aracı atladığı için
    /// o cevaplar ve soruları çıkarılır, son isteğe aracı çağırması hatırlatılır.
    /// </summary>
    public static List<ChatMessage> YenidenDene(IReadOnlyList<ChatMessage> mesajlar)
    {
        var sonuc = new List<ChatMessage>();
        foreach (var m in mesajlar.Take(mesajlar.Count - 1))
        {
            if (m.Role != ChatRole.Assistant || !YapildiDiyorMu(m.Text)) { sonuc.Add(m); continue; }
            if (sonuc.Count > 0 && sonuc[^1].Role == ChatRole.User) sonuc.RemoveAt(sonuc.Count - 1);
        }
        sonuc.Add(new ChatMessage(ChatRole.User, mesajlar[^1].Text + Uyari));
        return sonuc;
    }

    /// <summary>Cevap bir değişikliğin yapıldığını mı söylüyor?</summary>
    public static bool YapildiDiyorMu(string cevap) =>
        Iddia().Matches(AsistanArama.Sadelestir(cevap)).Any(m => !Olumsuz().IsMatch(m.Value));

    // "ekleyemedim", "eklenmedi", "güncellenmemiş"
    [GeneratedRegex("m[ea](dim|dum|di|du|mistir|mis)$")]
    private static partial Regex Olumsuz();

    /// <summary>Model aracı çağırmak yerine onayı kendisi mi soruyor? Onay yalnızca uygulamanın penceresiyle alınır.</summary>
    public static bool OnaySoruyorMu(string cevap) => OnaySorusu().IsMatch(AsistanArama.Sadelestir(cevap));

    [GeneratedRegex(@"\bonayl(iyor mu|ar mi|ayin|ayiniz|ayabilir mi|a\b)")]
    private static partial Regex OnaySorusu();

    /// <summary>Bir cevap boyunca çalışan araçları izler.</summary>
    public sealed class Izleyici
    {
        private readonly Dictionary<string, string> _cagrilar = [];
        private string? _sonHata;

        public bool Yapildi { get; private set; }
        public bool Denendi { get; private set; }

        /// <summary>İşlem eksik ya da belirsiz bilgi yüzünden yapılamadıysa kullanıcıya sorulacak soru ("Hangi proje için: ...?").</summary>
        public string? Soru => !Yapildi && _sonHata is { } h && h.StartsWith(AsistanAraclari.Yapilamadi) && h.EndsWith('?')
            ? h[AsistanAraclari.Yapilamadi.Length..] : null;

        public void Ekle(IEnumerable<AIContent> icerikler)
        {
            foreach (var i in icerikler)
                if (i is FunctionCallContent c) _cagrilar[c.CallId] = c.Name;
                else if (i is FunctionResultContent s && _cagrilar.TryGetValue(s.CallId, out var ad) && DegistirenAraclar.Contains(ad))
                {
                    Denendi = true;
                    var sonuc = s.Result?.ToString() ?? "";
                    if (AsistanAraclari.YapildiMi(sonuc)) Yapildi = true;
                    else _sonHata = sonuc;
                }
        }

        /// <summary>Yapılmamış değişiklik yerine gösterilecek doğru cevap.</summary>
        public string DogruCevap()
        {
            if (_sonHata == AsistanAraclari.Vazgecildi) return "Onaylamadığın için bir değişiklik yapmadım.";
            const string on = AsistanAraclari.Yapilamadi;
            return "Bunu yapamadım, hiçbir değişiklik kaydedilmedi. " + (_sonHata?.StartsWith(on) == true
                ? _sonHata[on.Length..]
                : "İsteğini proje adıyla birlikte tek cümlede yazıp tekrar dene. Örnek: \"Dümen projesine yarına rapor yaz görevi ekle\".");
        }
    }
}
