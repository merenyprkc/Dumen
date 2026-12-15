using Dumen.AI;
using Dumen.Application.Servisler;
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

    private sealed class BosProje : IProjeServisi
    {
        public Task<IReadOnlyList<Application.Dto.ProjeOzetDto>> ListeleAsync(bool a = false, CancellationToken c = default) => throw new NotImplementedException();
        public Task<Application.Dto.ProjeDetayDto?> GetirAsync(int id, CancellationToken c = default) => throw new NotImplementedException();
        public Task<int> KaydetAsync(Application.Dto.ProjeKaydetDto d, CancellationToken c = default) => throw new NotImplementedException();
        public Task ArsivleAsync(int id, bool a, CancellationToken c = default) => throw new NotImplementedException();
        public Task<Application.Dto.ProjeSecenekleri> SecenekleriGetirAsync(CancellationToken c = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Application.Dto.ProjeUyeDto>> UyeleriGetirAsync(int p, CancellationToken c = default) => throw new NotImplementedException();
    }

    private sealed class BosGorev : IGorevServisi
    {
        public Task<IReadOnlyList<Application.Dto.GorevOzetDto>> ProjeGorevleriAsync(int p, CancellationToken c = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Application.Dto.GorevOzetDto>> BanaAtananlarAsync(bool s = true, CancellationToken c = default) => throw new NotImplementedException();
        public Task<Application.Dto.GorevOzetDto?> GetirAsync(int id, CancellationToken c = default) => throw new NotImplementedException();
        public Task<int> KaydetAsync(Application.Dto.GorevKaydetDto d, CancellationToken c = default) => throw new NotImplementedException();
        public Task SilAsync(int id, CancellationToken c = default) => throw new NotImplementedException();
    }

    private static DumenAsistanIstemcisi Olustur(Exception hata) =>
        new(new HataVerenIstemci(hata), new AsistanAraclari(new BosProje(), new BosGorev()), "sistem",
            Options.Create(new AiAyarlari { Model = "llama3" }));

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
