using System.Net;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Infrastructure.Dosyalar;
using Dumen.Infrastructure.Servisler;
using SkiaSharp;

namespace Dumen.Tests;

public class EkTestleri
{
    /// <summary>Supabase yerine bellekte duran depo.</summary>
    private sealed class BellekDepo : IDosyaDeposu
    {
        public readonly Dictionary<string, (byte[] Icerik, string Tur)> Dosyalar = [];
        public bool Hazir { get; init; } = true;
        public Task YukleAsync(string yol, byte[] icerik, string icerikTuru, CancellationToken ct = default)
        {
            Dosyalar.Add(yol, (icerik, icerikTuru));
            return Task.CompletedTask;
        }
        public Task<byte[]> IndirAsync(string yol, CancellationToken ct = default) => Task.FromResult(Dosyalar[yol].Icerik);
        public Task SilAsync(string yol, CancellationToken ct = default) { Dosyalar.Remove(yol); return Task.CompletedTask; }
    }

    private static EkServisi Servis(TestOrtami t, BellekDepo depo) => new(t.Db, t.Oturum, depo, new ResimDonusturucu());

    private static async Task<(TestOrtami T, int Gorev, int Ali, int AliGorevi)> HazirlaAsync()
    {
        var t = await TestOrtami.HazirlaAsync();
        var ali = await t.KisiEkleAsync("ali", "Ali Demir");
        var p = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "P", Ad = "Proje" });
        var g = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = p, Baslik = "Benim" });
        var ag = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = p, Baslik = "Ali'nin", AtananId = ali });
        return (t, g, ali, ag);
    }

    private static byte[] Resim(int w, int h, SKEncodedImageFormat tur = SKEncodedImageFormat.Png)
    {
        using var bmp = new SKBitmap(w, h);
        using (var c = new SKCanvas(bmp))
        {
            c.Clear(SKColors.White);
            using var boya = new SKPaint { Color = SKColors.DarkGreen };
            c.DrawRect(0, 0, w / 2f, h / 3f, boya); // sol üst köşe yeşil
        }
        using var img = SKImage.FromBitmap(bmp);
        return img.Encode(tur, 95).ToArray();
    }

    [Fact]
    public async Task Resim_kucultulup_webp_olarak_yuklenir_diger_dosyalar_oldugu_gibi()
    {
        var (t, g, _, _) = await HazirlaAsync();
        var depo = new BellekDepo();
        var s = Servis(t, depo);

        var png = Resim(4000, 3000);
        var ek = await s.YukleAsync(g, @"C:\Users\x\Masaüstü\ekran görüntüsü.PNG", png);
        ek.DosyaAdi.ShouldBe("ekran görüntüsü.webp");
        ek.ResimMi.ShouldBeTrue();
        var (yol, (icerik, tur)) = depo.Dosyalar.Single();
        tur.ShouldBe("image/webp");
        yol.ShouldStartWith($"ekip-{t.Oturum.EkipId}/gorev-{g}/");
        yol.ShouldEndWith(".webp");
        using (var cozulen = SKBitmap.Decode(icerik))
        {
            cozulen.Width.ShouldBe(ResimDonusturucu.EnBuyukKenar);
            cozulen.Height.ShouldBe(1536);
        }
        ek.Boyut.ShouldBe(icerik.Length);

        var pdf = "%PDF-1.4 deneme"u8.ToArray();
        (await s.YukleAsync(g, "rapor.pdf", pdf)).DosyaAdi.ShouldBe("rapor.pdf");
        (await s.YukleAsync(g, "bozuk.jpg", [1, 2, 3])).DosyaAdi.ShouldBe("bozuk.jpg"); // çevrilemeyen resim olduğu gibi kalır

        var liste = await s.ListeleAsync(g);
        liste.Select(e => e.DosyaAdi).ShouldBe(["ekran görüntüsü.webp", "rapor.pdf", "bozuk.jpg"]);
        liste.ShouldAllBe(e => e.BenimMi && e.SilebilirMi && e.Yukleyen == "Eren Test");
        (await s.IndirAsync(liste[1].Id)).ShouldBe(("rapor.pdf", pdf));
    }

    [Fact]
    public async Task Yan_cekilmis_telefon_fotografi_dik_cevrilir()
    {
        // EXIF yönü 6 (90° sağa) olan 300x200 JPEG: dik çevrilince 200x300 olmalı ve yeşil köşe sağ üste geçmeli
        var jpeg = Resim(300, 200, SKEncodedImageFormat.Jpeg);
        var exif = new byte[] { 0xFF, 0xE1, 0, 34, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
            (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 1, 1, 0x12, 0, 3, 0, 0, 0, 1, 0, 6, 0, 0, 0, 0, 0, 0 };
        var dondurulmus = jpeg.Take(2).Concat(exif).Concat(jpeg.Skip(2)).ToArray();

        var webp = new ResimDonusturucu().WebpYap(dondurulmus).ShouldNotBeNull();
        using var b = SKBitmap.Decode(webp);
        (b.Width, b.Height).ShouldBe((200, 300));
        b.GetPixel(190, 10).Green.ShouldBeGreaterThan(b.GetPixel(190, 10).Red); // sağ üst yeşil
        b.GetPixel(10, 290).Red.ShouldBeGreaterThan((byte)200); // sol alt beyaz
    }

    [Fact]
    public async Task Uye_yalniz_kendi_gorevinin_eklerini_gorur_ve_ekleyip_silemez()
    {
        var (t, g, _, ag) = await HazirlaAsync();
        var depo = new BellekDepo();
        var s = Servis(t, depo);
        var ek = await s.YukleAsync(ag, "plan.txt", "plan"u8.ToArray());

        // Üye rolünde yorum ve dosya ekleme yetkisi yok, yalnızca kendi görevini görür
        await t.GirisAsync("ali");
        await Should.ThrowAsync<InvalidOperationException>(() => s.ListeleAsync(g));
        var liste = await s.ListeleAsync(ag);
        liste.Single().SilebilirMi.ShouldBeFalse();
        (await s.IndirAsync(ek.Id)).Icerik.ShouldBe("plan"u8.ToArray());
        await Should.ThrowAsync<YetkiYokException>(() => s.YukleAsync(ag, "x.txt", [1]));
        await Should.ThrowAsync<YetkiYokException>(() => s.SilAsync(ek.Id));
        depo.Dosyalar.Count.ShouldBe(1);

        await t.GirisAsync("ben");
        await s.SilAsync(ek.Id);
        depo.Dosyalar.ShouldBeEmpty();
        (await s.ListeleAsync(ag)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Baskasinin_ekini_yalniz_gorevi_duzenleyebilen_siler()
    {
        var (t, g, _, _) = await HazirlaAsync();
        await t.KisiEkleAsync("veli", "Veli Kaya", "Yönetici");
        var s = Servis(t, new BellekDepo());
        var benim = await s.YukleAsync(g, "a.txt", [1]);

        await t.GirisAsync("veli");
        var onun = await s.YukleAsync(g, "b.txt", [2]);
        var liste = await s.ListeleAsync(g);
        liste.Single(e => e.Id == benim.Id).BenimMi.ShouldBeFalse();
        liste.Single(e => e.Id == onun.Id).BenimMi.ShouldBeTrue();
        await s.SilAsync(benim.Id);
        await s.SilAsync(onun.Id);
        (await s.ListeleAsync(g)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Depo_ayarlanmadiysa_ve_dosya_cok_buyukse_yuklenmez()
    {
        var (t, g, _, _) = await HazirlaAsync();
        var kapali = Servis(t, new BellekDepo { Hazir = false });
        kapali.Hazir.ShouldBeFalse();
        (await Should.ThrowAsync<InvalidOperationException>(() => kapali.YukleAsync(g, "a.txt", [1]))).Message.ShouldContain("anahtar");

        var s = Servis(t, new BellekDepo());
        var buyuk = new byte[SupabaseDeposu.EnBuyukBoyut + 1];
        (await Should.ThrowAsync<ArgumentException>(() => s.YukleAsync(g, "video.mp4", buyuk))).Message.ShouldContain("en çok");
        await Should.ThrowAsync<ArgumentException>(() => s.YukleAsync(g, "bos.txt", []));
    }

    [Theory]
    [InlineData("rapor.pdf", "rapor.pdf")]
    [InlineData(@"..\..\gizli.txt", "gizli.txt")]
    [InlineData("a/b/c.png", "c.png")]
    [InlineData("soru?mu*.txt", "soru_mu_.txt")]
    [InlineData("...", "dosya")]
    public void Dosya_adi_temizlenir(string ad, string beklenen) => EkServisi.Temizle(ad).ShouldBe(beklenen);

    [Theory]
    [InlineData("Host=aws-0-eu-central-1.pooler.supabase.com;Port=6543;Username=postgres.abcdefghijklmnopqrst;Password=x", "https://abcdefghijklmnopqrst.supabase.co")]
    [InlineData("Host=db.abcdefghijklmnopqrst.supabase.co;Username=postgres;Password=x", "https://abcdefghijklmnopqrst.supabase.co")]
    [InlineData("Host=localhost;Username=postgres;Password=x", null)]
    public void Supabase_adresi_baglantidan_bulunur(string baglanti, string? adres) =>
        DepoAyari.Olustur(null, "k", baglanti).Adres.ShouldBe(adres);

    /// <summary>Supabase'e giden istekleri kaydeder; ilk yüklemede klasör yokmuş gibi cevap verir.</summary>
    private sealed class SahteSupabase : HttpMessageHandler
    {
        public readonly List<(HttpMethod Yontem, string Adres, string? ApiKey, string? Yetki, string Govde)> Istekler = [];
        private bool _klasorVar;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var govde = r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct);
            Istekler.Add((r.Method, r.RequestUri!.AbsoluteUri, r.Headers.TryGetValues("apikey", out var a) ? a.Single() : null,
                r.Headers.Authorization?.ToString(), govde));
            if (r.RequestUri!.AbsolutePath.EndsWith("/bucket")) { _klasorVar = true; return new(HttpStatusCode.OK); }
            if (!_klasorVar) return new(HttpStatusCode.BadRequest) { Content = new StringContent("""{"statusCode":"404","error":"Bucket not found"}""") };
            return new(HttpStatusCode.OK) { Content = new ByteArrayContent([7]) };
        }
    }

    [Theory]
    [InlineData("sb_secret_deneme", null)]
    [InlineData("eyJhbGciOi.deneme", "Bearer eyJhbGciOi.deneme")]
    public async Task Supabase_klasoru_yoksa_acilir_ve_anahtar_dogru_gonderilir(string anahtar, string? yetki)
    {
        var sahte = new SahteSupabase();
        var depo = new SupabaseDeposu(new DepoAyari("https://abc.supabase.co", anahtar), new HttpClient(sahte));

        await depo.YukleAsync("ekip-1/gorev-2/a b.webp", [1, 2], "image/webp");
        (await depo.IndirAsync("ekip-1/gorev-2/a b.webp")).ShouldBe([7]);
        await depo.SilAsync("ekip-1/gorev-2/a b.webp");

        sahte.Istekler.Select(i => $"{i.Yontem} {i.Adres}").ShouldBe([
            "POST https://abc.supabase.co/storage/v1/object/ekler/ekip-1/gorev-2/a%20b.webp",
            "POST https://abc.supabase.co/storage/v1/bucket",
            "POST https://abc.supabase.co/storage/v1/object/ekler/ekip-1/gorev-2/a%20b.webp",
            "GET https://abc.supabase.co/storage/v1/object/authenticated/ekler/ekip-1/gorev-2/a%20b.webp",
            "DELETE https://abc.supabase.co/storage/v1/object/ekler",
        ]);
        sahte.Istekler.ShouldAllBe(i => i.ApiKey == anahtar && i.Yetki == yetki);
        sahte.Istekler[1].Govde.ShouldContain("\"public\":false");
        sahte.Istekler[4].Govde.ShouldContain("ekip-1/gorev-2/a b.webp");
    }
}
