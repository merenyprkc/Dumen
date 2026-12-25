using System.Net.Http.Json;
using Dumen.Application.Servisler;
using Microsoft.Extensions.Logging;

namespace Dumen.Infrastructure.Epostalar;

/// <summary>
/// E-postaları Brevo'nun HTTPS API'si ile gönderir; barındırma hizmetinin ücretsiz planında SMTP portları kapalıdır.
/// Ücretsiz planda günde 300 e-posta sınırı vardır. Anahtar gizlidir: yalnızca sunucunun ortam değişkeninde durur.
/// </summary>
public sealed class BrevoGonderici(string anahtar, string gonderen, HttpClient http, ILogger<BrevoGonderici>? log = null) : IEpostaGonderici
{
    private const string Adres = "https://api.brevo.com/v3/smtp/email";

    public bool Hazir => true;

    public async Task SifreKoduGonderAsync(string eposta, string kod, int gecerlilikDakika)
    {
        // Hesaptaki ad e-postaya yazılmaz: başkasının adresiyle kaydolan biri oraya istediği metni koyabilirdi
        var metin = $"Dümen şifreni sıfırlama kodun: {kod}\n\nKod {gecerlilikDakika} dakika geçerli. Kimseyle paylaşma.\n" +
                    "Bu isteği sen yapmadıysan bu e-postayı görmezden gelebilirsin, şifren değişmez.";
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;font-size:15px;color:#333">
            <p>Dümen şifreni sıfırlama kodun:</p>
            <p style="font-size:30px;font-weight:bold;letter-spacing:6px">{kod}</p>
            <p>Kod {gecerlilikDakika} dakika geçerli. Kimseyle paylaşma.</p>
            <p style="color:#777">Bu isteği sen yapmadıysan bu e-postayı görmezden gelebilirsin, şifren değişmez.</p>
            </div>
            """;
        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Post, Adres);
            istek.Headers.Add("api-key", anahtar);
            istek.Content = JsonContent.Create(new
            {
                sender = new { name = "Dümen", email = gonderen },
                to = new[] { new { email = eposta } },
                subject = "Dümen şifre sıfırlama kodu",
                textContent = metin,
                htmlContent = html,
            });
            using var cevap = await http.SendAsync(istek);
            if (cevap.IsSuccessStatusCode) return;
            var hata = await cevap.Content.ReadAsStringAsync();
            log?.LogError("Brevo e-postayı kabul etmedi {Kod}: {Metin}", (int)cevap.StatusCode, hata.Length > 300 ? hata[..300] : hata);
        }
        catch (Exception ex)
        {
            log?.LogError(ex, "Şifre sıfırlama e-postası gönderilemedi");
        }
    }
}

/// <summary>Sunucuya e-posta anahtarı girilmediyse kullanılır; şifre sıfırlama kapalı kalır.</summary>
public sealed class KapaliEposta : IEpostaGonderici
{
    public bool Hazir => false;
    public Task SifreKoduGonderAsync(string eposta, string kod, int gecerlilikDakika) => Task.CompletedTask;
}
