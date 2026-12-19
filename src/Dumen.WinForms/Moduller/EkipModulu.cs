using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Moduller;

/// <summary>
/// Ekip ekranı: üstte ekibin adı ve davet kodu; altında Üyeler, İstekler, Alt ekipler ve Roller sekmeleri.
/// Her işlem yalnızca yetkisi olana gösterilir.
/// </summary>
public sealed class EkipModulu : XtraUserControl, IYenilenebilir
{
    private enum Sekme { Uyeler, Istekler, AltEkipler, Roller }

    private readonly IEkipServisi _ekip;
    private readonly IOturum _oturum;
    private readonly Panel _ust = new() { Dock = DockStyle.Top, Height = 150, BackColor = Marka.Zemin, Padding = new Padding(32, 24, 32, 0) };
    private readonly LabelControl _lblAd = Yazi.Olustur("Ekip", Marka.Kalin(20f), Marka.Bordo);
    private readonly LabelControl _lblAlt = Yazi.Olustur("", Marka.Yazi(10.5f), Marka.SoluMetin);
    private readonly KartPanel _kodKarti = new() { Size = new Size(330, 92), Anchor = AnchorStyles.Top | AnchorStyles.Right };
    private readonly LabelControl _lblKod = Yazi.Olustur("", Marka.Kalin(18f), Marka.Yesil);
    private readonly FiltreSeridi _sekmeler = new();
    private readonly XtraScrollableControl _liste = new() { Dock = DockStyle.Fill, BackColor = Marka.Zemin, Padding = new Padding(32, 8, 32, 24) };
    private Sekme _sekme = Sekme.Uyeler;
    private EkipDetayDto? _veri;

    public EkipModulu(IEkipServisi ekip, IOturum oturum)
    {
        _ekip = ekip;
        _oturum = oturum;
        BackColor = Marka.Zemin;
        Kur();
    }

    private bool Yetki(string kod) => _oturum.YetkisiVarMi(kod);

    private void Kur()
    {
        _lblAd.Location = new Point(32, 22);
        _lblAd.Cursor = Yetki(Yetkiler.EkipAyarYonet) ? Cursors.Hand : Cursors.Default;
        _lblAd.Click += async (_, _) => await AdDegistirAsync();
        _lblAlt.Location = new Point(34, 64);

        var kodBaslik = Yazi.Olustur("DAVET KODU", Marka.Kalin(8.5f), Marka.SoluMetin);
        kodBaslik.Location = new Point(18, 12);
        _lblKod.Location = new Point(16, 34);
        var kopyala = Dugme.Baglanti("Kopyala", Marka.Yesil, KoduKopyala);
        kopyala.Location = new Point(190, 44);
        _kodKarti.Controls.AddRange([kodBaslik, _lblKod, kopyala]);
        if (Yetki(Yetkiler.EkipAyarYonet))
        {
            var yenile = Dugme.Baglanti("Yenile", Marka.SoluMetin, async () => await KoduYenileAsync());
            yenile.Location = new Point(262, 44);
            new ToolTip().SetToolTip(yenile, "Yeni bir kod üretir. Eski kod artık çalışmaz.");
            _kodKarti.Controls.Add(yenile);
        }

        _sekmeler.Ekle("Üyeler", Sekme.Uyeler);
        if (Yetki(Yetkiler.UyeOnayla)) _sekmeler.Ekle("İstekler", Sekme.Istekler);
        _sekmeler.Ekle("Alt ekipler", Sekme.AltEkipler);
        if (Yetki(Yetkiler.RolYonet)) _sekmeler.Ekle("Roller", Sekme.Roller);
        _sekmeler.Location = new Point(32, 106);
        _sekmeler.Secildi += d => { _sekme = (Sekme)d; Diz(); };

        var ayril = Dugme.Baglanti("Ekipten ayrıl", Marka.Bordo, async () => await AyrilAsync(), altiCizili: false);
        ayril.Appearance.Font = Marka.Kalin(9.5f);
        _ust.Controls.AddRange([_lblAd, _lblAlt, _kodKarti, _sekmeler, ayril]);
        _ust.Resize += (_, _) => ayril.Location = new Point(_ust.Width - 32 - TextRenderer.MeasureText(ayril.Text, ayril.Appearance.Font).Width, 116);
        _ust.Resize += (_, _) => _kodKarti.Location = new Point(_ust.Width - _kodKarti.Width - 32, 20);
        _liste.Resize += (_, _) => SatirGenisligi();
        Controls.Add(_liste);
        Controls.Add(_ust);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Yenile();
    }

