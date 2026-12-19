using DevExpress.XtraEditors;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.Infrastructure.Servisler;
using Dumen.WinForms.Arayuz;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Ekibi olmayan kullanıcının ilk ekranı: "Ekip kur" ya da "Koda katıl". Katılma isteği gönderildiyse
/// onay bekleniyor ekranı gösterilir ve durum kendiliğinden yoklanır.
/// Ekibe girildiğinde OK, "Çıkış yap" seçilirse Abort, vazgeçilirse Cancel döner.
/// </summary>
public sealed class EkipBaslangicFormu : XtraForm
{
    private readonly IEkipServisi _ekip;
    private readonly IOturum _oturum;
    /// <summary>Kullanıcının hiç ekibi yoksa true: vazgeçmek yerine çıkış yapabilir.</summary>
    private readonly bool _ilkGiris;

    private readonly KartPanel _kart = new() { Size = new Size(560, 600) };
    private readonly System.Windows.Forms.Timer _yokla = new() { Interval = 20_000 };
    private readonly List<RolTaslakDto> _roller = [.. EkipServisi.VarsayilanTaslaklar()];
    private BekleyenIstekDto? _bekleyen;

    /// <summary>Ekip menüsünden açılınca doğrudan gösterilecek adım: "kur" ya da "katil".</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? Adim { get; set; }

