using System.Globalization;
using DevExpress.XtraEditors;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Moduller;

/// <summary>
/// Projeler ekranı: başlık, arama ve "Yeni proje"; durum filtreleri; proje kartları.
/// Karta tıklayınca proje açılır, sağ tıkla düzenleme, arşivleme ve silme seçenekleri çıkar.
/// Hiç proje yoksa kullanıcıyı ilk projesine yönlendiren karşılama kartı gösterilir.
/// </summary>
public sealed class ProjeListesiModulu : XtraUserControl, IYenilenebilir
{
    private enum Filtre { Tumu, Devam, Planlanan, Tamamlanan, Arsiv }

    private readonly IProjeServisi _projeler;
    private readonly IOturum _oturum;

    private readonly Panel _ust = new() { Dock = DockStyle.Top, Height = 150, BackColor = Marka.Zemin };
    private readonly LabelControl _lblBaslik = Yazi.Olustur("Projeler", Marka.Kalin(20f), Marka.Bordo);
    private readonly LabelControl _lblAlt = Yazi.Olustur("", Marka.Yazi(10.5f), Marka.SoluMetin);
    private readonly TextEdit _txtAra = new();
    private readonly SimpleButton _btnYeni = Dugme.Birincil("＋  Yeni proje", 150, 38);
    private readonly FiltreSeridi _filtreler = new();
    private readonly FlowLayoutPanel _kartlar = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Marka.Zemin, Padding = new Padding(26, 4, 26, 26) };
    private readonly KartPanel _karsilama = new() { Size = new Size(640, 250) };

    private IReadOnlyList<ProjeOzetDto> _tumu = [];
    private Filtre _filtre = Filtre.Tumu;

    public ProjeListesiModulu(IProjeServisi projeler, IOturum oturum)
    {
        _projeler = projeler;
        _oturum = oturum;
        Dock = DockStyle.Fill;
        BackColor = Marka.Zemin;
        Kur();
    }

    private bool OlusturabilirMi => _oturum.YetkisiVarMi(Yetkiler.ProjeOlustur);
    private bool DuzenleyebilirMi => _oturum.YetkisiVarMi(Yetkiler.ProjeAyarYonet);

    // ---------- Arayüz ----------

    private void Kur()
    {
        _lblBaslik.Location = new Point(32, 26);
        _lblAlt.Location = new Point(34, 68);

        _txtAra.Properties.AutoHeight = false;
        _txtAra.Size = new Size(260, 38);
        _txtAra.Properties.NullValuePrompt = "Projelerde ara";
        _txtAra.Properties.NullValuePromptShowForEmptyValue = true;
        _txtAra.Properties.Appearance.Font = Marka.Yazi(10f);
        _txtAra.Properties.Appearance.Options.UseFont = true;
        _txtAra.EditValueChanged += (_, _) => Goster();
        _txtAra.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) _txtAra.Text = ""; };

        _btnYeni.Click += (_, _) => YeniProje();
        _btnYeni.Visible = OlusturabilirMi;

        _filtreler.Location = new Point(32, 104);
        _filtreler.Ekle("Tümü", Filtre.Tumu);
        _filtreler.Ekle("Devam eden", Filtre.Devam);
        _filtreler.Ekle("Planlanan", Filtre.Planlanan);
        _filtreler.Ekle("Tamamlanan", Filtre.Tamamlanan);
        _filtreler.Ekle("Arşiv", Filtre.Arsiv);
        _filtreler.Secildi += async f =>
        {
            var arsivGerekli = (Filtre)f == Filtre.Arsiv && _filtre != Filtre.Arsiv;
            _filtre = (Filtre)f;
            if (arsivGerekli) await YukleAsync(); else Goster();
        };

        _ust.Controls.AddRange([_lblBaslik, _lblAlt, _txtAra, _btnYeni, _filtreler]);
        _ust.Layout += (_, _) =>
        {
            _btnYeni.Bounds = new Rectangle(_ust.Width - 32 - 150, 28, 150, 38);
            var sag = _btnYeni.Visible ? _btnYeni.Left - 12 : _ust.Width - 32;
            _txtAra.Bounds = new Rectangle(sag - 260, 28, 260, 38);
        };

        KarsilamaKur();
        Controls.Add(_kartlar);
        Controls.Add(_ust);
    }

    /// <summary>Hiç proje yokken görünen "Nasıl başlamak istersin?" kartı.</summary>
    private void KarsilamaKur()
    {
        var baslik = Yazi.Olustur("Nasıl başlamak istersin?", Marka.Kalin(16f), Marka.Metin);
        baslik.Location = new Point(32, 28);
        var aciklama = Yazi.Olustur("Bir proje oluştur; görevleri, tarihleri ve ekibini burada yönet.", Marka.Yazi(10.5f), Marka.SoluMetin);
        aciklama.Location = new Point(32, 66);

        var adim = new KartPanel { KartZemini = Marka.Zemin, KenarRengi = null, Location = new Point(32, 104), Size = new Size(576, 118) };
        var adimBaslik = Yazi.Olustur("Proje oluştur", Marka.Kalin(11.5f), Marka.Metin);
        adimBaslik.Location = new Point(18, 16);
        var adimAciklama = Yazi.Olustur("Ödev, etkinlik ya da iş. Bir ad yeter, gerisini sonra eklersin.", Marka.Yazi(9.5f), Marka.SoluMetin);
        adimAciklama.Location = new Point(18, 42);
        var btn = Dugme.Birincil("＋  Proje oluştur", 540, 38);
        btn.Location = new Point(18, 68);
        btn.Click += (_, _) => YeniProje();
        adim.Controls.AddRange([adimBaslik, adimAciklama, btn]);

        _karsilama.Controls.AddRange([baslik, aciklama, adim]);
        _karsilama.Margin = new Padding(6);
    }

    // ---------- Veri ----------

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode) await YukleAsync();
    }

    public async void Yenile() => await YukleAsync();

    private async Task YukleAsync()
    {
        try
        {
            _tumu = await _projeler.ListeleAsync(arsivDahil: true);
            Goster();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private void Goster()
    {
        var aktif = _tumu.Count(p => !p.ArsivMi && p.Durum is ProjeDurumu.Devam or ProjeDurumu.Planlaniyor);
        _lblAlt.Text = _tumu.Count == 0 ? "Henüz proje yok." : $"{aktif} aktif proje · toplam {_tumu.Count(p => !p.ArsivMi)}";

        var aranan = _txtAra.Text.Trim();
        var liste = _tumu.Where(p => _filtre switch
            {
                Filtre.Arsiv => p.ArsivMi,
                Filtre.Devam => !p.ArsivMi && p.Durum == ProjeDurumu.Devam,
                Filtre.Planlanan => !p.ArsivMi && p.Durum is ProjeDurumu.Planlaniyor or ProjeDurumu.Beklemede,
                Filtre.Tamamlanan => !p.ArsivMi && p.Durum is ProjeDurumu.Tamamlandi or ProjeDurumu.IptalEdildi,
                _ => !p.ArsivMi,
            })
            .Where(p => aranan.Length == 0 || p.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)
                        || p.Kod.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
            // Önce gecikme riski olanlar, sonra bitişi yakın olanlar
            .OrderByDescending(p => IlerlemeListesi.GecikmeRiski(p) && p.Durum != ProjeDurumu.Tamamlandi)
            .ThenBy(p => p.BitisTarihi ?? DateTime.MaxValue)
            .ToList();

        _kartlar.SuspendLayout();
        foreach (Control c in _kartlar.Controls.Cast<Control>().ToList())
        {
            _kartlar.Controls.Remove(c);
            if (c != _karsilama) c.Dispose();
        }

        if (_tumu.Count(p => !p.ArsivMi) == 0 && _filtre != Filtre.Arsiv && aranan.Length == 0 && OlusturabilirMi)
            _kartlar.Controls.Add(_karsilama);
        else if (liste.Count == 0)
        {
            var bos = Yazi.Olustur(aranan.Length > 0 ? $"\"{aranan}\" ile eşleşen proje yok." : "Bu filtrede proje yok.", Marka.Yazi(10.5f), Marka.SoluMetin);
            bos.Margin = new Padding(8, 12, 0, 0);
            _kartlar.Controls.Add(bos);
        }
        else
            foreach (var p in liste)
            {
                var kart = new ProjeKarti(p) { Margin = new Padding(6) };
                kart.Tiklandi += () => (FindForm() as AnaForm)?.ProjeAc(p.Id);
                kart.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) SagTik(p, kart, e.Location); };
                _kartlar.Controls.Add(kart);
            }
        _kartlar.ResumeLayout();
    }

    // ---------- İşlemler ----------

    public async void YeniProje()
    {
        if (!OlusturabilirMi) return;
        using var form = new ProjeFormu(_projeler);
        if (form.ShowDialog(FindForm()) != DialogResult.OK) return;
        Bildirim.Goster(FindForm()!, "Proje oluşturuldu. Görev eklemek için Ctrl+N.");
        await YukleAsync();
    }

    private async void Duzenle(ProjeOzetDto p)
    {
        using var form = new ProjeFormu(_projeler, p.Id);
        if (form.ShowDialog(FindForm()) != DialogResult.OK) return;
        Bildirim.Goster(FindForm()!, $"\"{p.Ad}\" kaydedildi.");
        await YukleAsync();
    }

    private void SagTik(ProjeOzetDto p, Control kart, Point konum)
    {
        var menu = new ContextMenuStrip { Font = Marka.Yazi(10f), ShowImageMargin = false };
        menu.Items.Add("Görev panosunu aç", null, (_, _) => (FindForm() as AnaForm)?.ProjeAc(p.Id));
        menu.Items.Add("Proje ayarları", null, (_, _) => Duzenle(p)).Enabled = DuzenleyebilirMi;
        menu.Items.Add(new ToolStripSeparator());
        var arsiv = menu.Items.Add(p.ArsivMi ? "Arşivden çıkar" : "Arşive kaldır", null, async (_, _) => await ArsivleAsync(p, !p.ArsivMi));
        arsiv.Enabled = DuzenleyebilirMi;
        var sil = menu.Items.Add("Projeyi sil…", null, async (_, _) => await SilAsync(p));
        sil.Enabled = DuzenleyebilirMi;
        sil.ForeColor = Marka.Bordo;
        menu.Show(kart, konum);
    }

    /// <summary>Arşivleme onay sormaz; hemen yapılır ve bildirimdeki "Geri al" ile geri alınabilir.</summary>
    private async Task ArsivleAsync(ProjeOzetDto p, bool arsivle)
    {
        try
        {
            await _projeler.ArsivleAsync(p.Id, arsivle);
            await YukleAsync();
            Bildirim.Goster(FindForm()!, arsivle ? $"\"{p.Ad}\" arşive kaldırıldı." : $"\"{p.Ad}\" arşivden çıkarıldı.",
                async () => { await _projeler.ArsivleAsync(p.Id, !arsivle); await YukleAsync(); });
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    /// <summary>Silme geri alınamaz, bu yüzden önce onay istenir; onay penceresinde "Hayır" seçili gelir.</summary>
    private async Task SilAsync(ProjeOzetDto p)
    {
        var icerik = p.GorevSayisi > 0 ? $"İçindeki {p.GorevSayisi} görev, yorumlar ve dosyalar da silinir." : "Projeye ait her şey silinir.";
        var oneri = p.ArsivMi ? "" : "\n\nYalnızca listeden kaldırmak istiyorsan bunun yerine arşive kaldırabilirsin.";
        if (XtraMessageBox.Show(FindForm(), $"\"{p.Ad}\" projesi silinsin mi? {icerik} Bu geri alınamaz.{oneri}", "Projeyi sil",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        try
        {
            await _projeler.SilAsync(p.Id);
            await YukleAsync();
            Bildirim.Goster(FindForm()!, $"\"{p.Ad}\" silindi.");
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }
}

/// <summary>Projeler ekranındaki kart: ad, kod, durum etiketi, ilerleme, bitiş tarihi, sahip ve görev sayısı.</summary>
internal sealed class ProjeKarti : KartPanel
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly ProjeOzetDto _p;
    public event Action? Tiklandi;

    public ProjeKarti(ProjeOzetDto p)
    {
        _p = p;
        Size = new Size(330, 196);
        Cursor = Cursors.Hand;
        new ToolTip().SetToolTip(this, "Görev panosunu açmak için tıkla, diğer seçenekler için sağ tıkla");
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); KenarRengi = Marka.Yesil; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); KenarRengi = Marka.Kenar; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); if (e.Button == MouseButtons.Left) Tiklandi?.Invoke(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        using var ad = Marka.Kalin(12f);
        using var kucuk = Marka.Yazi(9f);
        using var etiket = Marka.Yazi(8.5f);
        using var simge = Marka.Simge(9.5f);
        const int x = 18;

        // Durum etiketi ve kod
        var (durumZemin, durumYazi) = _p.ArsivMi ? (Marka.BarZemin, Marka.SoluMetin)
            : _p.Durum switch
            {
                ProjeDurumu.Devam => (Marka.YesilAcik, Marka.Yesil),
                ProjeDurumu.Tamamlandi => (Marka.YesilAcik, Marka.Yesil),
                ProjeDurumu.IptalEdildi => (Marka.BordoAcik, Marka.Bordo),
                ProjeDurumu.Beklemede => (Marka.KiremitAcik, Marka.Kiremit),
                _ => (Marka.BarZemin, Marka.Metin),
            };
        var w = Cizim.Etiket(g, _p.ArsivMi ? "Arşivde" : Metinler.Durum(_p.Durum), etiket, new Point(x, 18), durumZemin, durumYazi);
        var risk = !_p.ArsivMi && _p.Durum is not (ProjeDurumu.Tamamlandi or ProjeDurumu.IptalEdildi) && IlerlemeListesi.GecikmeRiski(_p);
        if (risk) Cizim.Etiket(g, "◷ Gecikme riski", etiket, new Point(x + w + 6, 18), Marka.KiremitAcik, Marka.Kiremit);
        var kodGenislik = TextRenderer.MeasureText(g, _p.Kod, kucuk).Width;
        TextRenderer.DrawText(g, _p.Kod, kucuk, new Point(Width - x - kodGenislik, 20), Marka.SoluMetin);

        // Ad ve portföy
        TextRenderer.DrawText(g, _p.Ad, ad, new Rectangle(x, 50, Width - 2 * x, 26), Marka.Metin, TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g, _p.PortfoyAdi ?? "Portföy yok", kucuk, new Rectangle(x, 78, Width - 2 * x, 18), Marka.SoluMetin, TextFormatFlags.EndEllipsis);

        // İlerleme
        TextRenderer.DrawText(g, $"%{_p.TamamlanmaYuzde} tamamlandı", kucuk, new Point(x, 108), Marka.Metin);
        var gorev = $"{_p.TamamlananGorevSayisi}/{_p.GorevSayisi} görev";
        TextRenderer.DrawText(g, gorev, kucuk, new Point(Width - x - TextRenderer.MeasureText(g, gorev, kucuk).Width, 108), Marka.SoluMetin);
        var bar = new Rectangle(x, 130, Width - 2 * x, 7);
        Cizim.YuvarlakDoldur(g, bar, 3.5f, Marka.BarZemin);
        if (_p.TamamlanmaYuzde > 0)
            Cizim.YuvarlakDoldur(g, new Rectangle(x, 130, Math.Max(7, bar.Width * _p.TamamlanmaYuzde / 100), 7), 3.5f, risk ? Marka.Kiremit : Marka.Yesil);

        // Alt satır: bitiş tarihi ve sahip
        using (var kalem = new Pen(Marka.Kenar)) g.DrawLine(kalem, x, 152, Width - x, 152);
        var gecikti = !_p.ArsivMi && _p.Durum != ProjeDurumu.Tamamlandi && _p.BitisTarihi?.Date < DateTime.Today;
        var tarihRengi = gecikti ? Marka.Bordo : Marka.SoluMetin;
        TextRenderer.DrawText(g, "", simge, new Point(x, 166), tarihRengi);
        var tarih = _p.BitisTarihi is { } b ? b.ToString("d MMMM yyyy", Tr) + (gecikti ? " · Gecikti" : "") : "Bitiş tarihi yok";
        TextRenderer.DrawText(g, tarih, kucuk, new Point(x + 20, 164), tarihRengi);
        if (_p.SahibiAdi is { } sahip)
            Cizim.Avatar(g, new Rectangle(Width - x - 26, 160, 26, 26), sahip);
    }
}

/// <summary>Yuvarlak "çip" görünümlü filtre düğmeleri; seçili olan yeşil dolu.</summary>
internal sealed class FiltreSeridi : Control
{
    private readonly List<(string Metin, int Deger, Rectangle Alan)> _ogeler = [];
    private int _secili;

    public event Action<int>? Secildi;

    public FiltreSeridi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Marka.Zemin;
        Height = 34;
        Cursor = Cursors.Hand;
    }

    public void Ekle<T>(string metin, T deger) where T : Enum
    {
        using var f = Marka.Kalin(9.5f);
        var x = _ogeler.Count == 0 ? 0 : _ogeler[^1].Alan.Right + 8;
        var w = TextRenderer.MeasureText(metin, f).Width + 26;
        _ogeler.Add((metin, Convert.ToInt32(deger), new Rectangle(x, 1, w, 31)));
        Width = x + w + 2;
    }

    /// <summary>Seçimi koddan değiştirir; <see cref="Secildi"/> tetiklenmez.</summary>
    public void Sec<T>(T deger) where T : Enum
    {
        _secili = Convert.ToInt32(deger);
        Invalidate();
    }

    /// <summary>Bir sekmenin yazısını değiştirir ("İstekler (2)" gibi) ve yerleşimi yeniler.</summary>
    public void MetinDegistir<T>(T deger, string metin) where T : Enum
    {
        var i = _ogeler.FindIndex(o => o.Deger == Convert.ToInt32(deger));
        if (i < 0 || _ogeler[i].Metin == metin) return;
        _ogeler[i] = (metin, _ogeler[i].Deger, _ogeler[i].Alan);
        using var f = Marka.Kalin(9.5f);
        var x = 0;
        for (var j = 0; j < _ogeler.Count; j++)
        {
            var w = TextRenderer.MeasureText(_ogeler[j].Metin, f).Width + 26;
            _ogeler[j] = (_ogeler[j].Metin, _ogeler[j].Deger, new Rectangle(x, 1, w, 31));
            x += w + 8;
        }
        Width = x - 6;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using var f = Marka.Kalin(9.5f);
        foreach (var (metin, deger, alan) in _ogeler)
        {
            var secili = deger == _secili;
            Cizim.YuvarlakDoldur(g, alan, alan.Height / 2f, secili ? Marka.Yesil : Marka.KremAcik, secili ? null : Marka.Kenar);
            TextRenderer.DrawText(g, metin, f, alan, secili ? Color.White : Marka.Metin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        foreach (var (_, deger, alan) in _ogeler)
            if (alan.Contains(e.Location) && deger != _secili)
            {
                _secili = deger;
                Invalidate();
                Secildi?.Invoke(deger);
            }
    }
}
