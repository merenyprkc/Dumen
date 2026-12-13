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
    IChatClient istemci, IOptions<AiAyarlari> ayarlar, ILogger<GunlukOzetServisi>? log = null)
{
    private static readonly TimeSpan ZamanAsimi = TimeSpan.FromSeconds(25);

    public async Task<(string Metin, bool YapayZekaMi)> OlusturAsync(PanelDto panel, CancellationToken ct = default)
    {
        var yedek = (panel.KisaOzet(), false);
        if (!ayarlar.Value.Etkin || panel.Kartlar.AcikGorev == 0) return yedek;

        try
        {
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(ct);
            sure.CancelAfter(ZamanAsimi);

            var cevap = await istemci.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System,
                    "Sen Dümen proje yönetim uygulamasının asistanısın. Kullanıcıya Türkçe, en fazla iki kısa cümleyle " +
                    "günlük durum özeti yaz. Yalnızca verilen bilgileri kullan, sayı veya görev uydurma. Selamlama ve liste yazma."),
                new ChatMessage(ChatRole.User, VeriMetni(panel)),
            ], new ChatOptions { Temperature = 0.2f }, sure.Token);

            var metin = cevap.Text?.Trim();
            return string.IsNullOrWhiteSpace(metin) ? yedek : (metin, true);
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
            $"Kullanıcı: {p.AdSoyad}",
            $"Açık görev: {k.AcikGorev}, geciken: {k.GecikenGorev}, bu hafta biten: {k.BuHaftaBiten}, aktif proje: {k.AktifProje}",
        };
        satirlar.AddRange(p.Gorevler.Take(5).Select(g =>
            $"- {g.Baslik} ({g.ProjeAdi}), bitiş: {g.BitisTarihi:dd.MM.yyyy}{(g.GeciktiMi ? ", GECİKTİ" : "")}"));
        satirlar.AddRange(p.YaklasanTarihler.Take(3).Select(t => $"- Yaklaşan: {t.Baslik} ({t.Tarih:dd.MM.yyyy})"));
        return string.Join('\n', satirlar);
    }
}
