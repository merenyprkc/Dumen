using System.Drawing.Drawing2D;
using System.Globalization;
using Dumen.Application.Dto;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Moduller;

/// <summary>
/// Gantt zaman çizelgesi. Solda görev listesi, üstte tarih ölçeği (Gün / Hafta / Ay), ortada görev çubukları.
/// Çubuk sürüklenerek tarihler kaydırılır, uçlarından çekilerek başlangıç ya da bitiş değişir;
/// tarihi olmayan görevin satırında sürükleyerek tarih verilir. Kırmızı çizgi bugünü, elmaslar kilometre taşlarını gösterir.
/// </summary>
internal sealed class ZamanCizelgesi : Control
{
    public enum Olcek { Gun, Hafta, Ay }

    private enum Surukleme { Yok, Tasi, Bas, Bit, Yeni }

    private static readonly CultureInfo Tr = new("tr-TR");
    private const int SolGenislik = 290;
    private const int UstYukseklik = 58;
    private const int TasSatiri = 30;
    private const int SatirYuksekligi = 40;
    private const int CubukYuksekligi = 22;
    private static readonly Color Mavi = ColorTranslator.FromHtml("#4C6B8A");

    private readonly ToolTip _ipucu = new();
    private KilometretasiDto? _ipucuTas;
    private readonly HScrollBar _yatay = new();
    private readonly VScrollBar _dikey = new();
    private List<GorevOzetDto> _gorevler = [];
    private IReadOnlyList<KilometretasiDto> _taslar = [];
    private IReadOnlyList<DurumDto> _durumlar = [];
    private bool _duzenler;
    private Olcek _olcek = Olcek.Gun;

    /// <summary>Görevlerim'de: satırda görevin projesi yazar, kilometre taşı eklenmez.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool CokluProje { get; set; }
    private DateTime _ilkGun = DateTime.Today.AddDays(-14);
    private int _gunSayisi = 60;

    private Surukleme _surukleme;
    private GorevOzetDto? _surukleneni;
    private int _surukleBasX;
    private DateTime? _onizBas, _onizBit;
    private int _uzerindeSatir = -1;
    private readonly Dictionary<Olcek, Rectangle> _olcekAlanlari = [];
    private Rectangle _bugunAlani;

    public event Action<int>? GorevAcildi;
    /// <summary>(görev, yeni başlangıç, yeni bitiş, eski başlangıç, eski bitiş)</summary>
    public event Action<GorevOzetDto, DateTime?, DateTime?>? TarihDegisti;
    public event Action<GorevOzetDto, Point>? GorevSagTiklandi;
    public event Action<DateTime>? KilometretasiIstendi;
    public event Action<KilometretasiDto, Point>? KilometretasiSagTiklandi;

