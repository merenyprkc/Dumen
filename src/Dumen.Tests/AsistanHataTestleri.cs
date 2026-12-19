using Dumen.AI;
using Dumen.Domain;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Dumen.Tests;

public class AsistanHataTestleri
{
    private sealed class HataVerenIstemci(Exception hata) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null, CancellationToken ct = default)
            => throw hata;

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null, CancellationToken ct = default)
            => throw hata;

        public object? GetService(Type t, object? key = null) => null;
        public void Dispose() { }
    }

    private sealed class Depo : IAsistanAyarDeposu
    {
        public AsistanAyari Getir() => new(AiSaglayiciTuru.Ollama, null, "llama3");
        public void Kaydet(AsistanAyari ayar) { }
    }

    private static DumenAsistanIstemcisi Olustur(Exception hata)
    {
        var t = TestOrtami.HazirlaAsync().GetAwaiter().GetResult();
        return new(new HataVerenIstemci(hata), new AsistanAraclari(t.Projeler, t.Gorevler, t.Detay, t.Ekip, t.Oturum, null!),
            new AsistanBaglami(t.Projeler, t.Gorevler, t.Ekip, t.Oturum), new Depo(), Options.Create(new AiAyarlari()));
    }

    [Fact]
    public async Task Baglanti_hatasinda_anlasilir_mesaj_doner()
    {
        var istemci = Olustur(new HttpRequestException("Connection refused"));
        var cevap = await istemci.GetResponseAsync([new ChatMessage(ChatRole.User, "merhaba")]);
        cevap.Text.ShouldContain("Ollama");
    }

    [Fact]
    public async Task Arac_desteklemeyen_modelde_model_adini_ve_cozumu_soyler()
    {
        var istemci = Olustur(new InvalidOperationException("llama3:latest does not support tools"));
        var cevap = await istemci.GetResponseAsync([new ChatMessage(ChatRole.User, "merhaba")]);
        cevap.Text.ShouldContain("llama3");
        cevap.Text.ShouldContain("araç");
    }

    [Fact]
    public async Task Akis_modunda_da_hata_mesaji_gelir()
    {
        var istemci = Olustur(new HttpRequestException("refused"));
        var parcalar = new List<ChatResponseUpdate>();
        await foreach (var p in istemci.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "merhaba")]))
            parcalar.Add(p);
        string.Concat(parcalar.Select(p => p.Text)).ShouldContain("Ollama");
    }
}
