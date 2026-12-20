using System.ComponentModel;
using System.Text;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace Dumen.AI;

/// <summary>Asistanın oluşturmak istediği görev.</summary>
public sealed record YeniGorev(
    [property: Description("Görevin kısa adı")] string Baslik,
    [property: Description("Görevin ekleneceği projenin adı")] string Proje,
    [property: Description("Varsa açıklama")] string? Aciklama = null,
    [property: Description("Kişinin adı ya da \"ben\"; söylenmediyse null")] string? Atanan = null,
    [property: Description("Başlangıç tarihi. " + AsistanTarihi.Tarif)] string? Baslangic = null,
    [property: Description("Son tarih. " + AsistanTarihi.Tarif)] string? Bitis = null,
    [property: Description("Düşük, Normal, Yüksek ya da Acil")] string? Oncelik = null,
    [property: Description("Varsa alt görevler, sırasıyla")] string[]? AltGorevler = null);

/// <summary>
/// Dümen Asistanı'nın kullanabildiği araçlar (tool calling). Araçlar servis katmanını çağırır, böylece kullanıcının
/// yetkileriyle çalışır. Veri değiştiren araçlar önce <see cref="IAsistanOnayi"/> ile kullanıcının onayını alır.
/// </summary>
public sealed class AsistanAraclari(
    IProjeServisi projeler, IGorevServisi gorevler, IGorevDetayServisi detay, IEkipServisi ekip,
    IOturum oturum, IAsistanOnayi onay, ILogger<AsistanAraclari>? log = null)
{
    internal const string Yapilamadi = "Yapılamadı: ";
    internal const string Vazgecildi = "Kullanıcı onay vermedi, hiçbir değişiklik yapılmadı.";
    private const int EnCokSonuc = 25;

    /// <summary>Kullanıcının yetkisine göre araçlar; yetkisi olmayan işlem modele hiç gösterilmez.</summary>
    public IList<AITool> Tumu()
    {
        var duzenler = oturum.YetkisiVarMi(Yetkiler.GorevDuzenle);
        List<AITool> liste =
        [
            AIFunctionFactory.Create(GorevAra, "GorevAra"),
            AIFunctionFactory.Create(GorevDetayi, "GorevDetayi"),
            AIFunctionFactory.Create(ProjeRaporu, "ProjeRaporu"),
        ];
        if (duzenler)
        {
            liste.Add(AIFunctionFactory.Create(GorevOlustur, "GorevOlustur"));
            liste.Add(AIFunctionFactory.Create(AltGorevEkle, "AltGorevEkle"));
        }
        if (duzenler || oturum.YetkisiVarMi(Yetkiler.GorevDurumDegistir))
            liste.Add(AIFunctionFactory.Create(GorevGuncelle, "GorevGuncelle"));
        return liste;
    }

    /// <summary>Değiştiren bir aracın sonucu, gerçekten bir şey kaydedildiğini mi söylüyor?</summary>
    internal static bool YapildiMi(string sonuc) =>
        !sonuc.StartsWith(Yapilamadi) && !sonuc.StartsWith("0 ") && (sonuc.Contains(" eklendi") || sonuc.Contains(" güncellendi"));

    // ---------- Okuyan araçlar ----------

    [Description("Ekipteki görevleri arar: başkalarının, bir projenin ya da biten görevler. Filtreler isteğe bağlı.")]
    internal Task<string> GorevAra(
        [Description("Proje adı; bütün projeler için null")] string? proje = null,
        [Description("Atanan kişinin adı, \"ben\" ya da \"kimse\" (atanmamış); herkes için null")] string? atanan = null,
        [Description("acik, geciken, biten ya da hepsi")] string durum = "acik",
        [Description("Görev adında geçen kelime")] string? kelime = null,
        CancellationToken ct = default) => Dene(async () =>
    {
        var liste = await GorevleriGetir(Bos(proje) is { } pr ? await ProjeBul(pr, ct) : null, ct);
        if (Bos(atanan) is { } at)
        {
            var kisi = AsistanArama.Esit(at, "kimse") ? null : await KisiBul(at, ct);
            liste = liste.Where(g => g.AtananId == kisi?.Id);
        }
        if (Bos(kelime) is { } k) liste = liste.Where(g => AsistanArama.Icerir(g.Baslik, k));
        liste = AsistanArama.Sadelestir(durum) switch
        {
            "hepsi" or "tumu" => liste,
            "geciken" or "gecikmis" => liste.Where(g => g.GeciktiMi),
            "biten" or "tamamlanan" or "tamamlandi" or "kapali" => liste.Where(g => g.KapaliMi),
            _ => liste.Where(g => !g.KapaliMi),
        };
        var sonuc = liste.OrderBy(g => g.BitisTarihi ?? DateTime.MaxValue).ToList();
        if (sonuc.Count == 0) return "Bu koşullara uyan görev yok.";
        return $"{sonuc.Count} görev bulundu" + (sonuc.Count > EnCokSonuc ? $", ilk {EnCokSonuc} tanesi:\n" : ":\n") +
               string.Join('\n', sonuc.Take(EnCokSonuc).Select(g => AsistanMetni.Gorev(g)));
    });

    [Description("Bir görevin açıklamasını, alt görevlerini, etiketlerini ve yorumlarını getirir.")]
    internal Task<string> GorevDetayi(
        [Description("Görevin numarası (no)")] int gorevId, CancellationToken ct = default) => Dene(async () =>
    {
        var d = await Getir(gorevId, ct);
        var s = new StringBuilder(AsistanMetni.Gorev(d.Ozet)).AppendLine();
        s.AppendLine("Açıklama: " + (string.IsNullOrWhiteSpace(d.Aciklama) ? "yok" : d.Aciklama));
        s.AppendLine($"Başlangıç: {AsistanMetni.Tarih(d.Ozet.BaslangicTarihi)}");
        if (d.Etiketler.Count > 0) s.AppendLine("Etiketler: " + string.Join(", ", d.Etiketler));
        s.AppendLine($"Alt görevler ({d.Maddeler.Count(m => m.TamamlandiMi)}/{d.Maddeler.Count} bitti):");
        foreach (var m in d.Maddeler) s.AppendLine($"- {(m.TamamlandiMi ? "bitti" : "açık")}: {m.Metin}");
        s.AppendLine($"Yorumlar ({d.Yorumlar.Count}):");
        foreach (var y in d.Yorumlar.TakeLast(15)) s.AppendLine($"- {y.Yazar}, {y.Tarih:dd.MM.yyyy}: {y.Icerik}");
        return s.ToString();
    });

    [Description("Proje durumu, kişilerin iş yükü ve gecikme riskleri. Özet ve risk soruları için.")]
    internal Task<string> ProjeRaporu(
        [Description("Proje adı; bütün projeler için null")] string? proje = null, CancellationToken ct = default) => Dene(async () =>
    {
        IReadOnlyList<ProjeOzetDto> liste = Bos(proje) is { } pr
            ? [await ProjeBul(pr, ct)]
            : (await projeler.ListeleAsync(ct: ct)).Where(p => p.Durum is not (ProjeDurumu.Tamamlandi or ProjeDurumu.IptalEdildi)).ToList();
        if (liste.Count == 0) return "Devam eden proje yok.";

        var s = new StringBuilder();
        if (oturum.Kapsam == RolKapsami.Kendisi)
            s.AppendLine("Not: Kullanıcı yalnızca kendi görevlerini görebildiği için rapor onun görevlerini kapsar.");
        foreach (var p in liste.Take(10))
            s.AppendLine(AsistanRaporu.Yaz(p, await gorevler.ProjeGorevleriAsync(p.Id, ct), await detay.KilometretaslariAsync(p.Id, ct)));
        return s.ToString();
    });

    // ---------- Değiştiren araçlar (hepsi onaylı) ----------

    [Description("Yeni görev oluşturur; alt görevleri de altGorevler alanında alır.")]
    internal Task<string> GorevOlustur(
        [Description("Oluşturulacak görevler")] YeniGorev[]? yeniGorevler = null, CancellationToken ct = default) => Dene(async () =>
    {
        oturum.YetkiGerekli(Yetkiler.GorevDuzenle);
        if (yeniGorevler is null or { Length: 0 }) return "yeniGorevler boş. Her görev için en az baslik ve proje vererek aracı yeniden çağır.";
        if (yeniGorevler.Length > 1 && !oturum.YetkisiVarMi(Yetkiler.AiTopluDegisiklik))
            return "Kullanıcının asistanla toplu değişiklik yapma yetkisi yok. Görevleri teker teker oluşturabilirsin.";

        var taslaklar = new List<(GorevKaydetDto Dto, string[] Alt)>();
        var satirlar = new List<OneriSatiri>();
        foreach (var y in yeniGorevler)
        {
            if (Bos(y.Baslik) is not { } baslik) return "Her görevin bir adı olmalı.";
            var p = await ProjeBul(y.Proje, ct);
            var kisi = Bos(y.Atanan) is not { } at ? yeniGorevler.Length == 1 ? await IstenenKisi(baslik, ct) : null
                : AsistanArama.Esit(at, "kimse") ? null : await KisiBul(at, ct);
            var dto = new GorevKaydetDto
            {
                ProjeId = p.Id, Baslik = baslik, Aciklama = Bos(y.Aciklama), AtananId = kisi?.Id,
                BaslangicTarihi = TarihOku(y.Baslangic), BitisTarihi = TarihOku(y.Bitis),
                Oncelik = Bos(y.Oncelik) is { } o ? OncelikOku(o) : Oncelik.Normal,
            };
            if (dto.BaslangicTarihi > dto.BitisTarihi) return $"\"{baslik}\" görevinin bitiş tarihi başlangıcından önce olamaz.";
            oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, dto.AtananId);

            var alt = (y.AltGorevler ?? []).Select(Bos).OfType<string>().ToArray();
            taslaklar.Add((dto, alt));
            string?[] ayrinti =
            [
                p.Ad, kisi?.Ad ?? "Atanmadı",
                dto.BaslangicTarihi is { } bas ? "Başlangıç: " + AsistanMetni.Tarih(bas) : null,
                dto.BitisTarihi is { } bit ? "Bitiş: " + AsistanMetni.Tarih(bit) : "Bitiş tarihi yok",
                dto.Oncelik == Oncelik.Normal ? null : AsistanMetni.Oncelik(dto.Oncelik) + " öncelik",
            ];
            // Kaydedilecek her şey onay penceresinde görünür
            satirlar.Add(new OneriSatiri(baslik, string.Join("  ·  ", ayrinti.Where(x => x is not null)),
                dto.Aciklama is null ? alt : ["Açıklama: " + dto.Aciklama, .. alt]));
        }

        var cogul = satirlar.Count > 1;
        var secilen = await onay.SorAsync(new AsistanOnerisi(
            cogul ? $"{satirlar.Count} görev eklensin mi?" : "Bu görev eklensin mi?", satirlar, "Ekle", cogul), ct);
        if (secilen.Count == 0) return Vazgecildi;

        var eklenen = new List<(int Id, string Ad)>();
        string? hata = null;
        foreach (var i in secilen)
        {
            var (dto, alt) = taslaklar[i];
            try
            {
                var id = await gorevler.KaydetAsync(dto, ct);
                eklenen.Add((id, dto.Baslik));
                foreach (var a in alt) await detay.MaddeEkleAsync(id, a, ct);
            }
            catch (Exception ex)
            {
                log?.LogError(ex, "Asistan görevi ekleyemedi");
                hata = $"\"{dto.Baslik}\" eklenirken hata oluştu, kalanlar eklenmedi.";
                break;
            }
        }
        if (eklenen.Count > 0)
            onay.Uygulandi(eklenen.Count == 1 ? $"\"{eklenen[0].Ad}\" görevi eklendi." : $"{eklenen.Count} görev eklendi.", async () =>
            {
                foreach (var (id, _) in eklenen) await gorevler.SilAsync(id);
            });
        return $"{eklenen.Count} görev eklendi" + (eklenen.Count > 0 ? ": " + string.Join(", ", eklenen.Select(e => $"{e.Ad} (no {e.Id})")) : "") + "." +
               (secilen.Count < satirlar.Count ? " Kullanıcı diğerlerini istemedi." : "") + (hata is null ? "" : " HATA: " + hata);
    });

    [Description("Önceden var olan bir göreve alt görevler ekler. Yeni oluşturulan görev için GorevOlustur içindeki altGorevler alanını kullan.")]
    internal Task<string> AltGorevEkle(
        [Description("Görevin numarası")] int gorevId,
        [Description("Eklenecek alt görevler, yapılış sırasıyla")] string[] altGorevler, CancellationToken ct = default) => Dene(async () =>
    {
        var d = await Getir(gorevId, ct);
        oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, d.Ozet.AtananId);
        var maddeler = altGorevler.Select(Bos).OfType<string>()
            .Where(a => !d.Maddeler.Any(m => AsistanArama.Esit(m.Metin, a))).Distinct().ToList();
        if (maddeler.Count == 0) return "Eklenecek yeni alt görev yok; hepsi zaten var.";

        var secilen = await onay.SorAsync(new AsistanOnerisi($"\"{d.Ozet.Baslik}\" görevine eklensin mi?",
            maddeler.Select(m => new OneriSatiri(m)).ToList(), "Ekle", maddeler.Count > 1), ct);
        if (secilen.Count == 0) return Vazgecildi;

        var eklenen = new List<int>();
        foreach (var i in secilen) eklenen.Add(await detay.MaddeEkleAsync(gorevId, maddeler[i], ct));
        onay.Uygulandi($"\"{d.Ozet.Baslik}\" görevine {eklenen.Count} alt görev eklendi.", async () =>
        {
            foreach (var id in eklenen) await detay.MaddeSilAsync(id);
        });
        return $"{eklenen.Count} alt görev eklendi: " + string.Join(", ", secilen.Select(i => maddeler[i]));
    });

    [Description("Var olan görevi günceller. Yalnızca değişecek alanları ver.")]
    internal Task<string> GorevGuncelle(
        [Description("Görevin numarası")] int gorevId,
        [Description("Yeni ad")] string? baslik = null,
        [Description("Yeni açıklama")] string? aciklama = null,
        [Description("Yeni atanan kişinin adı, \"ben\" ya da atamayı kaldırmak için \"kimse\"")] string? atanan = null,
        [Description("Yeni başlangıç tarihi. " + AsistanTarihi.Tarif)] string? baslangic = null,
        [Description("Yeni son tarih. " + AsistanTarihi.Tarif)] string? bitis = null,
        [Description("Yeni öncelik: Düşük, Normal, Yüksek ya da Acil")] string? oncelik = null,
        [Description("Yeni durum, örneğin Yapılacak, Devam ediyor, İncelemede, Tamamlandı")] string? durum = null,
        CancellationToken ct = default) => Dene(async () =>
    {
        var d = await Getir(gorevId, ct);
        var dto = d.KaydetDto();
        var farklar = new List<string>();
        if (Bos(baslik) is { } b && b != dto.Baslik) { farklar.Add($"Ad: {dto.Baslik} → {b}"); dto.Baslik = b; }
        if (Bos(aciklama) is { } a && a != dto.Aciklama) { farklar.Add("Açıklama: " + a); dto.Aciklama = a; }
        if (Bos(atanan) is { } at)
        {
            var kisi = AsistanArama.Esit(at, "kimse") ? null : await KisiBul(at, ct);
            if (kisi?.Id != dto.AtananId) farklar.Add($"Atanan: {d.Ozet.AtananAdi ?? "kimse"} → {kisi?.Ad ?? "kimse"}");
            dto.AtananId = kisi?.Id;
        }
        if (TarihOku(baslangic) is { } tb && tb != dto.BaslangicTarihi?.Date)
        {
            farklar.Add($"Başlangıç: {AsistanMetni.Tarih(dto.BaslangicTarihi)} → {AsistanMetni.Tarih(tb)}");
            dto.BaslangicTarihi = tb;
        }
        if (TarihOku(bitis) is { } t && t != dto.BitisTarihi?.Date)
        {
            farklar.Add($"Son tarih: {AsistanMetni.Tarih(dto.BitisTarihi)} → {AsistanMetni.Tarih(t)}");
            dto.BitisTarihi = t;
        }
        if (dto.BaslangicTarihi > dto.BitisTarihi)
            return Yapilamadi + $"Son tarih ({AsistanMetni.Tarih(dto.BitisTarihi)}), başlangıçtan ({AsistanMetni.Tarih(dto.BaslangicTarihi)}) önce olamaz.";
        if (Bos(oncelik) is { } o && OncelikOku(o) is var yeni && yeni != dto.Oncelik)
        {
            farklar.Add($"Öncelik: {AsistanMetni.Oncelik(dto.Oncelik)} → {AsistanMetni.Oncelik(yeni)}");
            dto.Oncelik = yeni;
        }
        var alanlar = farklar.Count > 0;

        DurumDto? hedef = null;
        if (Bos(durum) is { } du)
        {
            var durumlar = await detay.DurumlariGetirAsync(d.Ozet.ProjeId, ct);
            hedef = AsistanArama.Bul(durumlar, x => x.Ad, du)
                    ?? (AsistanArama.Sadelestir(du) is "bitti" or "biten" or "tamam" ? durumlar.FirstOrDefault(x => x.KapanisMi) : null);
            if (hedef is null) return $"\"{du}\" diye bir durum yok. Bu projedeki durumlar: {string.Join(", ", durumlar.Select(x => x.Ad))}.";
            if (hedef.Id == d.Ozet.DurumId) hedef = null;
            else farklar.Add($"Durum: {d.Ozet.DurumAdi ?? "yok"} → {hedef.Ad}");
        }
        if (farklar.Count == 0) return "Görev zaten istenen halde, değişecek bir şey yok.";

        // Yetki onaydan önce denetlenir: kabul edilip yapılamayacak bir öneri gösterilmesin
        if (alanlar)
        {
            oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, d.Ozet.AtananId);
            oturum.GorevYetkisiGerekli(Yetkiler.GorevDuzenle, dto.AtananId);
        }
        if (hedef is not null)
            oturum.GorevYetkisiGerekli(oturum.YetkisiVarMi(Yetkiler.GorevDuzenle) ? Yetkiler.GorevDuzenle : Yetkiler.GorevDurumDegistir, d.Ozet.AtananId);

        var secilen = await onay.SorAsync(new AsistanOnerisi("Bu görev güncellensin mi?",
            [new OneriSatiri(d.Ozet.Baslik, d.Ozet.ProjeAdi, farklar)], "Güncelle", false), ct);
        if (secilen.Count == 0) return Vazgecildi;

        // Önce durum: atanan değişince görev kullanıcının kapsamından çıkabilir
        if (hedef is not null)
        {
            await detay.TasiAsync(gorevId, hedef.Id, ct: ct);
            var guncel = await Getir(gorevId, ct);
            dto.DurumId = guncel.Ozet.DurumId;
            dto.IlerlemeYuzde = guncel.Ozet.IlerlemeYuzde;
        }
        if (alanlar) await gorevler.KaydetAsync(dto, ct);
        onay.Uygulandi($"\"{dto.Baslik}\" görevi güncellendi.");
        return $"\"{dto.Baslik}\" görevi güncellendi. " + string.Join("; ", farklar);
    });

    // ---------- Yardımcılar ----------

    /// <summary>Hata modele yazıyla döner; model kullanıcıya açıklar ya da doğru bilgiyle yeniden dener.</summary>
    private async Task<string> Dene(Func<Task<string>> islem)
    {
        try { return await islem(); }
        catch (Exception ex) when (ex is YetkiYokException or ArgumentException)
        {
            return Yapilamadi + ex.Message;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log?.LogError(ex, "Asistan aracı çalışırken hata oluştu");
            return Yapilamadi + "beklenmeyen bir hata oluştu.";
        }
    }

    private async Task<IEnumerable<GorevOzetDto>> GorevleriGetir(ProjeOzetDto? proje, CancellationToken ct)
    {
        if (proje is not null) return await gorevler.ProjeGorevleriAsync(proje.Id, ct);
        var hepsi = new List<GorevOzetDto>();
        foreach (var p in await projeler.ListeleAsync(ct: ct)) hepsi.AddRange(await gorevler.ProjeGorevleriAsync(p.Id, ct));
        return hepsi;
    }

    private async Task<GorevDetayDto> Getir(int id, CancellationToken ct) =>
        await detay.DetayGetirAsync(id, ct) ?? throw new ArgumentException("Bu numarada bir görev yok. Doğru görevi GorevAra ile bul.");

    /// <summary>Proje yazılmadıysa ve tek proje varsa onu seçer; seçemezse kullanıcıya sorulacak soruyu hata olarak verir.</summary>
    private async Task<ProjeOzetDto> ProjeBul(string? ad, CancellationToken ct)
    {
        var liste = await projeler.ListeleAsync(ct: ct);
        if (Bos(ad) is null && liste.Count == 1) return liste[0];
        return liste.FirstOrDefault(p => AsistanArama.Esit(p.Kod, ad ?? "")) ?? AsistanArama.Bul(liste, p => p.Ad, ad ?? "")
            ?? throw new ArgumentException(liste.Count == 0
                ? "Ekipte hiç proje yok. Önce Projeler ekranından bir proje açılmalı."
                : Bos(ad) is null
                    ? $"Hangi proje için: {Secenekler(liste.Select(p => p.Ad))}?"
                    : $"\"{ad}\" adıyla tek bir proje bulamadım. Hangisini kastettin: {Secenekler(liste.Select(p => p.Ad))}?");
    }

    private async Task<SecenekDto> KisiBul(string ad, CancellationToken ct)
    {
        var liste = await ekip.UyeSecenekleriAsync(ct);
        if (AsistanArama.Sadelestir(ad) is "ben" or "bana" or "kendim" && liste.FirstOrDefault(u => u.Id == oturum.KullaniciId) is { } ben) return ben;
        return AsistanArama.Bul(liste, u => u.Ad, ad)
            ?? throw new ArgumentException($"\"{ad}\" adıyla tek bir ekip üyesi bulamadım. Kimi kastettin: {Secenekler(liste.Select(u => u.Ad))}?");
    }

    /// <summary>
    /// Küçük modeller "Test Hesabı için görev ekle" isteğinde kişiyi araca yazmayı unutuyor; kullanıcının kendi cümlesine bakılır.
    /// Bulunan kişi onay penceresinde görünür.
    /// </summary>
    private async Task<SecenekDto?> IstenenKisi(string gorevAdi, CancellationToken ct)
    {
        if (FunctionInvokingChatClient.CurrentContext?.Messages is not { } mesajlar) return null;
        var liste = await ekip.UyeSecenekleriAsync(ct);
        foreach (var metin in DegisiklikDenetimi.IstekMetinleri(mesajlar))
        {
            if (AsistanArama.Sadelestir(metin) is var sade && (sade.Contains("bana ata") || sade.Contains("benim icin")))
                return liste.FirstOrDefault(u => u.Id == oturum.KullaniciId);
            if (AsistanArama.KimeBul(liste, u => u.Ad, metin, gorevAdi) is { } kisi) return kisi;
        }
        return null;
    }

    private static string Secenekler(IEnumerable<string> adlar)
    {
        var l = adlar.Take(10).ToList();
        return l.Count < 2 ? string.Concat(l) : string.Join(", ", l.SkipLast(1)) + " ya da " + l[^1];
    }

    /// <summary>Boş metni ve bazı modellerin yazdığı "null" kelimesini boş sayar.</summary>
    private static string? Bos(string? s) =>
        string.IsNullOrWhiteSpace(s) || s.Trim().Equals("null", StringComparison.OrdinalIgnoreCase) ? null : s.Trim();

    private static DateTime? TarihOku(string? s) => Bos(s) is { } m ? AsistanTarihi.Oku(m, DateTime.Today) : null;

    private static Oncelik OncelikOku(string s) => AsistanArama.Sadelestir(s) switch
    {
        "dusuk" => Oncelik.Dusuk,
        "normal" or "orta" => Oncelik.Normal,
        "yuksek" => Oncelik.Yuksek,
        "acil" or "kritik" => Oncelik.Acil,
        _ => throw new ArgumentException($"\"{s}\" diye bir öncelik yok. Seçenekler: Düşük, Normal, Yüksek, Acil."),
    };
}