    /// <summary>İstekler sekmesini açar (katılma bildiriminden gelince).</summary>
    public void IstekleriGoster()
    {
        if (!Yetki(Yetkiler.UyeOnayla)) return;
        _sekme = Sekme.Istekler;
        _sekmeler.Sec(_sekme);
        Diz();
    }

    public async void Yenile()
    {
        try
        {
            _veri = await _ekip.GetirAsync();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
            return;
        }
        _lblAd.Text = _veri.Ad + (Yetki(Yetkiler.EkipAyarYonet) ? "  ✎" : "");
        _lblAlt.Text = $"{_veri.Uyeler.Count} üye · {_veri.AltEkipler.Count} alt ekip · Senin rolün: {_oturum.RolAdi}";
        _lblKod.Text = _veri.DavetKodu;
        _sekmeler.MetinDegistir(Sekme.Istekler, _veri.Istekler.Count > 0 ? $"İstekler ({_veri.Istekler.Count})" : "İstekler");
        Diz();
        if (FindForm() is AnaForm ana) _ = ana.RozetleriGuncelleAsync();
    }

    // ---------- Listeler ----------

    private void Diz()
    {
        if (_veri is null) return;
        _liste.SuspendLayout();
        foreach (Control c in _liste.Controls.Cast<Control>().ToList()) c.Dispose();
        _liste.Controls.Clear();

        var satirlar = _sekme switch
        {
            Sekme.Istekler => IstekSatirlari(),
            Sekme.AltEkipler => AltEkipSatirlari(),
            Sekme.Roller => RolSatirlari(),
            _ => UyeSatirlari(),
        };
        var y = 8;
        foreach (var s in satirlar)
        {
            s.Location = new Point(32, y);
            _liste.Controls.Add(s);
            y += s.Height + 8;
        }
        _liste.ResumeLayout();
        SatirGenisligi();
    }

    private void SatirGenisligi()
    {
        var w = Math.Max(560, _liste.ClientSize.Width - 64);
        foreach (Control c in _liste.Controls) c.Width = c is LabelControl ? c.Width : w;
    }

    private IEnumerable<Control> UyeSatirlari()
    {
        var yonet = Yetki(Yetkiler.UyeYonet);
        foreach (var u in _veri!.Uyeler)
        {
            var satir = new Satir(u.AdSoyad + (u.BenMiyim ? "  (sen)" : ""), u.Eposta, u.AdSoyad);
            satir.Etiket(u.RolAdi ?? "Rol yok", Marka.YesilAcik, Marka.Yesil);
            satir.Etiket(u.AltEkipAdi ?? "Alt ekip yok", u.AltEkipAdi is null ? Marka.KremAcik : Marka.KiremitAcik,
                u.AltEkipAdi is null ? Marka.SoluMetin : Marka.Kiremit);
            if (yonet)
            {
                var menu = UyeMenusu(u);
                satir.Islem("Düzenle ▾", Marka.Yesil, () => menu.Show(satir, new Point(satir.Width - 220, satir.Height - 4)));
                satir.ContextMenuStrip = menu;
            }
            yield return satir;
        }
    }

    private ContextMenuStrip UyeMenusu(UyeDto u)
    {
        var menu = new ContextMenuStrip { Font = Marka.Yazi(10f) };
        var rol = new ToolStripMenuItem("Rolünü değiştir");
        foreach (var r in _veri!.Roller)
            rol.DropDownItems.Add(new ToolStripMenuItem(r.Ad, null, async (_, _) =>
                await Islem(() => _ekip.UyeyiGuncelleAsync(u.UyelikId, r.Id, u.AltEkipId), $"{u.AdSoyad} artık {r.Ad}."))
                { Checked = r.Id == u.RolId });
        var alt = new ToolStripMenuItem("Alt ekibe ata");
        alt.DropDownItems.Add(new ToolStripMenuItem("Alt ekip yok", null, async (_, _) =>
            await Islem(() => _ekip.UyeyiGuncelleAsync(u.UyelikId, u.RolId, null), $"{u.AdSoyad} alt ekipten çıkarıldı."))
            { Checked = u.AltEkipId is null });
        foreach (var a in _veri.AltEkipler)
            alt.DropDownItems.Add(new ToolStripMenuItem(a.Ad, null, async (_, _) =>
                await Islem(() => _ekip.UyeyiGuncelleAsync(u.UyelikId, u.RolId, a.Id), $"{u.AdSoyad} → {a.Ad}"))
                { Checked = a.Id == u.AltEkipId });
        menu.Items.AddRange([rol, alt]);
        if (!u.BenMiyim)
        {
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Ekipten çıkar", null, async (_, _) =>
            {
                if (XtraMessageBox.Show(this, $"{u.AdSoyad} ekipten çıkarılsın mı? Üzerindeki görevler atanmamış olarak kalır.",
                        "Ekipten çıkar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    await Islem(() => _ekip.UyeyiCikarAsync(u.UyelikId), $"{u.AdSoyad} ekipten çıkarıldı.");
            }) { ForeColor = Marka.Bordo });
        }
        return menu;
    }

