using Dumen.Domain;
using Microsoft.Extensions.Logging;

namespace Dumen.AI;

/// <summary>Asistanın kullanılıp kullanılamayacağı ve kullanılamıyorsa nedeni.</summary>
public sealed record AsistanDurumSonucu(bool Hazir, string Baslik, string Aciklama, bool AyarlarIleCozulur)
{
    public static readonly AsistanDurumSonucu Kontrol = new(false, "Bağlanılıyor...", "Yapay zekaya ulaşılıp ulaşılamadığına bakılıyor.", false);
}

/// <summary>
/// Asistanın bağlandığı yapay zekanın (Gemini ya da bu bilgisayardaki Ollama) çalışıp çalışmadığını denetler.
/// Kullanılamıyorsa panel kapanır, nedenini ve "Yeniden bağlan" düğmesini gösterir; uygulama hiçbir zaman çökmez.
/// Sohbet sırasında bağlantı koparsa <see cref="Koptu"/> ile durum yeniden "kullanılamıyor"a döner.
/// </summary>
public sealed class AsistanDurumu(IAsistanAyarDeposu depo, AsistanBaglantisi baglanti, ILogger<AsistanDurumu>? log = null)
{
    private readonly SemaphoreSlim _kilit = new(1, 1);

    /// <summary>Son denetimin sonucu. Henüz denetlenmediyse null.</summary>
    public AsistanDurumSonucu? Son { get; private set; }

    /// <summary>Durum değişti (arka plandan da gelebilir; arayüz kendi iş parçacığına geçmeli).</summary>
    public event Action<AsistanDurumSonucu>? Degisti;

    /// <summary>Son denetim "hazır" demediyse yapay zekaya istek gönderilmez (günlük özet gibi işler beklemeden yedeğe geçer).</summary>
    public bool KullanilabilirMi => Son?.Hazir == true;

    public async Task<AsistanDurumSonucu> DenetleAsync(CancellationToken ct = default)
    {
        await _kilit.WaitAsync(ct);
        try
        {
            Ayarla(AsistanDurumSonucu.Kontrol);
            var sonuc = await HesaplaAsync(ct);
            Ayarla(sonuc);
            return sonuc;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            log?.LogWarning(ex, "Asistan bağlantısı denetlenemedi");
            var sonuc = new AsistanDurumSonucu(false, "Asistana bağlanılamadı", "Beklenmeyen bir sorun oldu. Biraz sonra yeniden bağlanmayı dene.", false);
            Ayarla(sonuc);
            return sonuc;
        }
        finally
        {
            _kilit.Release();
        }
    }

    /// <summary>Sohbet sırasında yapay zekaya ulaşılamadı ya da anahtar reddedildi.</summary>
    public void Koptu(Exception ex)
    {
        var ayar = depo.Getir();
        Ayarla(ex switch
        {
            AnahtarGecersizException => AnahtarHatasi(),
            AsistanKullanilamiyorException k => new AsistanDurumSonucu(false, "Asistan şu an cevap veremiyor", k.Message, true),
            _ when ayar.Saglayici == AiSaglayiciTuru.Ollama || string.IsNullOrWhiteSpace(ayar.GeminiAnahtari) => OllamaKapali(ayar.OllamaModeli),
            _ => new AsistanDurumSonucu(false, "Yapay zekaya ulaşılamadı", "Gemini'ye ve yedek olarak bu bilgisayardaki Ollama'ya ulaşılamadı. İnternet bağlantını kontrol edip yeniden bağlan.", false),
        });
    }

    private async Task<AsistanDurumSonucu> HesaplaAsync(CancellationToken ct)
    {
        var ayar = depo.Getir();
        if (ayar.Saglayici == AiSaglayiciTuru.Gemini && !string.IsNullOrWhiteSpace(ayar.GeminiAnahtari))
        {
            var hata = await baglanti.AnahtariDeneAsync(ayar.GeminiAnahtari, ct);
            if (hata is null) return new AsistanDurumSonucu(true, "Gemini", "", false);
            if (hata.StartsWith("Anahtar", StringComparison.Ordinal)) return AnahtarHatasi();

            // Google'a ulaşılamıyorsa asistan yedek olarak bu bilgisayardaki Ollama ile çalışabilir
            if (await OllamaDurumuAsync(ayar.OllamaModeli, ct) is null)
                return new AsistanDurumSonucu(true, "Ollama (yedek)", "", false);
            return new AsistanDurumSonucu(false, "Gemini'ye ulaşılamadı", hata + " Yedek olarak kullanılan Ollama da açık değil.", false);
        }
        var ollama = await OllamaDurumuAsync(ayar.OllamaModeli, ct);
        if (ollama is null) return new AsistanDurumSonucu(true, "Ollama", "", false);
        if (ayar.Saglayici == AiSaglayiciTuru.Gemini) // Gemini seçili ama anahtar yok
            return new AsistanDurumSonucu(false, "Gemini anahtarı eklenmedi",
                "Asistanı kullanmak için Ayarlar'daki \"Yapay zeka asistanı\" bölümünden ücretsiz bir Gemini anahtarı ekle " +
                "ya da bu bilgisayardaki Ollama'yı seç.", true);
        return ollama;
    }

    /// <summary>Ollama açık ve model yüklüyse null, değilse nedeni.</summary>
    private async Task<AsistanDurumSonucu?> OllamaDurumuAsync(string model, CancellationToken ct)
    {
        var modeller = await baglanti.YukluModellerAsync(ct);
        if (modeller is null) return OllamaKapali(model);
        if (modeller.Any(m => m == model || m == model + ":latest" || m + ":latest" == model)) return null;
        return new AsistanDurumSonucu(false, $"\"{model}\" modeli yüklü değil",
            $"Ollama açık ama bu model bilgisayarında yok. Komut satırında \"ollama pull {model}\" yazarak indirebilir ya da Ayarlar'dan yüklü başka bir model seçebilirsin.", true);
    }

    private static AsistanDurumSonucu OllamaKapali(string model) => new(false, "Ollama açık değil",
        $"Asistan bu bilgisayardaki Ollama'yı ({model}) kullanıyor ama Ollama'ya ulaşılamadı. Ollama'yı açıp \"Yeniden bağlan\"a bas. " +
        "İstersen Ayarlar'dan ücretsiz Gemini'yi de seçebilirsin.", true);

    private static AsistanDurumSonucu AnahtarHatasi() => new(false, "Gemini anahtarı kabul edilmedi",
        "Ayarlar'daki \"Yapay zeka asistanı\" bölümünden anahtarı yeniden yapıştır, sonra \"Yeniden bağlan\"a bas. " +
        "Anahtarı yeni oluşturduysan bir dakika bekleyip dene.", true);

    private void Ayarla(AsistanDurumSonucu sonuc)
    {
        if (Son == sonuc) return;
        Son = sonuc;
        Degisti?.Invoke(sonuc);
    }
}
