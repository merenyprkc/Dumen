using DevExpress.XtraEditors;

namespace Dumen.WinForms.Arayuz;

/// <summary>
/// İnce üst çubuk: solda logo, "Dümen" ve ekip seçici, ortada arama kutusu, sağda Asistan, bildirim zili, Ayarlar ve avatar.
/// </summary>
internal sealed class UstCubuk : Control
{
    private readonly ToolTip _ipucu = new();
    private readonly Simge _zil, _ayarlar, _avatar;

    public TextEdit Arama { get; } = new();
    public SimpleButton BtnAsistan { get; }

    public event Action? ZilTiklandi, AyarlarTiklandi, AvatarTiklandi, EkipTiklandi;

    /// <summary>"Dümen" yazısının yanındaki, etkin ekibi gösteren ve tıklanınca ekip menüsünü açan düğme.</summary>
    public Control EkipKontrolu => _ekip;
    private readonly EkipSecici _ekip = new();

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string EkipAdi
    {
        get => _ekip.Metin;
        set { _ekip.Metin = value; PerformLayout(); }
    }

    public UstCubuk(string adSoyad)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Dock = DockStyle.Top;
        Height = 58;
        BackColor = Marka.KremAcik;

        Arama.Properties.NullValuePrompt = "Proje veya görev ara";
        Arama.Properties.NullValuePromptShowForEmptyValue = true;
        Arama.Properties.AutoHeight = false;
        Arama.Size = new Size(500, 34);
        Arama.Properties.Appearance.Font = Marka.Yazi(10f);
        Arama.Properties.Appearance.BackColor = Marka.Zemin;
        Arama.Properties.Appearance.Options.UseFont = true;
        Arama.Properties.Appearance.Options.UseBackColor = true;
        Arama.Properties.Padding = new Padding(30, 0, 60, 0);
        Arama.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        Controls.Add(Arama);
        Arama.Paint += AramaSimgeleri;

        BtnAsistan = Dugme.Birincil("✦  Asistan", 112, 34);
        _ipucu.SetToolTip(BtnAsistan, "Asistanı aç/kapat (Ctrl+J)");
        Controls.Add(BtnAsistan);

        _zil = new Simge("", "Bildirimler") { Size = new Size(36, 36) };
        _zil.Click += (_, _) => ZilTiklandi?.Invoke();
        _ayarlar = new Simge("", "Ayarlar", "Ayarlar") { Size = new Size(96, 36) };
        _ayarlar.Click += (_, _) => AyarlarTiklandi?.Invoke();
        _avatar = new Simge("", adSoyad) { Size = new Size(38, 38), AvatarAdi = adSoyad };
        _avatar.Click += (_, _) => AvatarTiklandi?.Invoke();
        Controls.AddRange([_zil, _ayarlar, _avatar]);
        _ekip.Click += (_, _) => EkipTiklandi?.Invoke();
        _ipucu.SetToolTip(_ekip, "Ekip değiştir, yeni ekip kur ya da koda katıl");
        Controls.Add(_ekip);
        foreach (var s in new[] { _zil, _ayarlar, _avatar }) _ipucu.SetToolTip(s, s.Ipucu);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public int? ZilRozeti
    {
        get => _zil.Rozet;
        set { _zil.Rozet = value is > 0 ? value : null; _zil.Invalidate(); }
    }