    public ZamanCizelgesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Marka.KremAcik;
        _yatay.Scroll += (_, _) => Invalidate();
        _dikey.Scroll += (_, _) => Invalidate();
        _yatay.ValueChanged += (_, _) => Invalidate();
        _dikey.ValueChanged += (_, _) => Invalidate();
        Controls.AddRange([_yatay, _dikey]);
    }

    private int GunPx => _olcek switch { Olcek.Gun => 38, Olcek.Hafta => 14, _ => 5 };
    private int AlanX => SolGenislik;
    private int AlanY => UstYukseklik + TasSatiri;
    private int AlanGenislik => Math.Max(10, Width - SolGenislik - _dikey.Width);
    private int AlanYukseklik => Math.Max(10, Height - AlanY - _yatay.Height);

    // ---------- Veri ----------

    public void Ayarla(IEnumerable<GorevOzetDto> gorevler, IReadOnlyList<KilometretasiDto> taslar, IReadOnlyList<DurumDto> durumlar, bool duzenler)
    {
        var ilk = _gorevler.Count == 0 && _taslar.Count == 0;
        _durumlar = durumlar;
        _duzenler = duzenler;
        _taslar = taslar;
        // Tarihli görevler başlangıca göre, tarihsizler en altta
        _gorevler = gorevler
            .OrderBy(g => Baslangic(g) is null)
            .ThenBy(g => Baslangic(g) ?? DateTime.MaxValue)
            .ThenBy(g => g.Id).ToList();

        var tarihler = _gorevler.SelectMany(g => new[] { g.BaslangicTarihi, g.BitisTarihi })
            .Concat(_taslar.Select(t => (DateTime?)t.Tarih)).Where(t => t is not null).Select(t => t!.Value.Date)
            .Append(DateTime.Today).ToList();
        var bas = tarihler.Min().AddDays(-7);
        var son = tarihler.Max().AddDays(30);
        _ilkGun = bas.AddDays(-(((int)bas.DayOfWeek + 6) % 7)); // haftanın pazartesisinden başla
        _gunSayisi = Math.Max(60, (son - _ilkGun).Days + 1);
        KaydirmaAyarla();
        if (ilk) BugunuGoster();
        Invalidate();
    }

    public void BugunuGoster()
    {
        var x = (DateTime.Today - _ilkGun).Days * GunPx - AlanGenislik / 4;
        _yatay.Value = Math.Clamp(x, _yatay.Minimum, Math.Max(_yatay.Minimum, _yatay.Maximum - _yatay.LargeChange + 1));
        Invalidate();
    }

    public void OlcekAyarla(Olcek olcek)
    {
        if (olcek == _olcek) return;
        // Ekranın ortasındaki gün yerinde kalsın
        var orta = _ilkGun.AddDays((_yatay.Value + AlanGenislik / 2.0) / GunPx);
        _olcek = olcek;
        KaydirmaAyarla();
        var x = (int)((orta - _ilkGun).TotalDays * GunPx) - AlanGenislik / 2;
        _yatay.Value = Math.Clamp(x, 0, Math.Max(0, _yatay.Maximum - _yatay.LargeChange + 1));
        Invalidate();
    }

    private void KaydirmaAyarla()
    {
        _yatay.Maximum = Math.Max(0, _gunSayisi * GunPx);
        _yatay.LargeChange = Math.Max(1, AlanGenislik);
        _yatay.SmallChange = GunPx;
        _yatay.Enabled = _yatay.Maximum > AlanGenislik;
        if (_yatay.Value > Math.Max(0, _yatay.Maximum - _yatay.LargeChange + 1)) _yatay.Value = Math.Max(0, _yatay.Maximum - _yatay.LargeChange + 1);

        _dikey.Maximum = Math.Max(0, _gorevler.Count * SatirYuksekligi + 20);
        _dikey.LargeChange = Math.Max(1, AlanYukseklik);
        _dikey.SmallChange = SatirYuksekligi;
        _dikey.Enabled = _dikey.Maximum > AlanYukseklik;
        if (!_dikey.Enabled) _dikey.Value = 0;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var sb = SystemInformation.HorizontalScrollBarHeight;
        _yatay.SetBounds(SolGenislik, Height - sb, Math.Max(10, Width - SolGenislik - SystemInformation.VerticalScrollBarWidth), sb);
        _dikey.SetBounds(Width - SystemInformation.VerticalScrollBarWidth, AlanY, SystemInformation.VerticalScrollBarWidth, Math.Max(10, Height - AlanY - sb));
        KaydirmaAyarla();
    }

    private static DateTime? Baslangic(GorevOzetDto g) => (g.BaslangicTarihi ?? g.BitisTarihi)?.Date;
    private static DateTime? Bitis(GorevOzetDto g) => (g.BitisTarihi ?? g.BaslangicTarihi)?.Date;

    private int GunX(DateTime gun) => AlanX + (int)Math.Round((gun.Date - _ilkGun).TotalDays * GunPx) - _yatay.Value;
    private DateTime XGun(int x) => _ilkGun.AddDays(Math.Floor((x - AlanX + _yatay.Value) / (double)GunPx));
    private int SatirY(int i) => AlanY + i * SatirYuksekligi - _dikey.Value;

    private Rectangle? CubukAlani(int i, GorevOzetDto g)
    {
        var (bas, bit) = _surukleneni?.Id == g.Id && _surukleme != Surukleme.Yok ? (_onizBas, _onizBit) : (Baslangic(g), Bitis(g));
        if (bas is null || bit is null) return null;
        var x1 = GunX(bas.Value);
        var x2 = GunX(bit.Value.AddDays(1));
        return new Rectangle(x1, SatirY(i) + (SatirYuksekligi - CubukYuksekligi) / 2, Math.Max(GunPx, x2 - x1) - 1, CubukYuksekligi);
    }

    // ---------- Çizim ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using var yazi = Marka.Yazi(9f);
        using var kalin = Marka.Kalin(9f);
        using var kenar = new Pen(Marka.Kenar);

        // Izgara alanı
        g.SetClip(new Rectangle(AlanX, 0, AlanGenislik, Height - _yatay.Height));
        var ilkGorunen = XGun(AlanX).AddDays(-1);
        var sonGorunen = XGun(AlanX + AlanGenislik).AddDays(1);
        for (var gun = ilkGorunen; gun <= sonGorunen; gun = gun.AddDays(1))
        {
            var x = GunX(gun);
            if (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday && _olcek != Olcek.Ay)
                using (var b = new SolidBrush(Marka.Zemin)) g.FillRectangle(b, x, UstYukseklik, GunPx, Height);
            var ayirici = _olcek switch { Olcek.Gun => true, Olcek.Hafta => gun.DayOfWeek == DayOfWeek.Monday, _ => gun.Day == 1 };
            if (ayirici) g.DrawLine(kenar, x, UstYukseklik - 26, x, Height);
        }

        // Satırlar ve çubuklar
        g.SetClip(new Rectangle(AlanX, AlanY, AlanGenislik, AlanYukseklik));
        for (var i = 0; i < _gorevler.Count; i++)
        {
            var y = SatirY(i);
            if (y + SatirYuksekligi < AlanY || y > Height) continue;
            if (i == _uzerindeSatir)
                using (var b = new SolidBrush(Color.FromArgb(70, Marka.Kenar))) g.FillRectangle(b, AlanX, y, AlanGenislik, SatirYuksekligi);
            g.DrawLine(kenar, AlanX, y + SatirYuksekligi - 1, AlanX + AlanGenislik, y + SatirYuksekligi - 1);
            CubukCiz(g, i, _gorevler[i], kalin);
        }

        // Kilometre taşları: kesikli dikey çizgi ve üst şeritte elmas
        g.SetClip(new Rectangle(AlanX, UstYukseklik, AlanGenislik, Height - UstYukseklik - _yatay.Height));
        var etiketSonu = int.MinValue;
        var siradaki = _taslar.OrderBy(t => t.Tarih).ToList();
        for (var ti = 0; ti < siradaki.Count; ti++)
        {
            var t = siradaki[ti];
            var x = GunX(t.Tarih) + GunPx / 2;
            using var kesik = new Pen(Marka.Bordo) { DashStyle = DashStyle.Dash };
            g.DrawLine(kesik, x, UstYukseklik + TasSatiri, x, Height);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var y = UstYukseklik + TasSatiri / 2;
            using (var b = new SolidBrush(t.TamamlandiMi ? Marka.Yesil : Marka.Bordo))
                g.FillPolygon(b, [new Point(x, y - 7), new Point(x + 7, y), new Point(x, y + 7), new Point(x - 7, y)]);
            // Yakındaki taşların yazıları üst üste binmesin: sığmayan yazı kısaltılır ya da gizlenir (fare üstünde adı görünür)
            var sonraki = ti + 1 < siradaki.Count ? GunX(siradaki[ti + 1].Tarih) + GunPx / 2 - 12 : int.MaxValue;
            var yer = sonraki - (x + 10);
            if (x + 10 > etiketSonu && yer > 30)
            {
                var w = Math.Min(TextRenderer.MeasureText(g, t.Ad, kalin).Width, yer);
                TextRenderer.DrawText(g, t.Ad, kalin, new Rectangle(x + 10, y - 9, w, 18), Marka.Bordo, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
                etiketSonu = x + 10 + w;
            }
        }

        // Bugün çizgisi
        g.SetClip(new Rectangle(AlanX, 0, AlanGenislik, Height - _yatay.Height));
        var bx = GunX(DateTime.Today) + GunPx / 2;
        using (var bugun = new Pen(Marka.Kiremit, 2)) g.DrawLine(bugun, bx, UstYukseklik, bx, Height);
        g.ResetClip();

        UstCiz(g, yazi, kalin, kenar, bx);
        SolCiz(g, yazi, kenar);
        using (var b = new SolidBrush(Marka.Zemin)) g.FillRectangle(b, Width - _dikey.Width, Height - _yatay.Height, _dikey.Width, _yatay.Height);
    }

    private void CubukCiz(Graphics g, int i, GorevOzetDto o, Font kalin)
    {
        var alan = CubukAlani(i, o);
        if (alan is not { } r)
        {
            if (_duzenler)
                TextRenderer.DrawText(g, "Tarih yok · tarih vermek için sürükle", Marka.Yazi(8.5f), new Point(GunX(XGun(AlanX + 12)) + 6, SatirY(i) + 12), Marka.SoluMetin);
            return;
        }
        var renk = Renk(o);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Cizim.YuvarlakDoldur(g, r, 5, Color.FromArgb(o.KapaliMi ? 150 : 255, renk));
        if (o.IlerlemeYuzde > 0 && o.IlerlemeYuzde < 100 && !o.KapaliMi)
        {
            var ilerleme = new Rectangle(r.X, r.Y, Math.Max(6, r.Width * o.IlerlemeYuzde / 100), r.Height);
            using var koyu = new SolidBrush(Color.FromArgb(60, Color.Black));
            using var yol = Cizim.Yuvarlak(ilerleme, 5);
            g.FillPath(koyu, yol);
        }
        var metin = o.Baslik;
        var w = TextRenderer.MeasureText(g, metin, kalin).Width;
        // Çubuğun başı ekranın solunda kalmışsa yazı görünen kısımdan başlar
        var gorunenX = Math.Max(r.X, AlanX);
        var gorunenW = r.Right - gorunenX;
        if (w + 16 < gorunenW)
            TextRenderer.DrawText(g, metin, kalin, new Rectangle(gorunenX + 8, r.Y, gorunenW - 12, r.Height), Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        else
            TextRenderer.DrawText(g, metin, kalin, new Point(r.Right + 6, r.Y + 3), Marka.Metin);
    }

    private Color Renk(GorevOzetDto o)
    {
        if (o.KapaliMi) return Marka.Yesil;
        if (o.GeciktiMi) return Marka.Bordo;
        var sira = _durumlar.ToList().FindIndex(d => d.Id == o.DurumId);
        if (sira < 0) sira = _durumlar.ToList().FindIndex(d => string.Equals(d.Ad, o.DurumAdi, StringComparison.CurrentCultureIgnoreCase));
        return sira <= 0 ? Marka.SoluMetin : sira == 1 ? Mavi : Marka.Kiremit;
    }

    private void UstCiz(Graphics g, Font yazi, Font kalin, Pen kenar, int bugunX)
    {
        using (var b = new SolidBrush(Marka.KremAcik)) g.FillRectangle(b, 0, 0, Width, UstYukseklik);
        g.SetClip(new Rectangle(AlanX, 0, AlanGenislik, UstYukseklik + TasSatiri));
        var ilk = XGun(AlanX).AddDays(-1);
        var son = XGun(AlanX + AlanGenislik).AddDays(1);

        // Üst satır: ay adları (Ay ölçeğinde yıl)
        for (var ay = new DateTime(ilk.Year, ilk.Month, 1); ay <= son; ay = ay.AddMonths(1))
        {
            var x = Math.Max(AlanX + 4, GunX(ay) + 6);
            var ad = ay.ToString(_olcek == Olcek.Ay ? "yyyy" : "MMMM yyyy", Tr);
            if (_olcek == Olcek.Ay && ay.Month != 1 && ay != new DateTime(ilk.Year, ilk.Month, 1)) continue;
            TextRenderer.DrawText(g, ad, kalin, new Point(x, 8), Marka.Metin);
        }
        // Alt satır: günler, hafta başları ya da aylar
        for (var gun = ilk; gun <= son; gun = gun.AddDays(1))
        {
            var x = GunX(gun);
            string? etiket = _olcek switch
            {
                Olcek.Gun => gun.Day.ToString(),
                Olcek.Hafta => gun.DayOfWeek == DayOfWeek.Monday ? gun.ToString("d MMM", Tr) : null,
                _ => gun.Day == 1 ? gun.ToString("MMM", Tr) : null,
            };
            if (etiket is null) continue;
            var genislik = _olcek == Olcek.Gun ? GunPx : 7 * GunPx;
            var renk = gun.Date == DateTime.Today ? Marka.Kiremit : gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? Marka.SoluMetin : Marka.Metin;
            TextRenderer.DrawText(g, etiket, yazi, new Rectangle(x, 32, _olcek == Olcek.Gun ? genislik : 80, 22), renk,
                _olcek == Olcek.Gun ? TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter : TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
        // Bugün etiketi
        var bugun = "Bugün";
        var bw = TextRenderer.MeasureText(g, bugun, kalin).Width + 12;
        Cizim.YuvarlakDoldur(g, new Rectangle(bugunX - bw / 2, UstYukseklik - 4, bw, 20), 10, Marka.Kiremit);
        TextRenderer.DrawText(g, bugun, kalin, new Rectangle(bugunX - bw / 2, UstYukseklik - 4, bw, 20), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        g.ResetClip();

        g.DrawLine(kenar, 0, UstYukseklik, Width, UstYukseklik);
        g.DrawLine(kenar, 0, UstYukseklik + TasSatiri, Width, UstYukseklik + TasSatiri);
    }

    private void SolCiz(Graphics g, Font yazi, Pen kenar)
    {
        using (var b = new SolidBrush(Marka.KremAcik)) g.FillRectangle(b, 0, 0, SolGenislik, Height);
        g.DrawLine(kenar, SolGenislik - 1, 0, SolGenislik - 1, Height);
        g.DrawLine(kenar, 0, UstYukseklik, SolGenislik, UstYukseklik);
        g.DrawLine(kenar, 0, UstYukseklik + TasSatiri, SolGenislik, UstYukseklik + TasSatiri);

        // Köşe: ölçek seçici ve Bugün düğmesi
        using var secici = Marka.Kalin(9f);
        var x = 16;
        foreach (var (o, ad) in new[] { (Olcek.Gun, "Gün"), (Olcek.Hafta, "Hafta"), (Olcek.Ay, "Ay") })
        {
            var w = TextRenderer.MeasureText(ad, secici).Width + 20;
            var r = new Rectangle(x, 15, w, 28);
            _olcekAlanlari[o] = r;
            var secili = o == _olcek;
            Cizim.YuvarlakDoldur(g, r, 14, secili ? Marka.Yesil : Marka.KremAcik, secili ? null : Marka.Kenar);
            TextRenderer.DrawText(g, ad, secici, r, secili ? Color.White : Marka.Metin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            x += w + 6;
        }
        _bugunAlani = new Rectangle(x + 8, 15, TextRenderer.MeasureText("Bugün", secici).Width + 20, 28);
        Cizim.YuvarlakDoldur(g, _bugunAlani, 14, Marka.KremAcik, Marka.Kiremit);
        TextRenderer.DrawText(g, "Bugün", secici, _bugunAlani, Marka.Kiremit, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        using var tasYazi = Marka.Yazi(9f);
        TextRenderer.DrawText(g, _duzenler && !CokluProje ? "◆  Kilometre taşları (eklemek için şeride çift tıkla)" : "◆  Kilometre taşları",
            tasYazi, new Rectangle(16, UstYukseklik, SolGenislik - 20, TasSatiri), Marka.Bordo, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        g.SetClip(new Rectangle(0, AlanY, SolGenislik - 1, AlanYukseklik));
        using var baslik = Marka.Yazi(9.5f);
        for (var i = 0; i < _gorevler.Count; i++)
        {
            var y = SatirY(i);
            if (y + SatirYuksekligi < AlanY || y > Height) continue;
            var o = _gorevler[i];
            if (i == _uzerindeSatir)
                using (var b = new SolidBrush(Color.FromArgb(70, Marka.Kenar))) g.FillRectangle(b, 0, y, SolGenislik, SatirYuksekligi);
            g.DrawLine(kenar, 0, y + SatirYuksekligi - 1, SolGenislik, y + SatirYuksekligi - 1);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Renk(o))) g.FillEllipse(b, 16, y + SatirYuksekligi / 2 - 4, 8, 8);
            var sag = o.AtananAdi is null ? 12 : 44;
            if (CokluProje)
            {
                // İki satır: görev adı ve altında projesi
                TextRenderer.DrawText(g, o.Baslik, baslik, new Rectangle(32, y + 3, SolGenislik - 32 - sag, 18),
                    o.KapaliMi ? Marka.SoluMetin : Marka.Metin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, o.ProjeAdi, yazi, new Rectangle(32, y + 21, SolGenislik - 32 - sag, 16),
                    Marka.Kiremit, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
            else
                TextRenderer.DrawText(g, o.Baslik, baslik, new Rectangle(32, y, SolGenislik - 32 - sag, SatirYuksekligi),
                    o.KapaliMi ? Marka.SoluMetin : Marka.Metin, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (o.AtananAdi is { } ad)
                Cizim.Avatar(g, new Rectangle(SolGenislik - 38, y + 8, 24, 24), ad);
        }
        g.ResetClip();

        if (_gorevler.Count == 0)
            TextRenderer.DrawText(g, "Gösterilecek görev yok.", yazi, new Point(16, AlanY + 14), Marka.SoluMetin);
    }

    // ---------- Fare ----------

    private int SatirBul(int y) => y < AlanY ? -1 : (y - AlanY + _dikey.Value) / SatirYuksekligi is var i && i < _gorevler.Count ? i : -1;

    private KilometretasiDto? TasBul(Point p)
    {
        if (p.Y < UstYukseklik || p.Y > UstYukseklik + TasSatiri || p.X < AlanX) return null;
        return _taslar.FirstOrDefault(t => Math.Abs(GunX(t.Tarih) + GunPx / 2 - p.X) <= 9);
    }

    private (Surukleme Tur, GorevOzetDto? Gorev) Bul(Point p)
    {
        var i = SatirBul(p.Y);
        if (i < 0 || p.X < AlanX || p.X > AlanX + AlanGenislik) return (Surukleme.Yok, null);
        var o = _gorevler[i];
        if (CubukAlani(i, o) is not { } r) return (Surukleme.Yeni, o);
        if (p.Y < r.Top - 4 || p.Y > r.Bottom + 4) return (Surukleme.Yok, o);
        if (Math.Abs(p.X - r.Left) <= 6) return (Surukleme.Bas, o);
        if (Math.Abs(p.X - r.Right) <= 6) return (Surukleme.Bit, o);
        return r.Contains(p.X, r.Y + 1) ? (Surukleme.Tasi, o) : (Surukleme.Yok, o);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left) return;
        foreach (var (o, r) in _olcekAlanlari)
            if (r.Contains(e.Location)) { OlcekAyarla(o); return; }
        if (_bugunAlani.Contains(e.Location)) { BugunuGoster(); return; }

        var (tur, gorev) = Bul(e.Location);
        if (gorev is null || tur == Surukleme.Yok || !_duzenler && tur == Surukleme.Yeni) return;
        _surukleme = tur;
        _surukleneni = gorev;
        _surukleBasX = e.X;
        if (tur == Surukleme.Yeni) _onizBas = _onizBit = XGun(e.X);
        else (_onizBas, _onizBit) = (Baslangic(gorev), Bitis(gorev));
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_surukleneni is { } g && _surukleme != Surukleme.Yok && _duzenler)
        {
            var fark = (int)Math.Round((e.X - _surukleBasX) / (double)GunPx);
            var (bas, bit) = (Baslangic(g), Bitis(g));
            switch (_surukleme)
            {
                case Surukleme.Tasi: (_onizBas, _onizBit) = (bas?.AddDays(fark), bit?.AddDays(fark)); break;
                case Surukleme.Bas: _onizBas = Min(bas!.Value.AddDays(fark), bit!.Value); break;
                case Surukleme.Bit: _onizBit = Max(bit!.Value.AddDays(fark), bas!.Value); break;
                case Surukleme.Yeni:
                    var ilk = XGun(_surukleBasX);
                    var simdi = XGun(e.X);
                    (_onizBas, _onizBit) = simdi < ilk ? (simdi, ilk) : (ilk, simdi);
                    break;
            }
            Invalidate();
            return;
        }

        var (tur, _) = Bul(e.Location);
        Cursor = !_duzenler ? (tur == Surukleme.Tasi ? Cursors.Hand : Cursors.Default)
            : tur is Surukleme.Bas or Surukleme.Bit ? Cursors.SizeWE
            : tur == Surukleme.Tasi ? Cursors.SizeAll
            : tur == Surukleme.Yeni ? Cursors.Cross
            : _olcekAlanlari.Values.Any(r => r.Contains(e.Location)) || _bugunAlani.Contains(e.Location) || (e.X < SolGenislik && SatirBul(e.Y) >= 0) ? Cursors.Hand
            : Cursors.Default;
        var satir = SatirBul(e.Y);
        if (satir != _uzerindeSatir) { _uzerindeSatir = satir; Invalidate(); }
        var tas = TasBul(e.Location);
        if (tas != _ipucuTas)
        {
            _ipucuTas = tas;
            if (tas is null) _ipucu.Hide(this);
            else _ipucu.Show($"{tas.Ad} · {tas.Tarih.ToString("d MMMM yyyy", Tr)}", this, e.X + 12, e.Y + 16, 4000);
        }
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Capture = false;
        if (e.Button == MouseButtons.Right)
        {
            if (TasBul(e.Location) is { } tas) KilometretasiSagTiklandi?.Invoke(tas, e.Location);
            else if (SatirBul(e.Y) is var i && i >= 0) GorevSagTiklandi?.Invoke(_gorevler[i], e.Location);
            return;
        }
        if (e.Button != MouseButtons.Left) return;

        var g = _surukleneni;
        var tur = _surukleme;
        _surukleneni = null;
        _surukleme = Surukleme.Yok;

        if (g is not null && tur != Surukleme.Yok && _duzenler && Math.Abs(e.X - _surukleBasX) >= 3)
        {
            if (_onizBas != Baslangic(g) || _onizBit != Bitis(g))
                TarihDegisti?.Invoke(g, _onizBas, _onizBit);
            Invalidate();
            return;
        }
        Invalidate();

        // Sürükleme olmadan tıklama: görev satırı (sol liste ya da çubuk) görevi açar
        var satir = SatirBul(e.Y);
        if (satir >= 0 && (e.X < SolGenislik || tur == Surukleme.Tasi || g is not null && tur != Surukleme.Yeni))
            GorevAcildi?.Invoke(_gorevler[satir].Id);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (_duzenler && !CokluProje && e.Y >= UstYukseklik && e.Y <= UstYukseklik + TasSatiri && e.X > AlanX && TasBul(e.Location) is null)
            KilometretasiIstendi?.Invoke(XGun(e.X));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_uzerindeSatir != -1) { _uzerindeSatir = -1; Invalidate(); }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if ((ModifierKeys & Keys.Control) != 0)
        {
            OlcekAyarla(e.Delta > 0 ? (_olcek == Olcek.Ay ? Olcek.Hafta : Olcek.Gun) : (_olcek == Olcek.Gun ? Olcek.Hafta : Olcek.Ay));
            return;
        }
        var bar = (ModifierKeys & Keys.Shift) != 0 ? (ScrollBar)_yatay : _dikey;
        if (!bar.Enabled) bar = bar == _dikey ? _yatay : _dikey;
        var adim = bar == _yatay ? GunPx * 3 : SatirYuksekligi;
        bar.Value = Math.Clamp(bar.Value - Math.Sign(e.Delta) * adim, bar.Minimum, Math.Max(bar.Minimum, bar.Maximum - bar.LargeChange + 1));
    }
}
