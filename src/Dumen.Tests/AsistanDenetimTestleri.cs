using System.Runtime.CompilerServices;
using Dumen.AI;
using Dumen.Application.Dto;
using Dumen.Domain;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Dumen.Tests;

/// <summary>Asistan yapmadığı bir değişikliği yapılmış gibi anlatamaz; tarihleri kod hesaplar.</summary>
public class AsistanDenetimTestleri
{
    /// <summary>Sırayla verilen cevapları döner; cevap bir araç çağrısı da olabilir.</summary>
    private sealed class Senaryo(params AIContent[] cevaplar) : IChatClient
    {
        public List<List<ChatMessage>> Istekler { get; } = [];

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            Istekler.Add(m.ToList());
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, [cevaplar[Istekler.Count - 1]]);
        }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null, CancellationToken ct = default) =>
            throw new NotSupportedException();
        public object? GetService(Type t, object? key = null) => null;
        public void Dispose() { }
    }

    private sealed class Depo : IAsistanAyarDeposu
    {
        public AsistanAyari Getir() => new(AiSaglayiciTuru.Ollama, null, "m");
        public void Kaydet(AsistanAyari ayar) { }
    }

    private sealed class Onay(bool kabul) : IAsistanOnayi
    {
        public int Sorulan { get; private set; }
        public Task<IReadOnlyList<int>> SorAsync(AsistanOnerisi o, CancellationToken ct = default)
        {
            Sorulan++;
            return Task.FromResult<IReadOnlyList<int>>(kabul ? [0] : []);
        }
        public void Uygulandi(string metin, Func<Task>? geriAl = null) { }
    }

    private static FunctionCallContent Ekle(string ad, string proje = "Dümen") => new("c" + ad, "GorevOlustur",
        new Dictionary<string, object?> { ["yeniGorevler"] = new[] { new YeniGorev(ad, proje, Bitis: "2 gün sonra") } });

    private static async Task<(string Cevap, int Gorev, Onay Onay, Senaryo Model)> SorAsync(string soru, bool kabul, params AIContent[] cevaplar)
    {
        var t = await TestOrtami.HazirlaAsync();
        var proje = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "D", Ad = "Dümen" });
        var (onay, model) = (new Onay(kabul), new Senaryo(cevaplar));
        var istemci = new DumenAsistanIstemcisi(new ChatClientBuilder(model).UseFunctionInvocation().Build(),
            new AsistanAraclari(t.Projeler, t.Gorevler, t.Detay, t.Ekip, t.Oturum, onay),
            new AsistanBaglami(t.Projeler, t.Gorevler, t.Ekip, t.Oturum), new Depo(), Options.Create(new AiAyarlari()));
        var cevap = await istemci.GetResponseAsync([
            new(ChatRole.User, "Dümen projesine rapor görevi ekle"), new(ChatRole.Assistant, "Görev başarıyla eklendi."), new(ChatRole.User, soru)]);
        return (cevap.Text, (await t.Gorevler.ProjeGorevleriAsync(proje)).Count, onay, model);
    }

    [Fact]
    public async Task Arac_cagirmadan_ekledim_derse_uyarilir_ve_gorev_gercekten_eklenir()
    {
        var s = await SorAsync("test6 diye görev ekle", true, new TextContent("\"test6\" görevini ekledim."), Ekle("test6"), new TextContent("Görev eklendi."));
        s.Gorev.ShouldBe(1);
        s.Onay.Sorulan.ShouldBe(1);
        s.Cevap.ShouldBe("Görev eklendi.");
        // İkinci denemede taklit edilen eski "eklendi" cevabı yoktur
        s.Model.Istekler[1].Select(m => m.Role).ShouldBe([ChatRole.System, ChatRole.User]);
        s.Model.Istekler[1][^1].Text.ShouldBe("test6 diye görev ekle" + DegisiklikDenetimi.Uyari);
    }

    [Fact]
    public async Task Uyariya_ragmen_yapmazsa_kullaniciya_dogrusu_soylenir()
    {
        var s = await SorAsync("test6 diye görev ekle", true, new TextContent("Ekledim."), new TextContent("Görev başarıyla eklenmiştir."));
        s.Gorev.ShouldBe(0);
        s.Cevap.ShouldStartWith("Bunu yapamadım, hiçbir değişiklik kaydedilmedi.");
    }

    [Fact]
    public async Task Onay_verilmezse_ya_da_proje_yoksa_eklendi_denmez()
    {
        (await SorAsync("test6 ekle", false, Ekle("test6"), new TextContent("Görev eklendi."))).Cevap.ShouldBe("Onaylamadığın için bir değişiklik yapmadım.");
        var s = await SorAsync("test6 ekle", true, Ekle("test6", "Olmayan"), new TextContent("Görev eklendi."));
        s.Gorev.ShouldBe(0);
        s.Cevap.ShouldContain("\"Olmayan\" adıyla tek bir proje bulamadım");
    }

    [Fact]
    public async Task Soru_sorulan_ve_bilgi_veren_cevaplara_dokunulmaz()
    {
        (await SorAsync("bir görev ekle", true, new TextContent("Hangi projeye ekleyeyim?"))).Cevap.ShouldBe("Hangi projeye ekleyeyim?");
        (await SorAsync("bu hafta hangi görevler eklendi?", true, new TextContent("Rapor görevi eklendi."))).Cevap.ShouldBe("Rapor görevi eklendi.");
    }

    [Theory]
    [InlineData("test6 görev ekle", true)]
    [InlineData("Bana bir görev ekler misin?", true)]
    [InlineData("bitişini 4 ocak yap", true)]
    [InlineData("önceliği yüksek olsun", true)]
    [InlineData("Raporu Ali'ye atayabilir misin", true)]
    [InlineData("Hangi görevlerim gecikti?", false)]
    [InlineData("Projeyi özetle", false)]
    [InlineData("az önce ne ekledin?", false)]
    public void Degisiklik_istegi_taninir(string mesaj, bool beklenen) =>
        DegisiklikDenetimi.IstekMi([new(ChatRole.User, mesaj)]).ShouldBe(beklenen);

    [Theory]
    [InlineData("\"test6 görev\" isimli görevi ekledim.", true)]
    [InlineData("Görev başarıyla eklenmiştir.", true)]
    [InlineData("Görevi Ali'ye atadım.", true)]
    [InlineData("Son tarih güncellendi.", true)]
    [InlineData("Hangi projeye ekleyeyim?", false)]
    [InlineData("Bunun için yetkin yok.", false)]
    [InlineData("Görevi ekleyemedim.", false)]
    [InlineData("Görev eklenmedi.", false)]
    public void Yapildi_iddiasi_taninir(string cevap, bool beklenen) => DegisiklikDenetimi.YapildiDiyorMu(cevap).ShouldBe(beklenen);

    [Fact]
    public void Yapilamayan_istegin_duzeltmesi_de_istek_sayilir()
    {
        ChatMessage[] konusma(string cevap) => [new(ChatRole.User, "Test Hesabı için görev ekle"), new(ChatRole.Assistant, cevap), new(ChatRole.User, "Test Hesap.")];
        DegisiklikDenetimi.IstekMi(konusma("Bu adda bir üye bulunamadı.")).ShouldBeTrue();
        DegisiklikDenetimi.IstekMi(konusma("Görevi ekledim.")).ShouldBeFalse();
    }

    // Ekipte birbirine benzeyen iki hesap var
    [Theory]
    [InlineData("Test Hesap", "Test Hesap")]
    [InlineData("Test Hesabı", "Test Hesap")]
    [InlineData("test hesabına", "Test Hesap")]
    [InlineData("Test Hesap'a", "Test Hesap")]
    [InlineData("Tst Hesap", "Test Hesap")]
    [InlineData("Test2 Hesap", "Test2 Hesabı")]
    [InlineData("Test2", "Test2 Hesabı")]
    [InlineData("Ayşe'ye", "Ayşe Yılmaz")]
    [InlineData("Ayseye", "Ayşe Yılmaz")]
    [InlineData("Yılmaz'ın", "Ayşe Yılmaz")]
    [InlineData("Test", null)]
    [InlineData("Hesap", "Test Hesap")]
    [InlineData("Test3 Hesap", null)]
    [InlineData("Mehmet", null)]
    public void Isim_ek_ve_yazim_farkina_ragmen_bulunur(string aranan, string? beklenen) =>
        AsistanArama.Bul(["Test Hesap", "Test2 Hesabı", "Ayşe Yılmaz", "Ahmet Kaya"], x => x, aranan).ShouldBe(beklenen);

    [Theory]
    [InlineData("Test Hesabı için Test6 görev isimli bir görev ekle", "Test6 görev", "Test Hesap")]
    [InlineData("Test Hesap.", "Test6", "Test Hesap")]
    [InlineData("Test Hesabına Test6 diye görev ekle", "Test6", "Test Hesap")]
    [InlineData("Ayşe'ye Dümen projesinde bir görev ekle", "Test6", "Ayşe Yılmaz")]
    [InlineData("Ayşe Yılmaz için rapor görevi ekle", "Rapor", "Ayşe Yılmaz")]
    [InlineData("Ayşe'ye mail at diye görev ekle", "Ayşe'ye mail at", null)]
    [InlineData("Ayşe ile toplantı görevi ekle", "Toplantı", null)]
    [InlineData("Ayşe'nin projesine görev ekle", "Rapor", null)]
    [InlineData("Dümen projesine", "Test6", null)]
    [InlineData("Sunum için görev ekle", "Sunum", null)]
    public void Gorevin_kime_verildigi_cumleden_bulunur(string istek, string gorevAdi, string? beklenen) =>
        AsistanArama.KimeBul(["Test Hesap", "Ayşe Yılmaz", "Ahmet Kaya"], x => x, istek, gorevAdi).ShouldBe(beklenen);

    [Fact]
    public void Soruya_verilen_yanit_asil_istekle_birlikte_okunur()
    {
        ChatMessage[] m = [new(ChatRole.User, "Ayşe için A ekle"), new(ChatRole.Assistant, "A eklendi."),
            new(ChatRole.User, "Ali için B ekle"), new(ChatRole.Assistant, "Hangi proje için: X ya da Y?"), new(ChatRole.User, "X projesine")];
        DegisiklikDenetimi.IstekMetinleri(m).ShouldBe(["X projesine", "Ali için B ekle"]);
    }

    [Theory]
    [InlineData("Onaylıyor musunuz?", true)]
    [InlineData("Lütfen onaylayın:", true)]
    [InlineData("Hangi projeye ekleyeyim?", false)]
    public void Modelin_kendi_onay_sorusu_taninir(string cevap, bool soruyor) => DegisiklikDenetimi.OnaySoruyorMu(cevap).ShouldBe(soruyor);

    [Fact]
    public void Bos_deger_hata_vermez()
    {
        AsistanArama.Sadelestir(null).ShouldBe("");
        AsistanArama.Esit(null, "Dumen").ShouldBeFalse();
        AsistanArama.Icerir("Dumen", null).ShouldBeTrue();
        AsistanArama.Bul(["Dumen", null!], x => x, "dumen").ShouldBe("Dumen");
        DegisiklikDenetimi.YapildiDiyorMu(null!).ShouldBeFalse();
    }

    [Theory]
    [InlineData("Dumen projesi", "Dumen")]
    [InlineData("Dümen Projesine", "Dumen")]
    [InlineData("Okul sitesinde", "Okul sitesi")]
    public void Proje_adi_ekli_yazilinca_da_bulunur(string aranan, string beklenen) =>
        AsistanArama.Bul(["Dumen", "Okul sitesi", "Mobil uygulama"], x => x, aranan).ShouldBe(beklenen);

    private static readonly ChatOptions Araclar = new() { Tools = [AIFunctionFactory.Create((string x) => x, "GorevOlustur")] };

    [Theory] // İlki Eren'in ekranında görünen metin: listenin "]" işareti eksik
    [InlineData("{\"name\": \"GorevOlustur\", \"arguments\": {\"yeniGorevler\": [{\"baslik\": \"Test6\", \"proje\": \"Dumen\", \"bitis\": \"31 Ocak\"}}}")]
    [InlineData("{\"name\": \"GorevOlustur\", \"arguments\": {\"yeniGorevler\": [{\"baslik\": \"Test6\"}]")]
    [InlineData("{\"name\": \"GorevOlustur\", \"arguments\": {\"yeniGorevler\": [{\"baslik\": \"Test6\"}]}}}}")]
    [InlineData("```json\n{\"name\": \"GorevOlustur\", \"arguments\": {\"yeniGorevler\": [{\"baslik\": \"Test6\"}]}}\n```\nGörevi ekledim.")]
    [InlineData("{\"type\":\"function\",\"function\":{\"name\": \"GorevOlustur\", \"arguments\": \"{\\\"yeniGorevler\\\": [{\\\"baslik\\\": \\\"Test6\\\"}]}\"}}")]
    public void Bozuk_yazilmis_arac_cagrisi_da_cozulur(string metin)
    {
        var c = MetinAracCagrisi.Coz(metin, Araclar).ShouldHaveSingleItem().ShouldBeOfType<FunctionCallContent>();
        c.Arguments!["yeniGorevler"].ShouldBeOfType<System.Text.Json.JsonElement>()[0].GetProperty("baslik").GetString().ShouldBe("Test6");
    }

    private sealed class Akis(params string[] parcalar) : IChatClient
    {
        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.Yield();
            foreach (var p in parcalar) yield return new ChatResponseUpdate(ChatRole.Assistant, p);
        }
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null, CancellationToken ct = default) => throw new NotSupportedException();
        public object? GetService(Type t, object? key = null) => null;
        public void Dispose() { }
    }

    private static Task<ChatResponse> AkisSonucu(params string[] parcalar) => new MetinAracCagrisi(new Akis(parcalar)).GetResponseAsync([], Araclar);

    [Fact]
    public async Task Yazidan_sonra_gelen_cagri_calisir_ve_ham_json_hic_gosterilmez()
    {
        var c = await AkisSonucu("Tabii, ", "ekliyorum:\n", "{\"na", "me\": \"GorevOlustur\", \"arguments\": {}}");
        c.Text.ShouldBe("Tabii, ekliyorum:\n");
        c.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().Count().ShouldBe(1);

        var bozuk = await AkisSonucu("{\"name\": \"GorevOlustur\", \"arguments\": {\"a\" \"b\"}}");
        bozuk.Text.ShouldStartWith("İsteğini tam anlayamadım");
        bozuk.Text.ShouldNotContain("{");

        (await AkisSonucu("Sonuç ", "5 < 7 ve `kod`", " tamam.")).Text.ShouldBe("Sonuç 5 < 7 ve `kod` tamam.");
    }

    [Theory] // Bugün: 20 Aralık 2026 Pazar
    [InlineData("2 gün sonra", "2026-12-22")]
    [InlineData("iki gün sonra", "2026-12-22")]
    [InlineData("yarın", "2026-12-21")]
    [InlineData("4 ocak", "2027-01-04")]
    [InlineData("4 Ocak'ta", "2027-01-04")]
    [InlineData("31 ocak'ta", "2027-01-31")]
    [InlineData("4 Ocak 2027 Pazartesi", "2027-01-04")]
    [InlineData("25 aralık", "2026-12-25")]
    [InlineData("20 Aralık", "2026-12-20")]
    [InlineData("cuma", "2026-12-25")]
    [InlineData("Cumaya", "2026-12-25")]
    [InlineData("pazar günü", "2026-12-27")]
    [InlineData("haftaya", "2026-12-27")]
    [InlineData("1 ay sonra", "2027-01-20")]
    [InlineData("2027-01-04", "2027-01-04")]
    [InlineData("04.01.2027", "2027-01-04")]
    public void Tarih_ifadeleri_dogru_hesaplanir(string metin, string beklenen) =>
        AsistanTarihi.Oku(metin, new DateTime(2026, 12, 20)).ToString("yyyy-MM-dd").ShouldBe(beklenen);

    [Theory]
    [InlineData("bir ara")]
    [InlineData("31 şubat")]
    [InlineData("2023-10-05")]
    public void Anlasilmayan_ya_da_uydurma_tarih_reddedilir(string metin) =>
        Should.Throw<ArgumentException>(() => AsistanTarihi.Oku(metin, new DateTime(2026, 12, 20)));
}