    private IEnumerable<Control> IstekSatirlari()
    {
        if (_veri!.Istekler.Count == 0)
        {
            yield return Bos("Bekleyen katılma isteği yok.", $"Arkadaşların sağ üstteki {_veri.DavetKodu} koduyla katılma isteği gönderebilir.");
            yield break;
        }
        var varsayilanRol = _veri.Roller.Where(r => !r.YoneticiRoluMu).OrderByDescending(r => r.Kapsam).FirstOrDefault();
        foreach (var i in _veri.Istekler)
        {
            var satir = new Satir(i.AdSoyad, $"{i.Eposta} · {i.Tarih:d MMM HH:mm}", i.AdSoyad) { Height = 76 };
            var rol = Secici(_veri.Roller.Select(r => (r.Id, r.Ad)), varsayilanRol?.Id, 120);
            var alt = Secici(_veri.AltEkipler.Select(a => (a.Id, a.Ad)), null, 120, "Alt ekip yok");
            satir.Kontrol(rol);
            satir.Kontrol(alt);
            satir.Islem("Reddet", Marka.Bordo, async () =>
                await Islem(() => _ekip.IstegiYanitlaAsync(i.UyelikId, false), $"{i.AdSoyad} isteği reddedildi."));
            satir.Dugme("Onayla", async () =>
                await Islem(() => _ekip.IstegiYanitlaAsync(i.UyelikId, true, rol.EditValue as int?, alt.EditValue as int?),
                    $"{i.AdSoyad} ekibe katıldı."));
            yield return satir;
        }
    }

