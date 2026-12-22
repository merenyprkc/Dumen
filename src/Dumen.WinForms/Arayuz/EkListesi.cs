using System.Drawing.Drawing2D;
using System.IO;
using Dumen.Application.Dto;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Arayuz;

/// <summary>
/// Görevin ekleri: her satırda dosya türü rozeti, ad, boyut, yükleyen ve zaman. Satırın üzerine gelince "Aç",
/// "Kaydet" ve (yetkisi varsa) "Sil" çıkar; satıra çift tıklamak dosyayı açar. Dosya sürüklenirken bırakma alanına döner.
/// </summary>
internal sealed class EkListesi : Control
{
    private const int SatirYuksekligi = 52;
    private IReadOnlyList<EkDto> _ekler = [];
    private readonly List<string> _yuklenenler = [];
    private readonly List<(Rectangle Alan, EkDto Ek, string Islem)> _dugmeler = [];
    private int _uzerinde = -1;
    private bool _birakma;

    public event Action<EkDto>? Ac, Kaydet, Sil;

    /// <summary>Depo ayarlanmadıysa gösterilen açıklama; null ise liste çalışır.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? KapaliMetni { get; set; }

    public EkListesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Marka.KremAcik;
    }

    public void Goster(IReadOnlyList<EkDto> ekler)
    {
        _ekler = ekler;
        _uzerinde = -1;
        Invalidate();
    }

    public void YuklemeBasladi(string ad) { _yuklenenler.Add(ad); Invalidate(); }
    public void YuklemeBitti(string ad) { _yuklenenler.Remove(ad); Invalidate(); }

    /// <summary>Dosya pencerenin üzerine sürüklenirken bırakma alanı olarak çizilir.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Birakma { get => _birakma; set { if (_birakma == value) return; _birakma = value; Invalidate(); } }

    public int GerekenYukseklik
    {
        get
        {
            var satir = _ekler.Count + _yuklenenler.Count;
            if (_birakma) return Math.Clamp(satir * SatirYuksekligi, 90, 130);
            return KapaliMetni is not null || satir == 0 ? 56 : satir * SatirYuksekligi + 4;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        _dugmeler.Clear();
        using var yazi = Marka.Yazi(9.5f);
        using var kalin = Marka.Kalin(10f);
        using var kucuk = Marka.Yazi(8.5f);

        if (KapaliMetni is not null || _birakma || (_ekler.Count == 0 && _yuklenenler.Count == 0))
        {
            var alan = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var kalem = new Pen(_birakma ? Marka.Yesil : Marka.Kenar, _birakma ? 2 : 1) { DashStyle = DashStyle.Dash })
            {
                if (_birakma) Cizim.YuvarlakDoldur(g, alan, 8, Marka.YesilAcik);
                using var yol = Yol(alan, 8);
                g.DrawPath(kalem, yol);
            }
            var metin = _birakma ? "Bırak, dosyalar göreve eklensin"
                : KapaliMetni ?? "Dosya yok. Buraya sürükleyip bırakabilir ya da \"Dosya ekle\"ye basabilirsin.";
            TextRenderer.DrawText(g, metin, _birakma ? kalin : yazi, alan, _birakma ? Marka.Metin : Marka.SoluMetin,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            if (_birakma || KapaliMetni is not null || _ekler.Count == 0) return;
        }

        var y = 0;
        for (var i = 0; i < _ekler.Count; i++, y += SatirYuksekligi)
        {
            var ek = _ekler[i];
            var satir = new Rectangle(0, y, Width - 1, SatirYuksekligi - 4);
            var uzerinde = i == _uzerinde;
            Cizim.YuvarlakDoldur(g, satir, 8, uzerinde ? Marka.Zemin : Marka.KremAcik, Marka.Kenar);
            Rozet(g, new Rectangle(10, y + 9, 38, 30), ek.DosyaAdi);

            // Sağdaki düğmeler: satırın üzerindeyken görünür, adın yerini daraltır
            var sag = Width - 12;
            if (uzerinde)
            {
                foreach (var (islem, renk) in new[] { ("Sil", Marka.Bordo), ("Kaydet", Marka.Metin), ("Aç", Marka.Metin) })
                {
                    if (islem == "Sil" && !ek.SilebilirMi) continue;
                    var w = TextRenderer.MeasureText(g, islem, kalin).Width + 6;
                    var alan = new Rectangle(sag - w, y + 14, w, 22);
                    TextRenderer.DrawText(g, islem, kalin, alan, renk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    _dugmeler.Add((alan, ek, islem));
                    sag -= w + 10;
                }
            }

            var metinAlani = new Rectangle(58, y + 6, Math.Max(40, sag - 64), 20);
            TextRenderer.DrawText(g, ek.DosyaAdi, kalin, metinAlani, Marka.Metin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            var kim = ek.BenimMi ? "Sen" : ek.Yukleyen;
            TextRenderer.DrawText(g, $"{DosyaTurleri.Boyut(ek.Boyut)}  ·  {kim}  ·  {Zaman.Once(ek.Tarih)}", kucuk,
                new Rectangle(58, y + 26, metinAlani.Width, 18), Marka.SoluMetin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        foreach (var ad in _yuklenenler)
        {
            var satir = new Rectangle(0, y, Width - 1, SatirYuksekligi - 4);
            Cizim.YuvarlakDoldur(g, satir, 8, Marka.KremAcik, Marka.Kenar);
            Rozet(g, new Rectangle(10, y + 9, 38, 30), ad);
            TextRenderer.DrawText(g, ad, kalin, new Rectangle(58, y + 6, Width - 70, 20), Marka.SoluMetin, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "Yükleniyor...", kucuk, new Point(58, y + 26), Marka.SoluMetin);
            y += SatirYuksekligi;
        }
    }

    /// <summary>Dosya türünü gösteren küçük renkli kutu: resim yeşil, belge kiremit, diğerleri gri.</summary>
    private static void Rozet(Graphics g, Rectangle r, string ad)
    {
        var uzanti = Path.GetExtension(ad).TrimStart('.').ToUpperInvariant();
        if (uzanti.Length is 0 or > 4) uzanti = "DOSYA";
        var (zemin, yazi) = DosyaTurleri.ResimMi(ad) ? (Marka.YesilAcik, Marka.Yesil)
            : uzanti is "PDF" or "DOCX" or "DOC" or "XLSX" or "PPTX" or "TXT" or "MD" ? (Marka.KiremitAcik, Marka.Kiremit)
            : (Marka.BarZemin, Marka.SoluMetin);
        Cizim.YuvarlakDoldur(g, r, 6, zemin);
        using var f = Marka.Kalin(uzanti.Length > 3 ? 6.5f : 7.5f);
        TextRenderer.DrawText(g, uzanti, f, r, yazi, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    private static GraphicsPath Yol(Rectangle r, int yaricap)
    {
        var p = new GraphicsPath();
        var d = yaricap * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private int Satir(Point p) => KapaliMetni is null && p.Y / SatirYuksekligi is var i && i < _ekler.Count && p.Y % SatirYuksekligi < SatirYuksekligi - 4 ? i : -1;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var i = Satir(e.Location);
        if (i != _uzerinde) { _uzerinde = i; Invalidate(); }
        Cursor = _dugmeler.Any(d => d.Alan.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerinde = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        foreach (var (alan, ek, islem) in _dugmeler.ToList())
        {
            if (!alan.Contains(e.Location)) continue;
            (islem switch { "Aç" => Ac, "Kaydet" => Kaydet, _ => Sil })?.Invoke(ek);
            return;
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (Satir(e.Location) is var i and >= 0 && !_dugmeler.Any(d => d.Alan.Contains(e.Location))) Ac?.Invoke(_ekler[i]);
    }
}
