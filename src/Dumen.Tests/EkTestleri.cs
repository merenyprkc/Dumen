using System.Net;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Infrastructure.Dosyalar;
using Dumen.Infrastructure.Servisler;
using Dumen.Istemci;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace Dumen.Tests;

public class EkTestleri
{
    /// <summary>Supabase yerine bellekte duran depo. Masaüstünün yükleme ve indirme isteklerine de cevap verir.</summary>
    private sealed class BellekDepo : HttpMessageHandler, IDosyaDeposu
    {
        private const string Kok = "https://depo.test/";
        public readonly Dictionary<string, (byte[] Icerik, string Tur)> Dosyalar = [];
        public bool Hazir { get; init; } = true;
        public Task<string> YuklemeAdresiAsync(string yol, CancellationToken ct = default) => Task.FromResult(Kok + yol);
        public Task<string> IndirmeAdresiAsync(string yol, CancellationToken ct = default) => Task.FromResult(Kok + yol);
        public Task<long?> BoyutAsync(string yol, CancellationToken ct = default) =>
            Task.FromResult<long?>(Dosyalar.TryGetValue(yol, out var d) ? d.Icerik.Length : null);
        public Task SilAsync(IReadOnlyCollection<string> yollar, CancellationToken ct = default) { foreach (var y in yollar) Dosyalar.Remove(y); return Task.CompletedTask; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var yol = r.RequestUri!.AbsoluteUri[Kok.Length..];
            if (r.Method == HttpMethod.Get) return new(HttpStatusCode.OK) { Content = new ByteArrayContent(Dosyalar[yol].Icerik) };
            Dosyalar.Add(yol, (await r.Content!.ReadAsByteArrayAsync(ct), r.Content.Headers.ContentType!.ToString()));
            return new(HttpStatusCode.OK);
        }
    }

    private static EkKayitServisi Kayitlar(TestOrtami t, BellekDepo depo) => new(t.Db, t.Oturum, depo);

