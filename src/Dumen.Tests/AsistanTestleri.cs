using Dumen.AI;
using Dumen.Application.Dto;
using Dumen.Domain;
using Google.GenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Dumen.Tests;

/// <summary>Asistanın araçları (gerçek servislerle), onay akışı ve sağlayıcı seçimi.</summary>
public class AsistanTestleri
{
    private sealed class SahteOnay : IAsistanOnayi
    {
        public List<AsistanOnerisi> Sorulan { get; } = [];
        public Func<AsistanOnerisi, IReadOnlyList<int>> Cevap { get; set; } = o => Enumerable.Range(0, o.Satirlar.Count).ToList();
        public Func<Task>? GeriAl { get; private set; }

        public Task<IReadOnlyList<int>> SorAsync(AsistanOnerisi oneri, CancellationToken ct = default)
        {
            Sorulan.Add(oneri);
            return Task.FromResult(Cevap(oneri));
        }

        public void Uygulandi(string metin, Func<Task>? geriAl = null) => GeriAl = geriAl;
    }

    private static async Task<(TestOrtami T, SahteOnay Onay, AsistanAraclari Arac, int ProjeId)> Hazirla()
    {
        var t = await TestOrtami.HazirlaAsync();
        var id = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "WEB", Ad = "Okul sitesi" });
        var onay = new SahteOnay();
        return (t, onay, new AsistanAraclari(t.Projeler, t.Gorevler, t.Detay, t.Ekip, t.Oturum, onay), id);
    }

    [Fact]
    public async Task Gorev_onaydan_sonra_alt_gorevleriyle_eklenir_ve_geri_alinabilir()
    {
        var (t, onay, arac, proje) = await Hazirla();
        var sonuc = await arac.GorevOlustur([new YeniGorev("Sunum hazırla", "okul sitesi", Atanan: "ben", Bitis: "2030-01-15",
            Oncelik: "yüksek", AltGorevler: ["Taslak", "Prova"])]);

        sonuc.ShouldContain("1 görev eklendi");
        var g = (await t.Gorevler.ProjeGorevleriAsync(proje)).ShouldHaveSingleItem();
        g.AtananId.ShouldBe(t.Ben);
        g.BitisTarihi.ShouldBe(new DateTime(2030, 1, 15));
        g.Oncelik.ShouldBe(Oncelik.Yuksek);
        (await t.Detay.DetayGetirAsync(g.Id))!.Maddeler.Select(m => m.Metin).ShouldBe(["Taslak", "Prova"]);

        await onay.GeriAl!();
        (await t.Gorevler.ProjeGorevleriAsync(proje)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Onay_verilmezse_hicbir_sey_kaydedilmez()
    {
        var (t, onay, arac, proje) = await Hazirla();
        var id = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = proje, Baslik = "Eski ad" });
        onay.Cevap = _ => [];

        (await arac.GorevOlustur([new YeniGorev("Yeni", "WEB")])).ShouldContain("onay vermedi");
        (await arac.GorevGuncelle(id, baslik: "Yeni ad")).ShouldContain("onay vermedi");
        (await arac.AltGorevEkle(id, ["Madde"])).ShouldContain("onay vermedi");

        onay.Sorulan.Count.ShouldBe(3);
        (await t.Gorevler.ProjeGorevleriAsync(proje)).ShouldHaveSingleItem().Baslik.ShouldBe("Eski ad");
        (await t.Detay.DetayGetirAsync(id))!.Maddeler.ShouldBeEmpty();
    }

    [Fact]
    public async Task Yalniz_isaretli_gorevler_eklenir()
    {
        var (t, onay, arac, proje) = await Hazirla();
        onay.Cevap = _ => [1];
        await arac.GorevOlustur([new YeniGorev("Bir", "WEB"), new YeniGorev("İki", "WEB")]);
        onay.Sorulan[0].Secilebilir.ShouldBeTrue();
        (await t.Gorevler.ProjeGorevleriAsync(proje)).ShouldHaveSingleItem().Baslik.ShouldBe("İki");
    }

    [Fact]
    public async Task Guncelleme_verilmeyen_alanlari_korur_ve_durumu_tasir()
    {
        var (t, onay, arac, proje) = await Hazirla();
        var ayse = await t.KisiEkleAsync("ayse", "Ayşe Yılmaz");
        var id = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = proje, Baslik = "Rapor", Aciklama = "Uzun açıklama", AtananId = t.Ben });

        (await arac.GorevGuncelle(id, atanan: "ayse", durum: "tamamlandı")).ShouldContain("güncellendi");

        var d = (await t.Detay.DetayGetirAsync(id))!;
        d.Aciklama.ShouldBe("Uzun açıklama");
        d.Ozet.AtananId.ShouldBe(ayse);
        d.Ozet.KapaliMi.ShouldBeTrue();
        d.Ozet.IlerlemeYuzde.ShouldBe(100);
        onay.Sorulan.ShouldHaveSingleItem().Satirlar[0].AltMaddeler!.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Uye_yalniz_kendi_gorevinin_durumunu_degistirebilir()
    {
        var (t, onay, arac, proje) = await Hazirla();
        var ayse = await t.KisiEkleAsync("ayse", "Ayşe Yılmaz");
        var onun = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = proje, Baslik = "Onun", AtananId = ayse });
        var benim = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = proje, Baslik = "Benim gizli", AtananId = t.Ben });
        await t.GirisAsync("ayse");

        arac.Tumu().Select(a => a.Name).ShouldNotContain("GorevOlustur");
        (await arac.GorevAra(durum: "hepsi")).ShouldNotContain("Benim gizli");
        (await arac.GorevAra(proje: null, atanan: null, durum: null!, kelime: null)).ShouldNotContain("Yapılamadı");
        (await arac.GorevGuncelle(benim, durum: "Tamamlandı")).ShouldContain("Yapılamadı");
        (await arac.GorevGuncelle(onun, baslik: "Başka ad")).ShouldContain("Yapılamadı");
        onay.Sorulan.ShouldBeEmpty(); // yapılamayacak iş için onay istenmez
        (await arac.GorevGuncelle(onun, durum: "Tamamlandı")).ShouldContain("güncellendi");
    }

    [Fact]
    public async Task Bilinmeyen_proje_kisi_ve_tarih_anlasilir_hata_verir()
    {
        var (_, onay, arac, _) = await Hazirla();
        (await arac.GorevOlustur([new YeniGorev("A", "Olmayan")])).ShouldContain("Okul sitesi");
        (await arac.GorevOlustur([new YeniGorev("A", "WEB", Atanan: "Veli")])).ShouldContain("Eren Test");
        (await arac.GorevOlustur([new YeniGorev("A", "WEB", Bitis: "bir ara")])).ShouldContain("yyyy-MM-dd");
        (await arac.GorevOlustur()).ShouldContain("yeniGorevler");
        onay.Sorulan.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rapor_geciken_ve_atanmamis_gorevleri_risk_olarak_gosterir()
    {
        var (t, _, arac, proje) = await Hazirla();
        await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = proje, Baslik = "Geciken iş", BitisTarihi = DateTime.Today.AddDays(-3) });
        var rapor = await arac.ProjeRaporu();
        rapor.ShouldContain("\"Geciken iş\" 3 gün gecikti");
        rapor.ShouldContain("1 açık görev kimseye atanmamış");
    }

    [Fact]
    public async Task Baglamda_tarih_ekip_proje_ve_gorevlerim_bulunur()
    {
        var (t, _, _, proje) = await Hazirla();
        await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = proje, Baslik = "Afiş", AtananId = t.Ben });
        var metin = await new AsistanBaglami(t.Projeler, t.Gorevler, t.Ekip, t.Oturum).OlusturAsync();
        foreach (var parca in new[] { DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"), "Test ekibi", "Eren Test", "Okul sitesi", "Afiş" })
            metin.ShouldContain(parca);
    }

    // ---------- Sağlayıcı seçimi ----------

    private sealed class Depo(AiSaglayiciTuru saglayici, string? anahtar) : IAsistanAyarDeposu
    {
        public AsistanAyari Getir() => new(saglayici, anahtar, "yerel");
        public void Kaydet(AsistanAyari ayar) { }
    }

    private sealed class Sahte(string ad, List<string> iz, Exception? hata) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null, CancellationToken ct = default)
        {
            iz.Add(ad);
            return hata is null ? Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, ad))) : Task.FromException<ChatResponse>(hata);
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> m, ChatOptions? o = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            foreach (var u in (await GetResponseAsync(m, o, ct)).ToChatResponseUpdates()) yield return u;
        }

        public object? GetService(Type t, object? key = null) => null;
        public void Dispose() { }
    }

    private static (YonlendirenIstemci Istemci, List<string> Iz) Yonlendir(
        AiSaglayiciTuru saglayici, string? anahtar, Dictionary<string, Exception> hatalar)
    {
        var iz = new List<string>();
        var ayar = Options.Create(new AiAyarlari { GeminiModelleri = "g1, g2" });
        return (new YonlendirenIstemci(new Depo(saglayici, anahtar), ayar)
        {
            IstemciUret = (ad, _) => new Sahte(ad, iz, hatalar.GetValueOrDefault(ad)),
        }, iz);
    }

    private static readonly ChatMessage[] Selam = [new(ChatRole.User, "selam")];
    private static ClientError Kota() => new("Quota exceeded: GenerateRequestsPerDayPerProjectPerModel-FreeTier", 429, "RESOURCE_EXHAUSTED");

    [Fact]
    public async Task Gunluk_siniri_dolan_model_atlanir_ve_bir_daha_denenmez()
    {
        var (y, iz) = Yonlendir(AiSaglayiciTuru.Gemini, "k", new() { ["g1"] = Kota() });
        (await y.GetStreamingResponseAsync(Selam).ToChatResponseAsync()).Text.ShouldBe("g2");
        (await y.GetResponseAsync(Selam)).Text.ShouldBe("g2");
        iz.ShouldBe(["g1", "g2", "g2"]);
        y.YedektenCevaplandi.ShouldBeFalse();
    }

    [Fact]
    public async Task Gemini_tamamen_dolunca_yerel_yedek_cevaplar()
    {
        var (y, iz) = Yonlendir(AiSaglayiciTuru.Gemini, "k", new() { ["g1"] = Kota(), ["g2"] = Kota() });
        (await y.GetResponseAsync(Selam)).Text.ShouldBe("yerel");
        iz.ShouldBe(["g1", "g2", "yerel"]);
        y.YedektenCevaplandi.ShouldBeTrue();
    }

    [Fact]
    public async Task Ollama_seciliyken_internete_istek_gitmez()
    {
        var (y, iz) = Yonlendir(AiSaglayiciTuru.Ollama, "k", new() { ["yerel"] = new HttpRequestException("refused") });
        AsistanHatasi.Bul(await y.GetResponseAsync(Selam)).ShouldBeOfType<HttpRequestException>();
        iz.ShouldBe(["yerel"]);
    }

    /// <summary>Panelin gördüğü zincir: araç çağırma katmanı ve asistan. Hata hiçbir katmandan fırlamamalı.</summary>
    private static async Task<(string Metin, AsistanDurumu Durum)> PaneldenSor(YonlendirenIstemci y, AiSaglayiciTuru saglayici, string? anahtar)
    {
        var t = await TestOrtami.HazirlaAsync();
        var depo = new Depo(saglayici, anahtar);
        var durum = new AsistanDurumu(depo, new AsistanBaglantisi(Options.Create(new AiAyarlari())));
        var zincir = new ChatClientBuilder(y).UseFunctionInvocation().Build();
        var asistan = new DumenAsistanIstemcisi(zincir, new AsistanAraclari(t.Projeler, t.Gorevler, t.Detay, t.Ekip, t.Oturum, null!),
            new AsistanBaglami(t.Projeler, t.Gorevler, t.Ekip, t.Oturum), depo, Options.Create(new AiAyarlari()), null, durum);
        var metin = "";
        await foreach (var p in asistan.GetStreamingResponseAsync(Selam)) metin += p.Text;
        return (metin, durum);
    }

    [Fact]
    public async Task Ollama_kapaliyken_yazinca_hata_firlamaz_panel_uyariya_doner()
    {
        var (y, _) = Yonlendir(AiSaglayiciTuru.Ollama, null, new() { ["yerel"] = new HttpRequestException("reddedildi", new System.Net.Sockets.SocketException(10061)) });
        var (metin, durum) = await PaneldenSor(y, AiSaglayiciTuru.Ollama, null);
        metin.ShouldContain("Ollama");
        durum.Son!.Hazir.ShouldBeFalse();
        durum.Son.Baslik.ShouldBe("Ollama açık değil");
    }

    [Fact]
    public async Task Yanlis_anahtarla_yazinca_hata_firlamaz_panel_uyariya_doner()
    {
        var (y, iz) = Yonlendir(AiSaglayiciTuru.Gemini, "k", new() { ["g1"] = new ClientError("API key not valid. Please pass a valid API key.", 400, "INVALID_ARGUMENT") });
        var (metin, durum) = await PaneldenSor(y, AiSaglayiciTuru.Gemini, "k");
        metin.ShouldContain("anahtar");
        durum.Son!.Baslik.ShouldBe("Gemini anahtarı kabul edilmedi");
        iz.ShouldBe(["g1"]);
    }

    [Fact]
    public async Task Asistan_kullanilamiyorken_yazilan_mesaj_yapay_zekaya_gitmez()
    {
        var (y, iz) = Yonlendir(AiSaglayiciTuru.Ollama, null, []);
        var t = await TestOrtami.HazirlaAsync();
        var depo = new Depo(AiSaglayiciTuru.Ollama, null);
        // Ollama'nın adresi kapalı bir bağlantı noktası: denetim "açık değil" der
        var durum = new AsistanDurumu(depo, new AsistanBaglantisi(Options.Create(new AiAyarlari { Endpoint = "http://127.0.0.1:1" })));
        (await durum.DenetleAsync()).Hazir.ShouldBeFalse();
        var asistan = new DumenAsistanIstemcisi(new ChatClientBuilder(y).UseFunctionInvocation().Build(),
            new AsistanAraclari(t.Projeler, t.Gorevler, t.Detay, t.Ekip, t.Oturum, null!),
            new AsistanBaglami(t.Projeler, t.Gorevler, t.Ekip, t.Oturum), depo, Options.Create(new AiAyarlari()), null, durum);
        var metin = "";
        await foreach (var p in asistan.GetStreamingResponseAsync(Selam)) metin += p.Text;
        metin.ShouldStartWith("Ollama açık değil.");
        iz.ShouldBeEmpty();
    }

    [Fact]
    public async Task Gecersiz_anahtar_yedege_gecmeden_bildirilir()
    {
        var (y, iz) = Yonlendir(AiSaglayiciTuru.Gemini, "k", new() { ["g1"] = new ClientError("API key not valid. Please pass a valid API key.", 400, "INVALID_ARGUMENT") });
        AsistanHatasi.Bul(await y.GetResponseAsync(Selam)).ShouldBeOfType<AnahtarGecersizException>();
        iz.ShouldBe(["g1"]);
    }

    [Fact]
    public async Task Anahtar_yoksa_ve_yerel_model_kapaliysa_ayarlara_yonlendirir()
    {
        var (y, _) = Yonlendir(AiSaglayiciTuru.Gemini, null, new() { ["yerel"] = new HttpRequestException("refused") });
        AsistanHatasi.Bul(await y.GetResponseAsync(Selam)).ShouldBeOfType<AsistanKullanilamiyorException>().Message.ShouldContain("Ayarlar");
    }

    [Fact]
    public void Gecmis_kisaltilir_ve_panelin_sistem_mesaji_atilir()
    {
        var mesajlar = new List<ChatMessage> { new(ChatRole.System, "panelin mesajı") };
        for (var i = 0; i < 10; i++)
        {
            mesajlar.Add(new(ChatRole.User, "soru " + i));
            mesajlar.Add(new(ChatRole.Assistant, [new FunctionCallContent("c" + i, "GorevAra")]));
            mesajlar.Add(new(ChatRole.Tool, [new FunctionResultContent("c" + i, "uzun sonuç")]));
            mesajlar.Add(new(ChatRole.Assistant, "cevap " + i));
        }
        mesajlar.Add(new(ChatRole.User, "son soru"));

        var kisa = DumenAsistanIstemcisi.Kisalt(mesajlar);
        kisa.Count.ShouldBe(9);
        kisa[0].Text.ShouldBe("soru 6");
        kisa[^1].Text.ShouldBe("son soru");
        kisa.ShouldAllBe(m => m.Role == ChatRole.User || m.Role == ChatRole.Assistant);
    }

    [Fact]
    public void Ayar_yaziya_cevrilince_anahtar_gorunmez() =>
        new AsistanAyari(AiSaglayiciTuru.Gemini, "gizli-deger", "m").ToString().ShouldNotContain("gizli-deger");

    [Fact]
    public void Metin_olarak_yazilan_arac_cagrisi_cozulur_duz_yazi_cozulmez()
    {
        var secenek = new ChatOptions { Tools = [AIFunctionFactory.Create(() => "x", "GorevAra")] };
        var c = MetinAracCagrisi.Coz("```json\n{\"name\":\"GorevAra\",\"arguments\":{\"atanan\":\"Ayşe\"}}\n```", secenek);
        c.ShouldHaveSingleItem().ShouldBeOfType<FunctionCallContent>().Arguments!["atanan"]!.ToString().ShouldBe("Ayşe");
        MetinAracCagrisi.Coz("{\"name\":\"BilinmeyenArac\"}", secenek).ShouldBeNull();
        MetinAracCagrisi.Coz("Merhaba!", secenek).ShouldBeNull();
    }
}
