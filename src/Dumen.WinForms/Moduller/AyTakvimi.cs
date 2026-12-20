using System.Globalization;
using Dumen.Application.Dto;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;

namespace Dumen.WinForms.Moduller;

/// <summary>
/// Aylık takvim. Her günde o gün teslim edilecek görevler, kilometre taşları ve proje bitişleri görünür.
/// Kayda tıklayınca açılır, görev başka güne sürüklenince son tarihi değişir, günün "+" düğmesi o güne görev ekler.
/// </summary>
internal sealed class AyTakvimi : Control
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private const int BaslikYukseklik = 32;
    private const int GostergeYukseklik = 34;
    private const int GunBaslik = 30;
    private const int OgeYukseklik = 22;
    private const int OgeAralik = 3;

    private readonly ToolTip _ipucu = new() { InitialDelay = 400 };
    private ILookup<DateTime, TakvimOgesi> _ogeler = Array.Empty<TakvimOgesi>().ToLookup(o => o.Tarih);
    private DateTime _ay = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    private readonly List<(Rectangle Alan, TakvimOgesi Oge)> _ogeAlanlari = [];
    private readonly List<(Rectangle Alan, DateTime Gun)> _dahaAlanlari = [];
    private DateTime? _uzerindeGun;
    private TakvimOgesi? _uzerindeOge;
    private bool _artiUzerinde;

    private TakvimOgesi? _basilan;
    private Point _basilanNokta, _fare;
    private bool _surukleniyor;

    public event Action<TakvimOgesi>? OgeTiklandi;
    public event Action<TakvimOgesi, DateTime>? GorevTasindi;
    public event Action<DateTime>? GorevEklenecek;
    /// <summary>Fare tekerleği: -1 önceki ay, 1 sonraki ay.</summary>
    public event Action<int>? AyDegisecek;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<TakvimOgesi, bool> TasinabilirMi { get; set; } = _ => false;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool EklenebilirMi { get; set; }

    public AyTakvimi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Marka.Zemin;
    }

    /// <summary>Bir ayın takvimde görünen günleri: ilk haftanın pazartesisinden son haftanın pazarına.</summary>
    public static (DateTime Ilk, DateTime Son) Aralik(DateTime ay)
    {
        var bas = new DateTime(ay.Year, ay.Month, 1);
        var ilk = bas.AddDays(-(((int)bas.DayOfWeek + 6) % 7));
        var sonGun = bas.AddMonths(1).AddDays(-1);
        return (ilk, sonGun.AddDays(6 - ((int)sonGun.DayOfWeek + 6) % 7));
    }

    public void Ayarla(DateTime ay, IEnumerable<TakvimOgesi> ogeler)
    {
        _ay = new DateTime(ay.Year, ay.Month, 1);
        _ogeler = ogeler.ToLookup(o => o.Tarih.Date);
        // Sürüklerken veri yenilenirse (ör. başka bir yerden) sürükleme bırakılır
        _basilan = null;
        _surukleniyor = false;
        _uzerindeOge = null;
        Invalidate();
    }

    // ---------- Yerleşim ----------

    private int HaftaSayisi { get { var (i, s) = Aralik(_ay); return ((s - i).Days + 1) / 7; } }
    private Rectangle Izgara => new(0, BaslikYukseklik, Width - 1, Math.Max(60, Height - BaslikYukseklik - GostergeYukseklik));

    private Rectangle GunAlani(int sira)
    {
        var a = Izgara;
        var (satir, sutun, n) = (sira / 7, sira % 7, HaftaSayisi);
        int x = a.X + a.Width * sutun / 7, y = a.Y + a.Height * satir / n;
        return Rectangle.FromLTRB(x, y, a.X + a.Width * (sutun + 1) / 7, a.Y + a.Height * (satir + 1) / n);
    }

    private DateTime? Gun(Point p)
    {
        if (!Izgara.Contains(p)) return null;
        var ilk = Aralik(_ay).Ilk;
        for (var i = 0; i < HaftaSayisi * 7; i++)
            if (GunAlani(i).Contains(p)) return ilk.AddDays(i);
        return null;
    }

    private Rectangle ArtiAlani(DateTime gun)
    {
        var r = GunAlani((gun - Aralik(_ay).Ilk).Days);
        return new Rectangle(r.Right - 28, r.Y + 5, 22, 22);
    }

    // ---------- Çizim ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        _ogeAlanlari.Clear();
        _dahaAlanlari.Clear();
        using var kalin = Marka.Kalin(9.5f);
        using var yazi = Marka.Yazi(9.5f);
        using var kucuk = Marka.Yazi(9f);
        using var kucukKalin = Marka.Kalin(9f);
        using var bitti = new Font("Segoe UI", 9f, FontStyle.Strikeout);
        using var cizgi = new Pen(Marka.Kenar);

        var (ilk, _) = Aralik(_ay);
        Cizim.YuvarlakDoldur(g, Izgara, 8, Marka.KremAcik);
        for (var i = 0; i < HaftaSayisi * 7; i++)
        {
            var gun = ilk.AddDays(i);
            var r = GunAlani(i);
            if (i < 7)
                TextRenderer.DrawText(g, gun.ToString(r.Width > 90 ? "dddd" : "ddd", Tr), kalin, new Rectangle(r.X + 8, 4, r.Width - 8, 24), Marka.SoluMetin, TextFormatFlags.VerticalCenter);

            var buAy = gun.Month == _ay.Month;
            var bugun = gun == DateTime.Today;
            var hedef = _surukleniyor && _uzerindeGun == gun;
            if (hedef || !buAy)
                using (var f = new SolidBrush(hedef ? Marka.YesilAcik : Marka.Zemin))
                    g.FillRectangle(f, r.X + 1, r.Y + 1, r.Width - 1, r.Height - 1);

            // Gün sayısı; bugün yeşil yuvarlak içinde
            var sayi = new Rectangle(r.X + 5, r.Y + 4, 24, 24);
            if (bugun)
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var f = new SolidBrush(Marka.Yesil);
                g.FillEllipse(f, sayi);
            }
            TextRenderer.DrawText(g, gun.Day.ToString(), bugun ? kalin : yazi, sayi, bugun ? Color.White : buAy ? Marka.Metin : Marka.SoluMetin,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (EklenebilirMi && !_surukleniyor && _uzerindeGun == gun)
            {
                var arti = ArtiAlani(gun);
                Cizim.YuvarlakDoldur(g, arti, 6, _artiUzerinde ? Marka.Yesil : Marka.YesilAcik);
                TextRenderer.DrawText(g, "+", kalin, arti, _artiUzerinde ? Color.White : Marka.Yesil,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            GunuCiz(g, gun, r, kucuk, kucukKalin, bitti);
        }

        // Izgara çizgileri ve dış kenar
        for (var s = 1; s < 7; s++) g.DrawLine(cizgi, GunAlani(s).X, Izgara.Y, GunAlani(s).X, Izgara.Bottom);
        for (var h = 1; h < HaftaSayisi; h++) g.DrawLine(cizgi, Izgara.X, GunAlani(h * 7).Y, Izgara.Right, GunAlani(h * 7).Y);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var yol = Cizim.Yuvarlak(Izgara, 8)) g.DrawPath(cizgi, yol);

        GostergeCiz(g, kucuk);

        if (_surukleniyor && _basilan is { } b)
            OgeCiz(g, b, new Rectangle(_fare.X + 8, _fare.Y + 6, Math.Max(120, GunAlani(0).Width - 12), OgeYukseklik), kucuk, kucukKalin, bitti, true);
    }

    private void GunuCiz(Graphics g, DateTime gun, Rectangle r, Font kucuk, Font kalin, Font bitti)
    {
        var liste = _ogeler[gun].ToList();
        if (liste.Count == 0) return;
        var sigan = Math.Max(0, (r.Height - GunBaslik - 2) / (OgeYukseklik + OgeAralik));
        var gosterilen = liste.Count <= sigan ? liste.Count : Math.Max(0, sigan - 1);
        var y = r.Y + GunBaslik;
        foreach (var o in liste.Take(gosterilen))
        {
            var alan = new Rectangle(r.X + 5, y, r.Width - 10, OgeYukseklik);
            if (!(_surukleniyor && _basilan == o)) OgeCiz(g, o, alan, kucuk, kalin, bitti, _uzerindeOge == o);
            _ogeAlanlari.Add((alan, o));
            y += OgeYukseklik + OgeAralik;
        }
        if (gosterilen == liste.Count) return;

        // Sığmayanlar: hiç yer yoksa gün sayısının yanına yazılır
        var daha = sigan > 0 ? new Rectangle(r.X + 5, y, r.Width - 10, OgeYukseklik) : new Rectangle(r.X + 32, r.Y + 5, Math.Max(20, r.Width - 62), 22);
        TextRenderer.DrawText(g, gosterilen == 0 ? $"{liste.Count} kayıt" : $"+{liste.Count - gosterilen} tane daha", kalin, daha, Marka.SoluMetin,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        _dahaAlanlari.Add((daha, gun));
    }

    private static (Color Zemin, Color Yazi) Renkler(TakvimOgesi o) =>
        o.BittiMi ? (Marka.BarZemin, Marka.SoluMetin)
        : o.GeciktiMi ? (Marka.BordoAcik, Marka.Bordo)
        : o.Tur == TakvimOgeTuru.Gorev ? (Marka.YesilAcik, Marka.Metin)
        : (Marka.KiremitAcik, Marka.Metin);

    private static string Metin(TakvimOgesi o) => o.Tur switch
    {
        TakvimOgeTuru.Kilometretasi => "◆ " + o.Baslik,
        TakvimOgeTuru.ProjeBitisi => "⚑ " + o.Baslik + " bitiyor",
        _ => (o.GeciktiMi ? "! " : "") + o.Baslik,
    };

    private static void OgeCiz(Graphics g, TakvimOgesi o, Rectangle r, Font yazi, Font kalin, Font bitti, bool vurgulu)
    {
        var (zemin, renk) = Renkler(o);
        Cizim.YuvarlakDoldur(g, r, 5, zemin, vurgulu ? renk : null);
        TextRenderer.DrawText(g, Metin(o), o.BittiMi ? bitti : o.Tur == TakvimOgeTuru.Gorev ? yazi : kalin,
            new Rectangle(r.X + 4, r.Y, r.Width - 6, r.Height), renk,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    /// <summary>Alttaki renk açıklaması.</summary>
    private void GostergeCiz(Graphics g, Font f)
    {
        var x = 2;
        var y = Height - GostergeYukseklik + 12;
        foreach (var (metin, zemin) in new[]
                 {
                     ("Görev", Marka.YesilAcik), ("! Geciken", Marka.BordoAcik), ("Biten", Marka.BarZemin),
                     ("◆ Kilometre taşı, ⚑ proje bitişi", Marka.KiremitAcik),
                 })
        {
            Cizim.YuvarlakDoldur(g, new Rectangle(x, y + 2, 14, 14), 4, zemin, Marka.SoluMetin);
            TextRenderer.DrawText(g, metin, f, new Point(x + 18, y), Marka.SoluMetin);
            x += 18 + TextRenderer.MeasureText(g, metin, f).Width + 14;
        }
    }

    // ---------- Fare ----------

    private TakvimOgesi? OgeBul(Point p) => _ogeAlanlari.FirstOrDefault(a => a.Alan.Contains(p)).Oge;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left) return;
        _basilan = OgeBul(e.Location);
        _basilanNokta = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _fare = e.Location;
        if (!_surukleniyor && _basilan is { } b && e.Button == MouseButtons.Left && TasinabilirMi(b)
            && (Math.Abs(e.X - _basilanNokta.X) > 5 || Math.Abs(e.Y - _basilanNokta.Y) > 5))
        {
            _surukleniyor = true;
            _ipucu.SetToolTip(this, "");
        }

        var gun = Gun(e.Location);
        var oge = OgeBul(e.Location);
        var arti = EklenebilirMi && oge is null && gun is { } t && ArtiAlani(t).Contains(e.Location);
        if (_surukleniyor)
        {
            _uzerindeGun = gun;
            Cursor = gun is null ? Cursors.No : Cursors.SizeAll;
            Invalidate();
            return;
        }
        Cursor = oge is not null || arti || _dahaAlanlari.Any(d => d.Alan.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
        if (gun == _uzerindeGun && oge == _uzerindeOge && arti == _artiUzerinde) return;
        if (oge != _uzerindeOge || arti != _artiUzerinde)
            _ipucu.SetToolTip(this, oge is not null ? IpucuMetni(oge) : arti ? "Bu güne görev ekle" : "");
        (_uzerindeGun, _uzerindeOge, _artiUzerinde) = (gun, oge, arti);
        Invalidate();
    }

    private string IpucuMetni(TakvimOgesi o)
    {
        if (o.Tur == TakvimOgeTuru.ProjeBitisi) return $"{o.Baslik}\nProjenin bitiş tarihi";
        if (o.Tur == TakvimOgeTuru.Kilometretasi) return $"{o.Baslik}\n{o.ProjeAdi} · Kilometre taşı";
        var s = $"{o.Baslik}\n{o.ProjeAdi} · {o.AtananAdi ?? "Atanmamış"}";
        if (o.Oncelik != Oncelik.Normal) s += $" · {Metinler.Oncelik(o.Oncelik)} öncelik";
        if (o.GeciktiMi) s += $"\n{(DateTime.Today - o.Tarih.Date).Days} gün gecikti";
        return s + (TasinabilirMi(o) ? "\nTarihini değiştirmek için başka güne sürükle" : "");
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        var (basilan, surukleniyor) = (_basilan, _surukleniyor);
        _basilan = null;
        _surukleniyor = false;
        Cursor = Cursors.Default;
        Invalidate();

        if (surukleniyor)
        {
            if (basilan is not null && Gun(e.Location) is { } hedef && hedef != basilan.Tarih.Date) GorevTasindi?.Invoke(basilan, hedef);
            return;
        }
        if (basilan is not null)
        {
            if (OgeBul(e.Location) == basilan) OgeTiklandi?.Invoke(basilan);
            return;
        }
        if (_dahaAlanlari.FirstOrDefault(d => d.Alan.Contains(e.Location)) is { Alan.IsEmpty: false } daha)
            GunMenusu(daha.Gun, daha.Alan);
        else if (EklenebilirMi && Gun(e.Location) is { } gun && ArtiAlani(gun).Contains(e.Location))
            GorevEklenecek?.Invoke(gun);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (EklenebilirMi && e.Button == MouseButtons.Left && OgeBul(e.Location) is null
            && !_dahaAlanlari.Any(d => d.Alan.Contains(e.Location)) && Gun(e.Location) is { } gun && !ArtiAlani(gun).Contains(e.Location))
            GorevEklenecek?.Invoke(gun);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        // Sürüklerken odak başka pencereye giderse taşıma iptal olur
        if (Capture || !_surukleniyor || MouseButtons == MouseButtons.None) return;
        _surukleniyor = false;
        _basilan = null;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        (_uzerindeGun, _uzerindeOge, _artiUzerinde) = (null, null, false);
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_surukleniyor && e.Delta != 0) AyDegisecek?.Invoke(e.Delta > 0 ? -1 : 1);
    }

    /// <summary>Güne sığmayan kayıtların tamamı.</summary>
    private void GunMenusu(DateTime gun, Rectangle alan)
    {
        var menu = new ContextMenuStrip { Font = Marka.Yazi(10f), ShowImageMargin = false };
        menu.Items.Add(new ToolStripLabel(gun.ToString("d MMMM dddd", Tr)) { Font = Marka.Kalin(9.5f), ForeColor = Marka.SoluMetin });
        foreach (var o in _ogeler[gun])
        {
            var oge = new ToolStripMenuItem(Metin(o).Replace("&", "&&"), null, (_, _) => OgeTiklandi?.Invoke(o));
            if (o.GeciktiMi) oge.ForeColor = Marka.Bordo;
            else if (o.BittiMi) oge.ForeColor = Marka.SoluMetin;
            menu.Items.Add(oge);
        }
        menu.Show(this, new Point(alan.X, alan.Bottom + 2));
    }
}