    private static EkServisi Servis(TestOrtami t, BellekDepo depo) =>
        new(Kayitlar(t, depo), new ResimDonusturucu(), new HttpClient(depo), () => depo.Hazir);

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
        var (inenAd, inen) = await s.IndirAsync(liste[1].Id);
        inenAd.ShouldBe("rapor.pdf");
        inen.ShouldBe(pdf);
    }

    [Fact]
    public async Task Program_ve_betik_dosyalari_eklenemez()
    {
        var (t, g, _, _) = await HazirlaAsync();
        var depo = new BellekDepo();
        var kayitlar = Kayitlar(t, depo);
        foreach (var ad in new[] { "odev.pdf.exe", "rapor.BAT", "kisayol.lnk", "betik.js", "sayfa.hta", "a.exe.", "a.exe . ", "makro.docm" })
        {
            await Should.ThrowAsync<ArgumentException>(() => Servis(t, depo).YukleAsync(g, ad, [1, 2, 3]), ad);
            await Should.ThrowAsync<ArgumentException>(() => kayitlar.YuklemeIzniAsync(g, ad, 3), ad);
        }
        // İzin zararsız adla alınıp bitirirken ad değiştirilemez
        var izin = await kayitlar.YuklemeIzniAsync(g, "not.txt", 3);
        depo.Dosyalar[izin.Yol] = ([1, 2, 3], "text/plain");
        await Should.ThrowAsync<ArgumentException>(() => kayitlar.YuklemeyiBitirAsync(g, "not.exe", izin.Yol));
        depo.Dosyalar.ShouldContainKey(izin.Yol);
        (await kayitlar.YuklemeyiBitirAsync(g, "not.txt", izin.Yol)).DosyaAdi.ShouldBe("not.txt");
        (await Servis(t, depo).YukleAsync(g, "arsiv.zip", [1, 2, 3])).DosyaAdi.ShouldBe("arsiv.zip");
        depo.Dosyalar.Count.ShouldBe(2);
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
    public async Task Proje_silinince_her_seyi_ve_dosyalari_silinir_diger_proje_kalir()
    {
        var (t, g, _, ag) = await HazirlaAsync();
        var depo = new BellekDepo();
        t.Depo = depo;
        var s = Servis(t, depo);
        var p = (await t.Projeler.ListeleAsync()).Single().Id;
        var kalan = await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "K", Ad = "Kalan" });
        var kg = await t.Gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = kalan, Baslik = "Kalan görev" });
        await s.YukleAsync(g, "a.txt", [1]);
        await s.YukleAsync(ag, "b.txt", [2]);
        var kalanEk = await s.YukleAsync(kg, "c.txt", [3]);
        await t.Detay.YorumEkleAsync(g, "yorum");
        await t.Detay.MaddeEkleAsync(g, "madde");
        await t.Detay.KilometretasiEkleAsync(p, "taş", DateTime.Today);
        await t.Gorevler.SilAsync(ag); // önceden silinen görevin dosyası da depoda kalmamalı

        // Üye silemez
        await t.GirisAsync("ali");
        await Should.ThrowAsync<YetkiYokException>(() => t.Projeler.SilAsync(p));
        await t.GirisAsync("ben");
        (await t.Projeler.ListeleAsync()).Count.ShouldBe(2);

        await t.Projeler.SilAsync(p);

        (await t.Projeler.ListeleAsync(arsivDahil: true)).Single().Id.ShouldBe(kalan);
        (await t.Gorevler.GetirAsync(g)).ShouldBeNull();
        depo.Dosyalar.Count.ShouldBe(1);
        (await s.IndirAsync(kalanEk.Id)).Icerik.ShouldBe([3]);
        await Should.ThrowAsync<InvalidOperationException>(() => t.Detay.GeriYukleAsync(ag)); // silinen projeye görev geri gelmez
        await Should.ThrowAsync<InvalidOperationException>(() => t.Projeler.SilAsync(p));

        await using var db = t.Db.CreateDbContext();
        db.Gorevler.IgnoreQueryFilters().Where(x => x.ProjeId == p).ShouldAllBe(x => x.SilindiMi);
        db.Yorumlar.IgnoreQueryFilters().ShouldAllBe(x => x.SilindiMi);
        db.KontrolListesiMaddeleri.IgnoreQueryFilters().ShouldAllBe(x => x.SilindiMi);
        db.Kilometretaslari.IgnoreQueryFilters().ShouldAllBe(x => x.SilindiMi);
        db.ProjeUyeleri.IgnoreQueryFilters().Where(x => x.ProjeId == p).ShouldAllBe(x => x.SilindiMi);
        db.IsAkisiDurumlari.IgnoreQueryFilters().Where(x => x.ProjeId == p).ShouldAllBe(x => x.SilindiMi);
        db.Ekler.Count().ShouldBe(1);

        // Silinen projenin kodu yeniden kullanılabilir
        (await t.Projeler.KaydetAsync(new ProjeKaydetDto { Kod = "P", Ad = "Yeni" })).ShouldNotBe(p);
    }

    [Fact]
    public async Task Baska_ekibin_projesi_silinemez_ve_depo_hatasi_silmeyi_bozmaz()
    {
        var (t, g, _, _) = await HazirlaAsync();
        var p = (await t.Projeler.ListeleAsync()).Single().Id;
        await Servis(t, new BellekDepo()).YukleAsync(g, "a.txt", [1]);
        var ekip = t.Oturum.EkipId!.Value;

        await t.Ekip.KurAsync("Diğer ekip");
        await Should.ThrowAsync<InvalidOperationException>(() => t.Projeler.SilAsync(p));

        await t.Ekip.EkibeGecAsync(ekip);
        await t.Projeler.SilAsync(p); // t.Depo kapalı, dosya silmek hata verir
        (await t.Projeler.ListeleAsync(arsivDahil: true)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Depo_ayarlanmadiysa_ve_dosya_cok_buyukse_yuklenmez()
    {
        var (t, g, _, _) = await HazirlaAsync();
        var kapali = new EkServisi(new EkKayitServisi(t.Db, t.Oturum, new KapaliDepo()), new ResimDonusturucu(), new HttpClient(), () => false);
        kapali.Hazir.ShouldBeFalse();
        (await Should.ThrowAsync<InvalidOperationException>(() => kapali.YukleAsync(g, "a.txt", [1]))).Message.ShouldContain("anahtar");

        var s = Servis(t, new BellekDepo());
        var buyuk = new byte[DosyaTurleri.EnBuyukBoyut + 1];
        (await Should.ThrowAsync<ArgumentException>(() => s.YukleAsync(g, "video.mp4", buyuk))).Message.ShouldContain("en çok");
        await Should.ThrowAsync<ArgumentException>(() => s.YukleAsync(g, "bos.txt", []));
    }

    [Fact]
    public async Task Yuklenen_dosya_yalniz_izin_verilen_goreve_ve_bir_kez_baglanir()
    {
        var (t, g, _, ag) = await HazirlaAsync();
        var depo = new BellekDepo();
        var s = Kayitlar(t, depo);
        var izin = await s.YuklemeIzniAsync(g, "a.t?x/plan.TXT", 3);
        izin.Ad.ShouldBe("plan.TXT");

        await Should.ThrowAsync<InvalidOperationException>(() => s.YuklemeyiBitirAsync(g, izin.Ad, izin.Yol)); // henüz yüklenmedi
        depo.Dosyalar[izin.Yol] = ([1, 2, 3], "text/plain");
        await Should.ThrowAsync<ArgumentException>(() => s.YuklemeyiBitirAsync(ag, izin.Ad, izin.Yol));
        await Should.ThrowAsync<ArgumentException>(() => s.YuklemeyiBitirAsync(g, izin.Ad, $"ekip-{t.Oturum.EkipId}/gorev-{g}/../gorev-{ag}/x.txt"));
        await Should.ThrowAsync<ArgumentException>(() => s.YuklemeyiBitirAsync(g, izin.Ad, izin.Yol + "\n"));

        (await s.YuklemeyiBitirAsync(g, izin.Ad, izin.Yol)).Boyut.ShouldBe(3);
        await Should.ThrowAsync<ArgumentException>(() => s.YuklemeyiBitirAsync(g, izin.Ad, izin.Yol));

        // Bildirilenden büyük dosya yüklenirse kabul edilmez ve depodan silinir
        var buyuk = await s.YuklemeIzniAsync(g, "b.bin", 3);
        depo.Dosyalar[buyuk.Yol] = (new byte[DosyaTurleri.EnBuyukBoyut + 1], "x");
        await Should.ThrowAsync<ArgumentException>(() => s.YuklemeyiBitirAsync(g, buyuk.Ad, buyuk.Yol));
        depo.Dosyalar.ShouldNotContainKey(buyuk.Yol);
    }

    [Theory]
    [InlineData("rapor.pdf", "rapor.pdf")]
    [InlineData(@"..\..\gizli.txt", "gizli.txt")]
    [InlineData("a/b/c.png", "c.png")]
    [InlineData("soru?mu*.txt", "soru_mu_.txt")]
    [InlineData("...", "dosya")]
    public void Dosya_adi_temizlenir(string ad, string beklenen) => EkKayitServisi.Temizle(ad).ShouldBe(beklenen);

    [Theory]
    [InlineData("Host=aws-0-eu-central-1.pooler.supabase.com;Port=6543;Username=postgres.abcdefghijklmnopqrst;Password=x", "https://abcdefghijklmnopqrst.supabase.co")]
    [InlineData("Host=db.abcdefghijklmnopqrst.supabase.co;Username=postgres;Password=x", "https://abcdefghijklmnopqrst.supabase.co")]
    [InlineData("Host=localhost;Username=postgres;Password=x", null)]
    public void Supabase_adresi_baglantidan_bulunur(string baglanti, string? adres) =>
        DepoAyari.Olustur(null, "k", baglanti).Adres.ShouldBe(adres);

    /// <summary>Supabase'e giden istekleri kaydeder ve Supabase'in cevap biçimiyle yanıt verir.</summary>
    private sealed class SahteSupabase : HttpMessageHandler
    {
        public readonly List<(string Istek, string? ApiKey, string? Yetki, string Govde)> Istekler = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            Istekler.Add(($"{r.Method} {r.RequestUri!.AbsoluteUri}", r.Headers.TryGetValues("apikey", out var a) ? a.Single() : null,
                r.Headers.Authorization?.ToString(), r.Content is null ? "" : await r.Content.ReadAsStringAsync(ct)));
            var yol = r.RequestUri!.AbsolutePath;
            var (kod, cevap) = yol.EndsWith("/bucket") ? (400, """{"statusCode":"409","error":"Duplicate","message":"The resource already exists"}""")
                : yol.Contains("/object/upload/sign/") ? (200, """{"url":"/object/upload/sign/ekler/a?token=t1"}""")
                : yol.Contains("/object/sign/") ? (200, """{"signedURL":"/object/sign/ekler/a?token=t2"}""")
                : yol.EndsWith("/yok") ? (400, """{"statusCode":"404","error":"not_found","message":"Object not found"}""")
                : (200, """{"size":7}""");
            return new((HttpStatusCode)kod) { Content = new StringContent(cevap) };
        }
    }

    [Theory]
    [InlineData("sb_secret_deneme", null)]
    [InlineData("eyJhbGciOi.deneme", "Bearer eyJhbGciOi.deneme")]
    public async Task Supabase_sureli_adres_verir_ve_anahtar_yalniz_supabase_istegindedir(string anahtar, string? yetki)
    {
        var sahte = new SahteSupabase();
        var depo = new SupabaseDeposu(new DepoAyari("https://abc.supabase.co", anahtar), new HttpClient(sahte));

        (await depo.YuklemeAdresiAsync("ekip-1/gorev-2/a.webp")).ShouldBe("https://abc.supabase.co/storage/v1/object/upload/sign/ekler/a?token=t1");
        await depo.YuklemeAdresiAsync("ekip-1/gorev-2/b.webp"); // klasör ikinci kez açılmaz
        (await depo.IndirmeAdresiAsync("ekip-1/gorev-2/a.webp")).ShouldBe("https://abc.supabase.co/storage/v1/object/sign/ekler/a?token=t2");
        (await depo.BoyutAsync("ekip-1/gorev-2/a.webp")).ShouldBe(7);
        (await depo.BoyutAsync("yok")).ShouldBeNull();
        await depo.SilAsync(["ekip-1/gorev-2/a.webp"]);

        const string kok = "https://abc.supabase.co/storage/v1/";
        sahte.Istekler.Select(i => i.Istek).ShouldBe([
            $"POST {kok}bucket",
            $"POST {kok}object/upload/sign/ekler/ekip-1/gorev-2/a.webp",
            $"POST {kok}object/upload/sign/ekler/ekip-1/gorev-2/b.webp",
            $"POST {kok}object/sign/ekler/ekip-1/gorev-2/a.webp",
            $"GET {kok}object/info/ekler/ekip-1/gorev-2/a.webp",
            $"GET {kok}object/info/ekler/yok",
            $"DELETE {kok}object/ekler",
        ]);
        sahte.Istekler.ShouldAllBe(i => i.ApiKey == anahtar && i.Yetki == yetki);
        sahte.Istekler[0].Govde.ShouldContain("\"public\":false");
        sahte.Istekler[6].Govde.ShouldContain("ekip-1/gorev-2/a.webp");
    }
}