    public EkipBaslangicFormu(IEkipServisi ekip, IOturum oturum, bool ilkGiris = true)
    {

        IconOptions.Icon = Marka.Simgesi;
        _ekip = ekip;
        _oturum = oturum;
        _ilkGiris = ilkGiris;
        Text = "Dümen - Ekip";
        ClientSize = new Size(720, 760);
        MinimumSize = new Size(640, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Marka.Zemin;
        Controls.Add(_kart);
        Resize += (_, _) => Ortala();
        _yokla.Tick += async (_, _) => await DurumuKontrolEtAsync(sessiz: true);
        FormClosed += (_, _) => _yokla.Dispose();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            _bekleyen = _ilkGiris ? await _ekip.BekleyenIstegimAsync() : null;
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
        if (Adim == "kur") KurGoster();
        else if (Adim == "katil") KatilGoster();
        else if (_bekleyen is not null) BekliyorGoster();
        else SecimGoster();
    }

    private void Ortala() =>
        _kart.Location = new Point((ClientSize.Width - _kart.Width) / 2, Math.Max(16, (ClientSize.Height - _kart.Height) / 2));

    private void Yenile(int yukseklik, params Control[] kontroller)
    {
        _yokla.Stop();
        AcceptButton = null;
        _kart.SuspendLayout();
        foreach (Control c in _kart.Controls.Cast<Control>().ToList()) c.Dispose();
        _kart.Controls.Clear();
        _kart.Height = yukseklik;
        _kart.Controls.AddRange(kontroller);
        _kart.ResumeLayout();
        Ortala();
    }

    // ---------- Seçim ----------

    private void SecimGoster()
    {
        var baslik = Baslik("Nasıl başlamak istersin?", 36);
        var alt = AltYazi(_ilkGiris
            ? $"Hoş geldin {_oturum.AdSoyad}! Dümen'i kullanmak için bir ekipte olman gerekiyor."
            : "Yeni bir ekip kurabilir ya da başka bir ekibe katılabilirsin.", 84);

        var kur = new SecenekKarti("\uE716", "Ekip kur", "Kendi ekibini oluştur, rolleri belirle ve arkadaşlarını davet koduyla çağır.")
            { Location = new Point(36, 136), Size = new Size(488, 116) };
        kur.Click += (_, _) => KurGoster();
        var katil = new SecenekKarti("\uE8FA", "Koda katıl", "Ekip yöneticisinden aldığın kodu gir. Yönetici onaylayınca ekibe girersin.")
            { Location = new Point(36, 268), Size = new Size(488, 116) };
        katil.Click += (_, _) => KatilGoster();

        var cik = Dugme.Baglanti(_ilkGiris ? "Çıkış yap" : "Vazgeç", Marka.SoluMetin, Bitir(_ilkGiris ? DialogResult.Abort : DialogResult.Cancel));
        cik.Location = new Point((_kart.Width - TextRenderer.MeasureText(cik.Text, cik.Appearance.Font).Width) / 2, 410);
        Yenile(460, baslik, alt, kur, katil, cik);
    }

    // ---------- Katıl ----------

    private void KatilGoster()
    {
        var baslik = Baslik("Ekibe katıl", 36);
        var alt = AltYazi("Ekip yöneticisinden aldığın davet kodunu yaz. Ör. DMN-4K7P9XWB", 84);
        var kod = new TextEdit { Location = new Point(36, 136) };
        kod.Properties.AutoHeight = false;
        kod.Size = new Size(488, 52);
        kod.Properties.Appearance.Font = Marka.Kalin(18f);
        kod.Properties.Appearance.Options.UseFont = true;
        kod.Properties.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        kod.Properties.Appearance.Options.UseTextOptions = true;
        kod.Properties.CharacterCasing = CharacterCasing.Upper;
        kod.Properties.MaxLength = 16;
        kod.Properties.NullValuePrompt = "DMN-________";
        kod.Properties.NullValuePromptShowForEmptyValue = true;

        var hata = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.Bordo);
        hata.Location = new Point(36, 196);
        var gonder = Dugme.Birincil("İstek gönder", 488, 46);
        gonder.Location = new Point(36, 228);
        gonder.Click += async (_, _) =>
        {
            hata.Text = "";
            gonder.Enabled = false;
            try
            {
                var ekipAdi = await _ekip.KatilAsync(kod.Text);
                if (_ilkGiris)
                {
                    _bekleyen = await _ekip.BekleyenIstegimAsync();
                    BekliyorGoster();
                }
                else
                {
                    XtraMessageBox.Show(this, $"\"{ekipAdi}\" ekibine katılma isteğin gönderildi. Onaylanınca üstteki ekip menüsünden o ekibe geçebilirsin.",
                        "İstek gönderildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Bitir(DialogResult.Cancel)();
                }
            }
            catch (ArgumentException ex)
            {
                hata.Text = ex.Message;
            }
            catch (Exception ex)
            {
                Program.HataGoster(ex);
            }
            finally
            {
                if (!gonder.IsDisposed) gonder.Enabled = true;
            }
        };
        var geri = Adim is null ? GeriBaglantisi(300) : VazgecBaglantisi(300);
        Yenile(350, baslik, alt, kod, hata, gonder, geri);
        AcceptButton = gonder;
        kod.Focus();
    }

    // ---------- Onay bekleniyor ----------

    private void BekliyorGoster()
    {
        if (_bekleyen is null) { SecimGoster(); return; }
        var simge = new SecenekKarti("\uE823", "", "") { Location = new Point(244, 32), Size = new Size(72, 72), SadeceSimge = true };
        var baslik = Baslik("Onay bekleniyor", 120);
        var alt = AltYazi($"\"{_bekleyen.EkipAdi}\" ekibine katılma isteğin gönderildi. Ekibin yöneticisi onayladığında " +
                          "buradan doğrudan ekibe gireceksin. Bu ekran kendini yeniler.", 166, 72);
        var kontrol = Dugme.Birincil("Durumu kontrol et", 488, 46);
        kontrol.Location = new Point(36, 252);
        kontrol.Click += async (_, _) => await DurumuKontrolEtAsync(sessiz: false);
        var geriCek = Dugme.Ikincil("İsteği geri çek", 488, 42);
        geriCek.Location = new Point(36, 308);
        geriCek.Click += async (_, _) =>
        {
            try
            {
                await _ekip.IstegiGeriCekAsync(_bekleyen.UyelikId);
                _bekleyen = null;
                SecimGoster();
            }
            catch (Exception ex) { Program.HataGoster(ex); }
        };
        var cik = Dugme.Baglanti("Çıkış yap", Marka.SoluMetin, Bitir(DialogResult.Abort));
        cik.Location = new Point((_kart.Width - TextRenderer.MeasureText(cik.Text, cik.Appearance.Font).Width) / 2, 372);
        Yenile(420, simge, baslik, alt, kontrol, geriCek, cik);
        _yokla.Start();
    }

    private async Task DurumuKontrolEtAsync(bool sessiz)
    {
        try
        {
            await _ekip.OturumuYenileAsync();
            if (_oturum.EkipId is not null)
            {
                Bitir(DialogResult.OK)();
                return;
            }
            var bekleyen = await _ekip.BekleyenIstegimAsync();
            if (bekleyen is null)
            {
                _yokla.Stop();
                XtraMessageBox.Show(this, "İsteğin kabul edilmedi. Kodu kontrol edip yeniden deneyebilir ya da kendi ekibini kurabilirsin.",
                    "Dümen", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _bekleyen = null;
                SecimGoster();
            }
            else if (!sessiz)
                Bildirim.Goster(this, "Henüz onaylanmadı.");
        }
        catch (Exception ex)
        {
            if (!sessiz) Program.HataGoster(ex);
        }
    }

    // ---------- Ekip kur ----------

    private void KurGoster()
    {
        var baslik = Baslik("Ekibini kur", 28);
        var adEtiket = Etiket("Ekibin adı", 36, 80);
        var ad = new TextEdit { Location = new Point(36, 102) };
        ad.Properties.AutoHeight = false;
        ad.Size = new Size(488, 40);
        ad.Properties.Padding = new Padding(8, 0, 4, 0);
        ad.Properties.Appearance.Font = Marka.Yazi(11f);
        ad.Properties.Appearance.Options.UseFont = true;
        ad.Properties.NullValuePrompt = "Ör. Bilgisayar Kulübü, 3B Proje Grubu";
        ad.Properties.NullValuePromptShowForEmptyValue = true;

        var rolEtiket = Etiket("Roller", 36, 158);
        var rolAciklama = Yazi.Olustur("Hazır rollerle başlayabilir, değiştirebilir ya da kendi rollerini ekleyebilirsin.", Marka.Yazi(9.5f), Marka.SoluMetin);
        rolAciklama.Location = new Point(36, 180);
        var liste = new XtraScrollableControl { Location = new Point(36, 206), Size = new Size(488, 252), BackColor = Marka.KremAcik };
        RolleriDiz(liste);
        var ekle = Dugme.Baglanti("＋ Rol ekle", Marka.Yesil, () =>
        {
            using var f = new RolDuzenleFormu();
            if (f.ShowDialog(this) == DialogResult.OK && f.Sonuc is { } r)
            {
                if (_roller.Any(x => string.Equals(x.Ad, r.Ad, StringComparison.CurrentCultureIgnoreCase)))
                    XtraMessageBox.Show(this, "Bu adda bir rol zaten var.", "Rol ekle", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                {
                    _roller.Add(r);
                    RolleriDiz(liste);
                }
            }
        });
        ekle.Location = new Point(36, 466);

        var hata = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.Bordo);
        hata.Location = new Point(36, 494);
        var kur = Dugme.Birincil("Ekibi kur", 488, 46);
        kur.Location = new Point(36, 518);
        kur.Click += async (_, _) =>
        {
            hata.Text = "";
            kur.Enabled = false;
            try
            {
                await _ekip.KurAsync(ad.Text, _roller);
                Bitir(DialogResult.OK)();
            }
            catch (ArgumentException ex) { hata.Text = ex.Message; }
            catch (Exception ex) { Program.HataGoster(ex); }
            finally { if (!kur.IsDisposed) kur.Enabled = true; }
        };
        var geri = Adim is null ? GeriBaglantisi(576) : VazgecBaglantisi(576);
        Yenile(620, baslik, adEtiket, ad, rolEtiket, rolAciklama, liste, ekle, hata, kur, geri);
        AcceptButton = kur;
        ad.Focus();
    }

    private void RolleriDiz(XtraScrollableControl liste)
    {
        foreach (Control c in liste.Controls.Cast<Control>().ToList()) c.Dispose();
        liste.Controls.Clear();
        var y = 0;
        foreach (var rol in _roller.ToList())
        {
            var satir = new RolSatiri(rol) { Location = new Point(0, y), Width = liste.Width - 22 };
            satir.Duzenle += () =>
            {
                using var f = new RolDuzenleFormu(rol);
                if (f.ShowDialog(this) == DialogResult.OK && f.Sonuc is { } yeni)
                {
                    _roller[_roller.IndexOf(rol)] = yeni;
                    RolleriDiz(liste);
                }
            };
            satir.Kaldir += () =>
            {
                _roller.Remove(rol);
                RolleriDiz(liste);
            };
            liste.Controls.Add(satir);
            y += satir.Height + 6;
        }
    }

    // ---------- Yardımcılar ----------

    private Action Bitir(DialogResult sonuc) => () =>
    {
        _yokla.Stop();
        DialogResult = sonuc;
        Close();
    };

    private LabelControl VazgecBaglantisi(int y)
    {
        var l = Dugme.Baglanti("Vazgeç", Marka.SoluMetin, Bitir(DialogResult.Cancel), altiCizili: false);
        l.Location = new Point((_kart.Width - TextRenderer.MeasureText(l.Text, l.Appearance.Font).Width) / 2, y);
        return l;
    }

    private LabelControl GeriBaglantisi(int y)
    {
        var geri = Dugme.Baglanti("‹ Geri", Marka.SoluMetin, SecimGoster, altiCizili: false);
        geri.Location = new Point((_kart.Width - TextRenderer.MeasureText(geri.Text, geri.Appearance.Font).Width) / 2, y);
        return geri;
    }

    private LabelControl Baslik(string metin, int y)
    {
        var l = Yazi.Olustur(metin, Marka.Kalin(18f), Marka.Bordo);
        l.Location = new Point((_kart.Width - TextRenderer.MeasureText(metin, l.Appearance.Font).Width) / 2, y);
        return l;
    }

    private LabelControl AltYazi(string metin, int y, int yukseklik = 40)
    {
        var l = Yazi.Olustur(metin, Marka.Yazi(10.5f), Marka.SoluMetin);
        l.AutoSizeMode = LabelAutoSizeMode.None;
        l.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        l.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        l.Appearance.Options.UseTextOptions = true;
        l.SetBounds(36, y, 488, yukseklik);
        return l;
    }

    private static LabelControl Etiket(string metin, int x, int y)
    {
        var l = Yazi.Olustur(metin, Marka.Kalin(9.5f), Marka.Metin);
        l.Location = new Point(x, y);
        return l;
    }

    /// <summary>Simgeli, başlıklı ve açıklamalı tıklanabilir büyük seçenek kartı.</summary>
    private sealed class SecenekKarti : Control
    {
        private readonly string _simge, _baslik, _aciklama;
        private bool _uzerinde;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool SadeceSimge { get; set; }

        public SecenekKarti(string simge, string baslik, string aciklama)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            (_simge, _baslik, _aciklama) = (simge, baslik, aciklama);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (SadeceSimge)
            {
                Cursor = Cursors.Default;
                Cizim.YuvarlakDoldur(g, new RectangleF(0, 0, Width - 1, Height - 1), Width / 2f, Marka.YesilAcik);
                using var s = Marka.Simge(26f);
                TextRenderer.DrawText(g, _simge, s, ClientRectangle, Marka.Yesil, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            Cizim.YuvarlakDoldur(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10,
                _uzerinde ? Marka.YesilAcik : Marka.Zemin, _uzerinde ? Marka.Yesil : Marka.Kenar);
            var daire = new Rectangle(20, (Height - 52) / 2, 52, 52);
            Cizim.YuvarlakDoldur(g, daire, 26, Marka.Yesil);
            using (var s = Marka.Simge(18f))
                TextRenderer.DrawText(g, _simge, s, daire, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using var b = Marka.Kalin(13f);
            using var a = Marka.Yazi(10f);
            TextRenderer.DrawText(g, _baslik, b, new Point(90, 22), Marka.Metin);
            TextRenderer.DrawText(g, _aciklama, a, new Rectangle(90, 50, Width - 130, Height - 56), Marka.SoluMetin, TextFormatFlags.WordBreak);
            using var ok = Marka.Simge(12f);
            TextRenderer.DrawText(g, "\uE76C", ok, new Rectangle(Width - 40, 0, 24, Height), Marka.SoluMetin, TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Ekip kurarken rol listesindeki bir satır: ad, kapsam, yetki sayısı, Düzenle / Kaldır.</summary>
    private sealed class RolSatiri : KartPanel
    {
        public event Action? Duzenle;
        public event Action? Kaldir;

        public RolSatiri(RolTaslakDto rol)
        {
            Height = 64;
            KartZemini = Marka.Zemin;
            var ad = Yazi.Olustur(rol.Ad + (rol.YoneticiRoluMu ? "  · senin rolün" : ""), Marka.Kalin(10.5f), Marka.Metin);
            ad.Location = new Point(14, 10);
            var sayi = rol.YoneticiRoluMu ? Yetkiler.Tumu.Count : rol.Yetkiler.Count;
            var alt = Yazi.Olustur($"{RolDuzenleFormu.KapsamMetni(rol.YoneticiRoluMu ? RolKapsami.TumEkip : rol.Kapsam)} · {sayi} yetki",
                Marka.Yazi(9f), Marka.SoluMetin);
            alt.Location = new Point(14, 36);
            var duzenle = Dugme.Baglanti("Düzenle", Marka.Yesil, () => Duzenle?.Invoke());
            Controls.AddRange([ad, alt, duzenle]);
            LabelControl? kaldir = null;
            if (!rol.YoneticiRoluMu)
            {
                kaldir = Dugme.Baglanti("Kaldır", Marka.Bordo, () => Kaldir?.Invoke());
                Controls.Add(kaldir);
            }
            Layout += (_, _) =>
            {
                var sag = Width - 14;
                if (kaldir is not null)
                {
                    sag -= TextRenderer.MeasureText(kaldir.Text, kaldir.Appearance.Font).Width;
                    kaldir.Location = new Point(sag, 22);
                    sag -= 16;
                }
                duzenle.Location = new Point(sag - TextRenderer.MeasureText(duzenle.Text, duzenle.Appearance.Font).Width, 22);
            };
        }
    }
}
