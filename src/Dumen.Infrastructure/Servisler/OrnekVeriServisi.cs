using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

/// <summary>Paneli ve ekranları denemek için örnek veri üretir. Yalnızca kullanıcı yönetme yetkisi olanlar kullanabilir.</summary>
public sealed class OrnekVeriServisi(
    IDbContextFactory<DumenDbContext> fabrika,
    IPasswordHasher<Kullanici> hasher,
    IOturum oturum) : IOrnekVeriServisi
{
    private const string Onek = "ORN-";
    private const string OrnekSifre = "Dumen123!";

    public async Task<bool> EkleAsync(CancellationToken ct = default)
    {
        oturum.YetkiGerekli(Yetkiler.KullaniciYonet);
        await using var db = await fabrika.CreateDbContextAsync(ct);

        if (await db.Projeler.AnyAsync(p => p.Kod.StartsWith(Onek), ct))
            return false;

        var ben = await db.Kullanicilar.SingleAsync(k => k.Id == oturum.KullaniciId, ct);
        var uyeRolu = await db.Roller.SingleAsync(r => r.Ad == SistemRolleri.EkipUyesi, ct);

        var ayse = Kisi("Ayşe Yılmaz", "ayse", "Tasarımcı", uyeRolu);
        var ali = Kisi("Ali Demir", "ali", "Yazılımcı", uyeRolu);
        var veli = Kisi("Veli Kaya", "veli", "Test uzmanı", uyeRolu);
        db.Kullanicilar.AddRange(ayse, ali, veli);
        await db.SaveChangesAsync(ct); // kimlikler görevlerdeki "son güncelleyen" için gerekli

        var yazilim = new Ekip { Ad = "Yazılım ekibi", Yonetici = ben, Uyeler = { ben, ali } };
        var tasarim = new Ekip { Ad = "Tasarım ekibi", Yonetici = ayse, Uyeler = { ayse, ben } };
        var test = new Ekip { Ad = "Test ekibi", Yonetici = veli, Uyeler = { veli } };
        db.Ekipler.AddRange(yazilim, tasarim, test);

        var portfoy = new Portfoy { Ad = "Okul projeleri", Sorumlu = ben };
        db.Portfoyler.Add(portfoy);

        var bugun = DateTime.Today;
        var guncellemeSayaci = 0;
        var dumen = Proje(portfoy, ben, "DMN", "Dümen", ProjeDurumu.Devam, bugun.AddDays(-30), bugun.AddDays(38),
            (ben, ali, ayse));
        var web = Proje(portfoy, ayse, "WEB", "Okul sitesi", ProjeDurumu.Devam, bugun.AddDays(-10), bugun.AddDays(55),
            (ayse, ben, veli));
        var mobil = Proje(portfoy, ali, "MOB", "Mobil uygulama", ProjeDurumu.Devam, bugun.AddDays(-60), bugun.AddDays(-2),
            (ali, ben, veli));
        db.Projeler.AddRange(dumen, web, mobil);

        dumen.Kilometretaslari.Add(new Kilometretasi { Ad = "İlk sürüm", Tarih = bugun.AddDays(38) });
        web.Kilometretaslari.Add(new Kilometretasi { Ad = "Tasarım onayı", Tarih = bugun.AddDays(9) });
        mobil.Kilometretaslari.Add(new Kilometretasi { Ad = "Mağaza yayını", Tarih = bugun.AddDays(12) });

        // (proje, başlık, atanan, bitiş günü farkı, durum sırası: 0 yapılacak ... 3 tamamlandı)
        Gorev(dumen, "Giriş ekranını tasarla", ben, -2, 1);
        Gorev(dumen, "Proje formunu yaz", ben, 1, 1);
        Gorev(dumen, "Kanban panosu", ben, 4, 0);
        Gorev(dumen, "Rapor şablonu", ben, 9, 0);
        Gorev(dumen, "Ekran taslakları", ben, -5, 3);
        Gorev(dumen, "Veritabanı şeması", ali, -20, 3);
        Gorev(dumen, "Yetki yönetimi", ali, 6, 2);
        Gorev(web, "Ana sayfa taslağı", ayse, 3, 1);
        Gorev(web, "İçerik girişi", ben, 14, 0);
        Gorev(web, "Test planı", veli, -4, 3);
        Gorev(mobil, "Bildirim ekranı", ben, -1, 1);
        Gorev(mobil, "Çevrimdışı mod", ali, 5, 1);
        Gorev(mobil, "Kullanıcı testleri", veli, 7, 0);

        await db.SaveChangesAsync(ct);
        return true;

        Kullanici Kisi(string ad, string kullaniciAdi, string unvan, Rol rol)
        {
            var k = new Kullanici
            {
                AdSoyad = ad, KullaniciAdi = kullaniciAdi, Eposta = $"{kullaniciAdi}@dumen.local", Unvan = unvan,
            };
            k.SifreHash = hasher.HashPassword(k, OrnekSifre);
            k.Roller.Add(rol);
            return k;
        }

        Proje Proje(Portfoy p, Kullanici sahip, string kod, string ad, ProjeDurumu durum, DateTime bas, DateTime bit,
            (Kullanici, Kullanici, Kullanici) uyeler)
        {
            var proje = new Proje
            {
                Kod = Onek + kod, Ad = ad, Portfoy = p, Sahibi = sahip, Durum = durum,
                BaslangicTarihi = bas, BitisTarihi = bit,
            };
            Sorgular.VarsayilanDurumlariEkle(proje);
            foreach (var u in new[] { uyeler.Item1, uyeler.Item2, uyeler.Item3 })
                proje.Uyeler.Add(new ProjeUyesi { Kullanici = u, ProjeRolu = u == sahip ? ProjeRolu.Yonetici : ProjeRolu.Uye });
            return proje;
        }

        void Gorev(Proje proje, string baslik, Kullanici atanan, int bitisGunu, int durumSirasi)
        {
            var durum = proje.Durumlar.Single(d => d.Sira == durumSirasi);
            var gorev = new Gorev
            {
                Baslik = baslik, Atanan = atanan, Durum = durum,
                BaslangicTarihi = bugun.AddDays(bitisGunu - 7), BitisTarihi = bugun.AddDays(bitisGunu),
                IlerlemeYuzde = durumSirasi == 3 ? 100 : durumSirasi * 30,
                Oncelik = bitisGunu < 0 ? Oncelik.Yuksek : Oncelik.Normal,
            };
            // Yapılacak dışındaki görevler "güncellenmiş" görünsün (son etkinlik ve bu hafta biten için)
            if (durumSirasi > 0)
            {
                // Tamamlananlar "az önce" bitmiş olsun ki hangi gün olursa olsun "bu hafta biten" dolu görünsün
                var sayac = ++guncellemeSayaci;
                gorev.GuncellemeTarihi = durumSirasi == 3
                    ? DateTime.Now.AddMinutes(-20 * sayac)
                    : DateTime.Now.AddHours(-3 * sayac);
                gorev.GuncelleyenId = atanan.Id;
            }
            proje.Gorevler.Add(gorev);
        }
    }
}
