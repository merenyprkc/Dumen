using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dumen.AI;
using Dumen.Domain;
using Dumen.WinForms.Formlar;
using Microsoft.Extensions.Options;

namespace Dumen.WinForms.Arayuz;

/// <summary>
/// Asistan ayarlarını %LOCALAPPDATA%\Dumen\asistan.json dosyasında saklar. Gemini anahtarı Windows hesabına bağlı
/// şifrelenir (DPAPI): dosya başka bir bilgisayara ya da kullanıcıya taşınırsa okunamaz.
/// </summary>
internal sealed class AsistanAyarDeposu(IOptions<AiAyarlari> varsayilan) : IAsistanAyarDeposu
{
    private sealed record Dosya(AiSaglayiciTuru Saglayici, string? Anahtar, string? OllamaModeli);

    private static readonly string Yol = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dumen", "asistan.json");

    private AsistanAyari? _ayar;

    public AsistanAyari Getir() => _ayar ??= Oku();

    public void Kaydet(AsistanAyari ayar)
    {
        var sifreli = string.IsNullOrWhiteSpace(ayar.GeminiAnahtari) ? null : Convert.ToBase64String(
            ProtectedData.Protect(Encoding.UTF8.GetBytes(ayar.GeminiAnahtari), null, DataProtectionScope.CurrentUser));
        Directory.CreateDirectory(Path.GetDirectoryName(Yol)!);
        File.WriteAllText(Yol, JsonSerializer.Serialize(new Dosya(ayar.Saglayici, sifreli, ayar.OllamaModeli)));
        _ayar = ayar;
    }

    private AsistanAyari Oku()
    {
        var v = varsayilan.Value;
        try
        {
            if (File.Exists(Yol) && JsonSerializer.Deserialize<Dosya>(File.ReadAllText(Yol)) is { } d)
                return new AsistanAyari(d.Saglayici, d.Anahtar is null ? null : Encoding.UTF8.GetString(
                    ProtectedData.Unprotect(Convert.FromBase64String(d.Anahtar), null, DataProtectionScope.CurrentUser)),
                    d.OllamaModeli ?? v.Model);
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or FormatException or IOException or UnauthorizedAccessException)
        {
            Serilog.Log.Warning(ex, "Asistan ayarları okunamadı, varsayılanlar kullanılıyor");
        }
        return new AsistanAyari(v.Saglayici, null, v.Model);
    }
}

/// <summary>Asistanın değişiklik önerilerini ana pencerenin üzerinde onay penceresiyle sorar.</summary>
internal sealed class AsistanOnayi : IAsistanOnayi
{
    public Task<IReadOnlyList<int>> SorAsync(AsistanOnerisi oneri, CancellationToken ct = default)
    {
        if (AnaForm.Acik is not { IsDisposed: false, IsHandleCreated: true } ana) return Task.FromResult<IReadOnlyList<int>>([]);

        // Araçlar arka planda çalışabilir; pencere arayüz iş parçacığında açılır
        var sonuc = new TaskCompletionSource<IReadOnlyList<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        ana.BeginInvoke(() =>
        {
            try
            {
                if (ct.IsCancellationRequested) { sonuc.TrySetCanceled(ct); return; }
                using var f = new AsistanOnayFormu(oneri);
                // Kullanıcı sohbette "durdur" derse pencere de kapanır
                using var iptal = ct.Register(() => { if (f.IsHandleCreated) f.BeginInvoke(f.Close); });
                sonuc.TrySetResult(f.ShowDialog(ana) == DialogResult.OK && !ct.IsCancellationRequested ? f.Secilenler : []);
            }
            catch (Exception ex) { sonuc.TrySetException(ex); }
        });
        return sonuc.Task;
    }

    public void Uygulandi(string metin, Func<Task>? geriAl = null)
    {
        if (AnaForm.Acik is { IsDisposed: false, IsHandleCreated: true } ana)
            ana.BeginInvoke(() => ana.AsistanDegistirdi(metin, geriAl));
    }
}
