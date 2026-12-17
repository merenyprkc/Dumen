using System.Drawing.Drawing2D;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

namespace Dumen.WinForms.Arayuz;

/// <summary>Yuvarlak köşe çizimi için ortak yardımcılar.</summary>
internal static class Cizim
{
    public static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
    {
        var p = new GraphicsPath();
        var d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void YuvarlakDoldur(Graphics g, RectangleF r, float yaricap, Color zemin, Color? kenar = null)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var yol = Yuvarlak(r, yaricap);
        using (var f = new SolidBrush(zemin)) g.FillPath(f, yol);
        if (kenar is { } k)
            using (var kalem = new Pen(k)) g.DrawPath(kalem, yol);
    }

    /// <summary>Baş harfli yuvarlak avatar.</summary>
    public static void Avatar(Graphics g, Rectangle r, string ad, Font? yazi = null)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var f = new SolidBrush(Marka.AvatarRengi(ad))) g.FillEllipse(f, r);
        using var font = yazi ?? Marka.Kalin(Math.Max(6.5f, r.Height / 3.4f));
        TextRenderer.DrawText(g, Marka.BasHarfler(ad), font, r, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    /// <summary>"Yüksek", "Gecikme riski" gibi küçük renkli etiket. Genişliği döner.</summary>
    public static int Etiket(Graphics g, string metin, Font font, Point konum, Color zemin, Color yazi)
    {
        var boyut = TextRenderer.MeasureText(g, metin, font, Size.Empty, TextFormatFlags.NoPadding);
        var r = new Rectangle(konum.X, konum.Y, boyut.Width + 16, boyut.Height + 6);
        YuvarlakDoldur(g, r, r.Height / 2f, zemin);
        TextRenderer.DrawText(g, metin, font, r, yazi, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        return r.Width;
    }
}

/// <summary>Krem zeminli, 8px yuvarlak köşeli, ince kenarlı kart. İçine kontrol konabilir.</summary>
internal class KartPanel : Panel
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public Color KartZemini { get; set; } = Marka.KremAcik;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public Color? KenarRengi { get; set; } = Marka.Kenar;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public int Yaricap { get; set; } = 8;

    public KartPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                 | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Padding = new Padding(20, 16, 20, 16);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Cizim.YuvarlakDoldur(e.Graphics, r, Yaricap, KartZemini, KenarRengi);
    }
}

/// <summary>Düğme stilleri: birincil (yeşil dolu), ikincil (çerçeveli), sade (yalnızca yazı).</summary>
internal static class Dugme
{
    public static SimpleButton Birincil(string metin, int genislik = 120, int yukseklik = 36)
    {
        var b = new SimpleButton { Text = metin, Size = new Size(genislik, yukseklik), Cursor = Cursors.Hand };
        b.Appearance.BackColor = DXSkinColors.FillColors.Primary;
        b.Appearance.Font = Marka.Kalin(10f);
        b.Appearance.Options.UseBackColor = true;
        b.Appearance.Options.UseFont = true;
        return b;
    }

    public static SimpleButton Ikincil(string metin, int genislik = 120, int yukseklik = 36)
    {
        var b = new SimpleButton { Text = metin, Size = new Size(genislik, yukseklik), Cursor = Cursors.Hand };
        b.Appearance.Font = Marka.Kalin(9.5f);
        b.Appearance.Options.UseFont = true;
        return b;
    }

    /// <summary>Altı çizili bağlantı görünümlü yazı ("Tüm projeler", "Hemen bak →").</summary>
    public static LabelControl Baglanti(string metin, Color renk, Action tikla, bool altiCizili = true)
    {
        var l = new LabelControl { Text = metin, Cursor = Cursors.Hand };
        l.Appearance.Font = new Font("Segoe UI Semibold", 9.5f, altiCizili ? FontStyle.Underline : FontStyle.Regular);
        l.Appearance.ForeColor = renk;
        l.Appearance.Options.UseFont = true;
        l.Appearance.Options.UseForeColor = true;
        l.Click += (_, _) => tikla();
        return l;
    }
}

/// <summary>Tek satırlık etiket kısayolu.</summary>
internal static class Yazi
{
    public static LabelControl Olustur(string metin, Font font, Color renk)
    {
        var l = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Default };
        l.Appearance.Font = font;
        l.Appearance.ForeColor = renk;
        l.Appearance.Options.UseFont = true;
        l.Appearance.Options.UseForeColor = true;
        l.BackColor = Color.Transparent;
        return l;
    }
}