    public Point AvatarAltSol => new(_avatar.Right, _avatar.Bottom + 4);
    public Control AvatarKontrolu => _avatar;

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_avatar is null) return; // kurucu bitmeden gelen yerleşim çağrısı
        var y = (Height - 36) / 2;
        _avatar.Location = new Point(Width - 18 - _avatar.Width, (Height - _avatar.Height) / 2);
        _ayarlar.Location = new Point(_avatar.Left - 12 - _ayarlar.Width, y);
        _zil.Location = new Point(_ayarlar.Left - 6 - _zil.Width, y);
        BtnAsistan.Location = new Point(_zil.Left - 14 - BtnAsistan.Width, y + 1);
        _ekip.Location = new Point(146, (Height - _ekip.Height) / 2);
        var aramaGenislik = Math.Clamp(Width - 2 * 300, 220, 520);
        Arama.Size = new Size(aramaGenislik, 34);
        Arama.Location = new Point((Width - aramaGenislik) / 2, (Height - 34) / 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using (var kalem = new Pen(Marka.Kenar)) g.DrawLine(kalem, 0, Height - 1, Width, Height - 1);

        // Logo: yeşil yuvarlak kare içinde dümen simgesi
        var logo = new Rectangle(16, (Height - 34) / 2, 34, 34);
        Cizim.YuvarlakDoldur(g, logo, 8, Marka.Yesil);
        using (var f = new Font("Segoe UI Symbol", 15f))
            TextRenderer.DrawText(g, "☸", f, logo, Marka.KremAcik, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using (var f = Marka.Kalin(14f))
            TextRenderer.DrawText(g, "Dümen", f, new Point(58, (Height - 26) / 2), Marka.Bordo);
    }

    /// <summary>Ekip adı ve aşağı ok taşıyan yuvarlak düğme.</summary>
    private sealed class EkipSecici : Control
    {
        private string _metin = "";
        private bool _uzerinde;

        public EkipSecici()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Height = 34;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string Metin
        {
            get => _metin;
            set
            {
                _metin = value;
                using var f = Marka.Kalin(10f);
                Width = Math.Min(260, TextRenderer.MeasureText(value, f).Width + 64);
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Cizim.YuvarlakDoldur(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Height / 2f,
                _uzerinde ? Marka.YesilAcik : Marka.Zemin, Marka.Kenar);
            using var s = Marka.Simge(10f);
            TextRenderer.DrawText(g, "\uE716", s, new Rectangle(12, 0, 18, Height), Marka.Yesil, TextFormatFlags.VerticalCenter);
            using var f = Marka.Kalin(10f);
            TextRenderer.DrawText(g, _metin, f, new Rectangle(34, 0, Width - 58, Height), Marka.Metin,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            using var ok = Marka.Simge(8f);
            TextRenderer.DrawText(g, "\uE70D", ok, new Rectangle(Width - 24, 0, 14, Height), Marka.SoluMetin, TextFormatFlags.VerticalCenter);
        }
    }

    private void AramaSimgeleri(object? sender, PaintEventArgs e)
    {
        using var simge = Marka.Simge(11f);
        TextRenderer.DrawText(e.Graphics, "", simge, new Rectangle(8, 0, 20, Arama.Height), Marka.SoluMetin,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        using var kucuk = Marka.Yazi(8f);
        var r = new Rectangle(Arama.Width - 54, (Arama.Height - 20) / 2, 44, 20);
        Cizim.YuvarlakDoldur(e.Graphics, r, 4, Marka.KremAcik, Marka.Kenar);
        TextRenderer.DrawText(e.Graphics, "Ctrl K", kucuk, r, Marka.SoluMetin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    /// <summary>Üst çubuktaki ikon düğmesi (zil, ayarlar) veya avatar.</summary>
    private sealed class Simge : Control
    {
        private readonly string _glif, _yazi;
        private bool _uzerinde;
        public string Ipucu { get; }
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public int? Rozet { get; set; }
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public string? AvatarAdi { get; set; }

        public Simge(string glif, string ipucu, string yazi = "")
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            _glif = glif;
            _yazi = yazi;
            Ipucu = ipucu;
            Cursor = Cursors.Hand;
            BackColor = Marka.KremAcik;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            if (AvatarAdi is not null)
            {
                Cizim.Avatar(g, new Rectangle(0, 0, Width - 1, Height - 1), AvatarAdi);
                return;
            }
            if (_uzerinde) Cizim.YuvarlakDoldur(g, new Rectangle(0, 0, Width - 1, Height - 1), 8, Marka.Zemin);
            using var simge = Marka.Simge(13f);
            var glifAlani = _yazi == "" ? ClientRectangle : new Rectangle(6, 0, 24, Height);
            TextRenderer.DrawText(g, _glif, simge, glifAlani, Marka.Metin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (_yazi != "")
                using (var f = Marka.Yazi(10f))
                    TextRenderer.DrawText(g, _yazi, f, new Rectangle(32, 0, Width - 32, Height), Marka.Metin, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            if (Rozet is { } n)
            {
                var r = new Rectangle(Width - 17, 2, 16, 16);
                Cizim.YuvarlakDoldur(g, r, 8, Marka.Kiremit);
                using var f = Marka.Kalin(7f);
                TextRenderer.DrawText(g, n > 9 ? "9+" : n.ToString(), f, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }
}
