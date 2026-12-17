using DevExpress.XtraEditors;

namespace Dumen.WinForms.Arayuz;

/// <summary>
/// Sol menü: en üstte "Yeni görev" düğmesi, altında ikonlu menü öğeleri, en altta "Menüyü daralt".
/// Daraltılınca yalnızca ikonlar kalır. Öğeler elle çizilir.
/// </summary>
internal sealed class GezinmeMenusu : Control
{
    public sealed record Oge(string Anahtar, string Simge, string Metin)
    {
        public int? Rozet { get; set; }
    }

    private const int GenisGenislik = 222, DarGenislik = 68, SatirYuksekligi = 42, UstBosluk = 76;

    private readonly List<Oge> _ogeler = [];
    private readonly SimpleButton _btnYeni;
    private readonly ToolTip _ipucu = new();
    private int _uzerindeki = -1;
    private bool _dar;

    public string? Secili { get; private set; }
    public event Action<string>? OgeSecildi;
    public event Action? YeniGorevIstendi;

    public GezinmeMenusu()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Marka.KremAcik;
        Dock = DockStyle.Left;
        Width = GenisGenislik;
        Cursor = Cursors.Default;

        _btnYeni = Dugme.Birincil("＋  Yeni görev", GenisGenislik - 24, 42);
        _btnYeni.Location = new Point(12, 16);
        _btnYeni.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _btnYeni.Appearance.Options.UseTextOptions = true;
        _btnYeni.Padding = new Padding(8, 0, 0, 0);
        _btnYeni.Click += (_, _) => YeniGorevIstendi?.Invoke();
        _ipucu.SetToolTip(_btnYeni, "Yeni görev (Ctrl+N)");
        Controls.Add(_btnYeni);
    }

    public void Ekle(string anahtar, string simge, string metin) => _ogeler.Add(new Oge(anahtar, simge, metin));

    public void RozetAyarla(string anahtar, int? sayi)
    {
        var o = _ogeler.FirstOrDefault(x => x.Anahtar == anahtar);
        if (o is null) return;
        o.Rozet = sayi is > 0 ? sayi : null;
        Invalidate();
    }

    public void Sec(string anahtar)
    {
        Secili = anahtar;
        Invalidate();
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool Dar
    {
        get => _dar;
        set
        {
            _dar = value;
            Width = value ? DarGenislik : GenisGenislik;
            _btnYeni.Text = value ? "＋" : "＋  Yeni görev";
            _btnYeni.Width = Width - 24;
            _btnYeni.Appearance.TextOptions.HAlignment = value ? DevExpress.Utils.HorzAlignment.Center : DevExpress.Utils.HorzAlignment.Near;
            Invalidate();
        }
    }

    private Rectangle SatirAlani(int i) => new(12, UstBosluk + i * (SatirYuksekligi + 4), Width - 24, SatirYuksekligi);
    private Rectangle DaraltAlani => new(12, Height - 52, Width - 24, 38);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using (var kalem = new Pen(Marka.Kenar)) g.DrawLine(kalem, Width - 1, 0, Width - 1, Height);

        using var simgeFont = Marka.Simge(13f);
        using var yaziFont = Marka.Yazi(10.5f);
        using var seciliFont = Marka.Kalin(10.5f);
        using var rozetFont = Marka.Yazi(9f);

        for (var i = 0; i < _ogeler.Count; i++)
        {
            var o = _ogeler[i];
            var r = SatirAlani(i);
            var secili = o.Anahtar == Secili;
            if (secili) Cizim.YuvarlakDoldur(g, r, 8, Marka.YesilAcik);
            else if (i == _uzerindeki) Cizim.YuvarlakDoldur(g, r, 8, Marka.Zemin);

            var renk = secili ? Marka.Yesil : Marka.Metin;
            TextRenderer.DrawText(g, o.Simge, simgeFont, new Rectangle(r.X + (Dar ? 0 : 12), r.Y, Dar ? r.Width : 24, r.Height), renk,
                TextFormatFlags.VerticalCenter | (Dar ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left) | TextFormatFlags.NoPadding);
            if (!Dar)
            {
                TextRenderer.DrawText(g, o.Metin, secili ? seciliFont : yaziFont, new Rectangle(r.X + 46, r.Y, r.Width - 80, r.Height), renk,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                if (o.Rozet is { } n)
                    TextRenderer.DrawText(g, n.ToString(), rozetFont, new Rectangle(r.Right - 40, r.Y, 30, r.Height), Marka.SoluMetin,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            }
            else if (o.Rozet is not null)
            {
                using var nokta = new SolidBrush(Marka.Kiremit);
                g.FillEllipse(nokta, r.Right - 16, r.Y + 8, 7, 7);
            }
        }

        var d = DaraltAlani;
        if (_uzerindeki == int.MaxValue) Cizim.YuvarlakDoldur(g, d, 8, Marka.Zemin);
        TextRenderer.DrawText(g, Dar ? "" : "", simgeFont, new Rectangle(d.X + (Dar ? 0 : 12), d.Y, Dar ? d.Width : 24, d.Height),
            Marka.SoluMetin, TextFormatFlags.VerticalCenter | (Dar ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        if (!Dar)
            TextRenderer.DrawText(g, "Menüyü daralt", rozetFont, new Rectangle(d.X + 46, d.Y, d.Width - 46, d.Height), Marka.SoluMetin,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }

    private int Bul(Point p)
    {
        if (DaraltAlani.Contains(p)) return int.MaxValue;
        for (var i = 0; i < _ogeler.Count; i++)
            if (SatirAlani(i).Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var i = Bul(e.Location);
        if (i == _uzerindeki) return;
        _uzerindeki = i;
        Cursor = i == -1 ? Cursors.Default : Cursors.Hand;
        _ipucu.SetToolTip(this, Dar && i >= 0 && i < _ogeler.Count ? _ogeler[i].Metin : Dar && i == int.MaxValue ? "Menüyü genişlet" : "");
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerindeki = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var i = Bul(e.Location);
        if (i == int.MaxValue) { Dar = !Dar; return; }
        if (i < 0) return;
        Sec(_ogeler[i].Anahtar);
        OgeSecildi?.Invoke(_ogeler[i].Anahtar);
    }
}