    private IEnumerable<Control> AltEkipSatirlari()
    {
        var yonet = Yetki(Yetkiler.AltEkipYonet);
        if (yonet)
            yield return EkleSatiri("＋ Alt ekip ekle", async () =>
            {
                var ad = XtraInputBox.Show(FindForm(), "Alt ekibin adı (ör. Tasarım, Yazılım):", "Alt ekip ekle", "");
                if (!string.IsNullOrWhiteSpace(ad))
                    await Islem(() => _ekip.AltEkipKaydetAsync(0, ad), $"\"{ad.Trim()}\" alt ekibi eklendi.");
            });
        if (_veri!.AltEkipler.Count == 0)
            yield return Bos("Henüz alt ekip yok.", "Büyük ekipleri Tasarım, Yazılım gibi alt ekiplere bölüp her birine bir Ekip Lideri atayabilirsin.");
        foreach (var a in _veri.AltEkipler)
        {
            var alt = $"{a.UyeSayisi} üye" + (a.Liderler.Count > 0 ? " · Lider: " + string.Join(", ", a.Liderler) : " · Lider atanmamış");
            var satir = new Satir(a.Ad, alt, null);
            if (yonet)
            {
                satir.Islem("Sil", Marka.Bordo, async () =>
                {
                    if (XtraMessageBox.Show(this, $"\"{a.Ad}\" alt ekibi silinsin mi? Üyeleri ekipte kalır, yalnızca bu alt ekipten çıkarlar.",
                            "Alt ekibi sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        await Islem(() => _ekip.AltEkipSilAsync(a.Id), $"\"{a.Ad}\" silindi.");
                });
                satir.Islem("Yeniden adlandır", Marka.Yesil, async () =>
                {
                    var ad = XtraInputBox.Show(FindForm(), "Yeni ad:", "Alt ekibi yeniden adlandır", a.Ad);
                    if (!string.IsNullOrWhiteSpace(ad) && ad.Trim() != a.Ad)
                        await Islem(() => _ekip.AltEkipKaydetAsync(a.Id, ad), "Ad değiştirildi.");
                });
            }
            yield return satir;
        }
    }

    private IEnumerable<Control> RolSatirlari()
    {
        yield return EkleSatiri("＋ Rol ekle", async () =>
        {
            using var f = new RolDuzenleFormu();
            if (f.ShowDialog(FindForm()) == DialogResult.OK && f.Sonuc is { } r)
                await Islem(() => _ekip.RolKaydetAsync(r), $"\"{r.Ad}\" rolü eklendi.");
        });
        foreach (var r in _veri!.Roller)
        {
            var sayi = r.YoneticiRoluMu ? Yetkiler.Tumu.Count : r.Yetkiler.Count;
            var satir = new Satir(r.Ad, $"{RolDuzenleFormu.KapsamMetni(r.Kapsam)} · {sayi} yetki · {r.UyeSayisi} kişi", null);
            if (!r.YoneticiRoluMu)
                satir.Islem("Sil", Marka.Bordo, async () =>
                {
                    if (r.UyeSayisi > 0)
                    {
                        XtraMessageBox.Show(this, $"Bu rolde {r.UyeSayisi} kişi var. Önce onlara başka bir rol ver.", "Rolü sil",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (XtraMessageBox.Show(this, $"\"{r.Ad}\" rolü silinsin mi?", "Rolü sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        await Islem(() => _ekip.RolSilAsync(r.Id), $"\"{r.Ad}\" rolü silindi.");
                });
            satir.Islem("Düzenle", Marka.Yesil, async () =>
            {
                using var f = new RolDuzenleFormu(new RolTaslakDto(r.Id, r.Ad, r.Kapsam, r.Yetkiler, r.YoneticiRoluMu));
                if (f.ShowDialog(FindForm()) == DialogResult.OK && f.Sonuc is { } yeni)
                    await Islem(() => _ekip.RolKaydetAsync(yeni), "Rol kaydedildi.");
            });
            yield return satir;
        }
    }

    // ---------- İşlemler ----------

    private async Task Islem(Func<Task> islem, string bildirim)
    {
        try
        {
            await islem();
            if (FindForm() is { } f) Bildirim.Goster(f, bildirim);
            Yenile();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private async Task AyrilAsync()
    {
        var ben = _veri?.Uyeler.FirstOrDefault(u => u.BenMiyim);
        if (ben is null) return;
        if (XtraMessageBox.Show(this, $"\"{_veri!.Ad}\" ekibinden ayrılmak istediğine emin misin? Tekrar katılmak için davet kodu ve onay gerekir.",
                "Ekipten ayrıl", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            await _ekip.UyeyiCikarAsync(ben.UyelikId);
            if (FindForm() is AnaForm ana) ana.EkiptenAyrildi();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private void KoduKopyala()
    {
        if (_veri is null) return;
        Clipboard.SetText(_veri.DavetKodu);
        if (FindForm() is { } f) Bildirim.Goster(f, $"{_veri.DavetKodu} kopyalandı. Arkadaşlarına gönderebilirsin.");
    }

    private async Task KoduYenileAsync()
    {
        if (XtraMessageBox.Show(this, "Yeni bir davet kodu üretilsin mi? Eski kod artık çalışmaz, bekleyen istekler etkilenmez.",
                "Davet kodu", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await Islem(() => _ekip.DavetKodunuYenileAsync(), "Yeni davet kodu üretildi.");
    }

    private async Task AdDegistirAsync()
    {
        if (!Yetki(Yetkiler.EkipAyarYonet) || _veri is null) return;
        var ad = XtraInputBox.Show(FindForm(), "Ekibin yeni adı:", "Ekibi yeniden adlandır", _veri.Ad);
        if (!string.IsNullOrWhiteSpace(ad) && ad.Trim() != _veri.Ad)
            await Islem(() => _ekip.AdDegistirAsync(ad), "Ekibin adı değiştirildi.");
    }

    // ---------- Yardımcılar ----------

    private static ImageComboBoxEdit Secici(IEnumerable<(int Id, string Ad)> ogeler, int? secili, int genislik, string? bos = null)
    {
        var c = new ImageComboBoxEdit { Width = genislik };
        c.Properties.Appearance.Font = Marka.Yazi(9.5f);
        c.Properties.Appearance.Options.UseFont = true;
        if (bos is not null) c.Properties.Items.Add(new ImageComboBoxItem(bos, null));
        foreach (var (id, ad) in ogeler) c.Properties.Items.Add(new ImageComboBoxItem(ad, (object)id));
        c.EditValue = secili is { } s ? s : null;
        if (secili is null && bos is null && c.Properties.Items.Count > 0) c.SelectedIndex = 0;
        return c;
    }

    private static Control Bos(string baslik, string aciklama)
    {
        var k = new KartPanel { Height = 96 };
        var b = Yazi.Olustur(baslik, Marka.Kalin(11f), Marka.Metin);
        b.Location = new Point(22, 20);
        var a = Yazi.Olustur(aciklama, Marka.Yazi(10f), Marka.SoluMetin);
        a.Location = new Point(22, 52);
        k.Controls.AddRange([b, a]);
        return k;
    }

    private static Control EkleSatiri(string metin, Action tikla)
    {
        var k = new KartPanel { Height = 48, KartZemini = Marka.Zemin, Cursor = Cursors.Hand };
        var l = Dugme.Baglanti(metin, Marka.Yesil, tikla, altiCizili: false);
        l.Appearance.Font = Marka.Kalin(10.5f);
        l.Location = new Point(20, 13);
        k.Controls.Add(l);
        k.Click += (_, _) => tikla();
        return k;
    }

    /// <summary>Avatar (isteğe bağlı), başlık, alt yazı, renkli etiketler ve sağa yaslı işlemler taşıyan liste satırı.</summary>
    private sealed class Satir : KartPanel
    {
        private readonly string? _avatar;
        private readonly string _baslik, _alt;
        private readonly List<(string Metin, Color Zemin, Color Yazi)> _etiketler = [];
        private readonly List<Control> _sag = [];

        public Satir(string baslik, string alt, string? avatar)
        {
            (_baslik, _alt, _avatar) = (baslik, alt, avatar);
            Height = 68;
            Layout += (_, _) => Yerlestir();
        }

        public void Etiket(string metin, Color zemin, Color yazi) => _etiketler.Add((metin, zemin, yazi));

        public void Islem(string metin, Color renk, Action tikla)
        {
            var l = Arayuz.Dugme.Baglanti(metin, renk, tikla, altiCizili: false);
            l.Appearance.Font = Marka.Kalin(9.5f);
            Ekle(l);
        }

        public void Dugme(string metin, Action tikla)
        {
            var b = Arayuz.Dugme.Birincil(metin, 96, 32);
            b.Click += (_, _) => tikla();
            Ekle(b);
        }

        public void Kontrol(Control c) => Ekle(c);

        private void Ekle(Control c)
        {
            _sag.Add(c);
            Controls.Add(c);
        }

        private void Yerlestir()
        {
            var x = Width - 20;
            for (var i = _sag.Count - 1; i >= 0; i--)
            {
                var c = _sag[i];
                var w = c is LabelControl l ? TextRenderer.MeasureText(l.Text, l.Appearance.Font).Width : c.Width;
                x -= w;
                c.Location = new Point(x, (Height - c.Height) / 2);
                x -= 16;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var x = 20;
            if (_avatar is not null)
            {
                Cizim.Avatar(g, new Rectangle(18, (Height - 38) / 2, 38, 38), _avatar);
                x = 70;
            }
            using var b = Marka.Kalin(10.5f);
            using var a = Marka.Yazi(9.5f);
            var ust = Height / 2 - 20;
            // Yazılar sağdaki kontrollerin altına girmesin
            var genislik = Math.Max(40, (_sag.Count > 0 ? _sag.Min(c => c.Left) - 12 : Width - 20) - x);
            TextRenderer.DrawText(g, _baslik, b, new Rectangle(x, ust, genislik, 22), Marka.Metin, TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, _alt, a, new Rectangle(x, ust + 22, genislik, 20), Marka.SoluMetin, TextFormatFlags.EndEllipsis);
            var ex = x + Math.Max(260, TextRenderer.MeasureText(_baslik, b).Width + 24);
            ex = Math.Max(ex, x + TextRenderer.MeasureText(_alt, a).Width + 24);
            using var f = Marka.Kalin(8.5f);
            foreach (var (metin, zemin, yazi) in _etiketler)
                ex += Cizim.Etiket(g, metin, f, new Point(ex, (Height - 22) / 2), zemin, yazi) + 8;
        }
    }
}
