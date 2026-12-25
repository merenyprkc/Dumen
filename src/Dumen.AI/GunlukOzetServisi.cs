using Dumen.Application.Dto;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dumen.AI;

/// <summary>
/// Ana paneldeki "günlük özet" cümlesini yapay zekaya yazdırır. Yapay zeka kapalıysa, yanıt vermezse
/// ya da zaman aşımına uğrarsa kuralla yazılmış kısa özet döner; panel hiçbir zaman beklemez veya hata göstermez.
/// </summary>
public sealed class GunlukOzetServisi(
    IChatClient istemci, IOptions<AiAyarlari> ayarlar, ILogger<GunlukOzetServisi>? log = null, AsistanDurumu? durum = null)
{
    private static readonly TimeSpan ZamanAsimi = TimeSpan.FromSeconds(25);

    /// <summary>Son özet: bilgiler değişmediyse pano her açıldığında yeniden istek gönderilmez.</summary>
    private static (string Veri, string Metin)? _son;

    public async Task<(string Metin, bool YapayZekaMi)> OlusturAsync(PanelDto panel, CancellationToken ct = default)
    {
        var yedek = (panel.KisaOzet(), false);
        if (!ayarlar.Value.Etkin || panel.Kartlar.AcikGorev == 0) return yedek;
        // Asistan kullanılamıyorsa (Ollama kapalı, anahtar hatalı) istek hiç gönderilmez, beklemeden kısa özet gösterilir
        if (durum is not null && (durum.Son ?? await durum.DenetleAsync(ct)).Hazir == false) return yedek;

        var veri = VeriMetni(panel);
        if (_son is { } son && son.Veri == veri) return (son.Metin, true);

        try
        {
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(ct);
            sure.CancelAfter(ZamanAsimi);

            var cevap = await istemci.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System,
                    "Sen Dümen proje yönetim uygulamasının asistanısın. Kullanıcıya Türkçe, en fazla iki kısa cümleyle " +
                    "günlük durum özeti yaz. Yalnızca verilen bilgileri kullan, sayı veya görev uydurma. Selamlama ve liste yazma."),
                new ChatMessage(ChatRole.User, veri),
            ], new ChatOptions { Temperature = 0.2f, MaxOutputTokens = 300, AdditionalProperties = new() { [YonlendirenIstemci.HafifIs] = true } }, sure.Token);

            if (AsistanHatasi.Bul(cevap) is { } hata)
            {
                log?.LogWarning(hata, "Günlük özet yapay zekadan alınamadı, kural tabanlı özet kullanılıyor");
                durum?.Koptu(hata);
                return yedek;
            }
            var metin = cevap.Text?.Trim();
            if (string.IsNullOrWhiteSpace(metin)) return yedek;
            _son = (veri, metin);
            return (metin, true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log?.LogWarning(ex, "Günlük özet yapay zekadan alınamadı, kural tabanlı özet kullanılıyor");
            return yedek;
        }
    }

    private static string VeriMetni(PanelDto p)
    {
        var k = p.Kartlar;
        var satirlar = new List<string>
        {
            $"Kullanıcı: {p.AdSoyad}, bugün: {DateTime.Today:dd.MM.yyyy}",
            $"Açık görev: {k.AcikGorev}, geciken: {k.GecikenGorev}, bu hafta biten: {k.BuHaftaBiten}, aktif proje: {k.AktifProje}",
        };
        satirlar.AddRange(p.Gorevler.Take(5).Select(g =>
            $"- {g.Baslik} ({g.ProjeAdi}), bitiş: {g.BitisTarihi:dd.MM.yyyy}{(g.GeciktiMi ? ", GECİKTİ" : "")}"));
        satirlar.AddRange(p.YaklasanTarihler.Take(3).Select(t => $"- Yaklaşan: {t.Baslik} ({t.Tarih:dd.MM.yyyy})"));
        return string.Join('\n', satirlar);
    }
}
