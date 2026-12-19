using DevExpress.XtraEditors;
using Dumen.Application.Dto;
using Dumen.Application.Servisler;

namespace Dumen.WinForms.Arayuz;

/// <summary>
/// Pencerenin altında birkaç saniye görünen kısa bildirim. İsteğe bağlı bir düğme ("Geri al", "İncele") taşır.
/// </summary>
internal sealed class Bildirim : Control
{
    private readonly string _metin, _dugme;
    private readonly Action? _geriAl;
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 5000 };
    private Rectangle _geriAlAlani, _kapatAlani;

    private Bildirim(string metin, Action? geriAl, string dugme, int saniye)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        _metin = metin;
        _geriAl = geriAl;
        _dugme = dugme;
        _zamanlayici.Interval = saniye * 1000;
        Cursor = Cursors.Default;
        _zamanlayici.Tick += (_, _) => Kapat();
    }

    public static void Goster(Control pencere, string metin, Action? geriAl = null, string dugme = "Geri al", int saniye = 5)
    {
        foreach (var eski in pencere.Controls.OfType<Bildirim>().ToList()) eski.Kapat();
        var b = new Bildirim(metin, geriAl, dugme, saniye);
        using var f = Marka.Yazi(10f);
        var genislik = TextRenderer.MeasureText(metin, f).Width + (geriAl is null ? 90 : 215);
        b.Size = new Size(Math.Min(genislik, pencere.ClientSize.Width - 40), 48);
        b.Location = new Point((pencere.ClientSize.Width - b.Width) / 2, pencere.ClientSize.Height - b.Height - 28);
        b.Anchor = AnchorStyles.Bottom;
        pencere.Controls.Add(b);
        b.BringToFront();
        b._zamanlayici.Start();
    }

    private void Kapat()
    {
        _zamanlayici.Stop();
        _zamanlayici.Dispose();
        Parent?.Controls.Remove(this);
        Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Cizim.YuvarlakDoldur(g, new RectangleF(0, 0, Width - 1, Height - 1), 8, Marka.Metin);
        using var simge = Marka.Simge(11f);
        using var yazi = Marka.Yazi(10f);
        TextRenderer.DrawText(g, "", simge, new Rectangle(16, 0, 20, Height), Marka.Krem, TextFormatFlags.VerticalCenter);
        _kapatAlani = new Rectangle(Width - 38, (Height - 26) / 2, 26, 26);
        TextRenderer.DrawText(g, "", Marka.Simge(9f), _kapatAlani, Marka.Krem, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        var metinSonu = Width - 44;
        if (_geriAl is not null)
        {
            _geriAlAlani = new Rectangle(Width - 150, (Height - 30) / 2, 104, 30);
            Cizim.YuvarlakDoldur(g, _geriAlAlani, 6, Marka.Etkin.Koyu ? Color.FromArgb(200, 194, 184) : Color.FromArgb(70, 64, 56));
            using var kalin = Marka.Kalin(9.5f);
            TextRenderer.DrawText(g, _dugme, kalin, _geriAlAlani, Marka.KremAcik, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            metinSonu = _geriAlAlani.Left - 8;
        }
        TextRenderer.DrawText(g, _metin, yazi, new Rectangle(44, 0, metinSonu - 44, Height), Marka.KremAcik,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = _kapatAlani.Contains(e.Location) || (_geriAl is not null && _geriAlAlani.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_geriAl is not null && _geriAlAlani.Contains(e.Location))
        {
            var islem = _geriAl;
            Kapat();
            islem();
        }
        else if (_kapatAlani.Contains(e.Location))
            Kapat();
    }
}

/// <summary>Henüz hazır olmayan ekranlar için yönlendirici boş ekran.</summary>
internal sealed class YakindaModulu : XtraUserControl
{
    public YakindaModulu(string baslik, string aciklama)
    {
        BackColor = Marka.Zemin;
        var kart = new KartPanel { Size = new Size(520, 200), Anchor = AnchorStyles.None };
        var lblBaslik = Yazi.Olustur(baslik, Marka.Kalin(18f), Marka.Bordo);
        lblBaslik.Location = new Point(28, 28);
        var lblAciklama = Yazi.Olustur(aciklama, Marka.Yazi(11f), Marka.SoluMetin);
        lblAciklama.AutoSizeMode = LabelAutoSizeMode.Vertical;
        lblAciklama.Width = 460;
        lblAciklama.Location = new Point(28, 78);
        var lblNot = Yazi.Olustur("Bu ekran yapım aşamasında.", Marka.Yazi(9.5f), Marka.Kiremit);
        lblNot.Location = new Point(28, 150);
        kart.Controls.AddRange([lblBaslik, lblAciklama, lblNot]);
        Controls.Add(kart);
        Resize += (_, _) => kart.Location = new Point((Width - kart.Width) / 2, Math.Max(40, (Height - kart.Height) / 3));
    }
}

/// <summary>Üst çubuktaki arama kutusunun altında açılan, proje ve görevleri gösteren sonuç listesi.</summary>
internal sealed class AramaSonuclari
{
    private readonly TextEdit _kutu;
    private readonly IProjeServisi _projeler;
    private readonly IGorevServisi _gorevler;
    private readonly Action<object> _secildi;
    private readonly ContextMenuStrip _liste = new() { ShowImageMargin = false, AutoClose = true };
    private readonly System.Windows.Forms.Timer _gecikme = new() { Interval = 250 };
    private IReadOnlyList<ProjeOzetDto>? _projeOnbellek;
    private IReadOnlyList<GorevOzetDto>? _gorevOnbellek;

    public AramaSonuclari(TextEdit kutu, IProjeServisi projeler, IGorevServisi gorevler, Action<object> secildi)
    {
        _kutu = kutu;
        _projeler = projeler;
        _gorevler = gorevler;
        _secildi = secildi;
        _liste.Font = Marka.Yazi(10f);
        _gecikme.Tick += async (_, _) => { _gecikme.Stop(); await AraAsync(); };
        kutu.EditValueChanged += (_, _) => { _gecikme.Stop(); _gecikme.Start(); };
        kutu.Enter += (_, _) => { _projeOnbellek = null; _gorevOnbellek = null; }; // her aramada güncel veri
        kutu.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Down && _liste.Visible) { _liste.Focus(); _liste.Items.OfType<ToolStripMenuItem>().FirstOrDefault()?.Select(); e.Handled = true; }
            if (e.KeyCode == Keys.Escape) { kutu.Text = ""; _liste.Close(); }
            if (e.KeyCode == Keys.Enter && _liste.Items.OfType<ToolStripMenuItem>().FirstOrDefault() is { } ilk) { ilk.PerformClick(); e.Handled = true; }
        };
    }

    private async Task AraAsync()
    {
        var aranan = _kutu.Text.Trim();
        if (aranan.Length < 2) { _liste.Close(); return; }
        try
        {
            _projeOnbellek ??= await _projeler.ListeleAsync();
            _gorevOnbellek ??= await _gorevler.BanaAtananlarAsync(sadeceAcik: false);
        }
        catch { return; }

        bool Icerir(string? s) => s?.Contains(aranan, StringComparison.CurrentCultureIgnoreCase) == true;
        var projeler = _projeOnbellek.Where(p => Icerir(p.Ad) || Icerir(p.Kod)).Take(5).ToList();
        var gorevler = _gorevOnbellek.Where(g => Icerir(g.Baslik)).Take(7).ToList();

        _liste.SuspendLayout();
        _liste.Items.Clear();
        if (projeler.Count == 0 && gorevler.Count == 0)
            _liste.Items.Add(new ToolStripLabel($"\"{aranan}\" için sonuç yok") { ForeColor = Marka.SoluMetin });
        if (projeler.Count > 0) Baslik("Projeler");
        foreach (var p in projeler) Oge($"{p.Ad}   ·   {p.Kod}", p);
        if (gorevler.Count > 0) Baslik("Görevlerim");
        foreach (var g in gorevler) Oge($"{g.Baslik}   ·   {g.ProjeAdi}", g);
        _liste.ResumeLayout();
        _liste.MinimumSize = new Size(_kutu.Width, 0);
        if (!_liste.Visible) _liste.Show(_kutu, new Point(0, _kutu.Height + 4));
        _kutu.Focus();
    }

    private void Baslik(string metin) =>
        _liste.Items.Add(new ToolStripLabel(metin) { Font = Marka.Kalin(9f), ForeColor = Marka.Bordo, Margin = new Padding(4, 6, 0, 2) });

    private void Oge(string metin, object sonuc) =>
        _liste.Items.Add(new ToolStripMenuItem(metin, null, (_, _) => { _kutu.Text = ""; _liste.Close(); _secildi(sonuc); }) { Padding = new Padding(4, 4, 4, 4) });
}
