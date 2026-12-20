using System.Drawing.Drawing2D;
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
/// Raporlar ekranı: dört özet sayı, proje ilerlemesi, görev durumları, kişi başına iş yükü ve geciken görevler.
/// Üstteki proje filtresi bütün raporu o projeye daraltır.
/// </summary>
public sealed class RaporlarModulu : XtraUserControl, IYenilenebilir
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private const int EnCokGeciken = 8;

    private readonly IRaporServisi _rapor;
    private readonly IOturum _oturum;

    private readonly XtraScrollableControl _kaydirma = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Marka.Zemin };
    private readonly LabelControl _lblBaslik = Yazi.Olustur("Raporlar", Marka.Kalin(20f), Marka.Bordo);
    private readonly LabelControl _lblAlt = Yazi.Olustur("", Marka.Yazi(10.5f), Marka.SoluMetin);
    private readonly ProjeSecici _proje = new();
    private readonly SayiKarti _kartBiten = new("Tamamlanan"), _kartAcik = new("Açık görev"), _kartGeciken = new("Geciken"), _kartYakin = new("7 gün içinde");
    private readonly RaporListesi _projeler = new("Proje yok."), _durumlar = new("Görev yok."),
        _isYuku = new("Açık görev yok."), _gecikenler = new("Geciken görev yok, her şey yolunda.");
    private readonly RaporKarti _kartProjeler, _kartDurumlar, _kartIsYuku, _kartGecikenler;

    private RaporDto? _veri;
    private int _yukleme;

    public RaporlarModulu(IRaporServisi rapor, IOturum oturum)
    {
        _rapor = rapor;
        _oturum = oturum;
        Dock = DockStyle.Fill;
        BackColor = Marka.Zemin;

        _kartProjeler = new RaporKarti("Proje ilerlemesi", _projeler);
        _kartDurumlar = new RaporKarti("Görev durumları", _durumlar);
        _kartIsYuku = new RaporKarti("İş yükü", _isYuku) { Gosterge = true };
        _kartGecikenler = new RaporKarti("Geciken görevler", _gecikenler);

        _proje.Degisti += Goster;
        _kaydirma.Controls.AddRange([_lblBaslik, _lblAlt, _proje, _kartBiten, _kartAcik, _kartGeciken, _kartYakin,
            _kartProjeler, _kartDurumlar, _kartIsYuku, _kartGecikenler]);
        _kaydirma.Resize += (_, _) => Yerlestir();
        Controls.Add(_kaydirma);
    }

    private AnaForm? Ana => FindForm() as AnaForm;

    private void Yerlestir()
    {
        const int kenar = 32, aralik = 16;
        var kayma = _kaydirma.AutoScrollPosition.Y;
        var genislik = Math.Clamp(_kaydirma.ClientSize.Width - 2 * kenar, 560, 1600);
        _lblBaslik.Location = new Point(kenar, 26 + kayma);
        _lblAlt.Location = new Point(kenar + 2, 68 + kayma);
        _proje.Bounds = new Rectangle(kenar + genislik - 240, 30 + kayma, 240, 36);

        var y = 108 + kayma;
        var w = (genislik - 3 * aralik) / 4;
        foreach (var (k, i) in new[] { _kartBiten, _kartAcik, _kartGeciken, _kartYakin }.Select((k, i) => (k, i)))
            k.Bounds = new Rectangle(kenar + i * (w + aralik), y, w, 116);
        y += 116 + aralik;

        // İki sütun; aynı satırdaki kartlar eşit yükseklikte
        var yari = (genislik - aralik) / 2;
        foreach (var (sol, sag) in new[] { (_kartProjeler, _kartDurumlar), (_kartIsYuku, _kartGecikenler) })
        {
            var h = Math.Max(sol.GerekenYukseklik, sag.GerekenYukseklik);
            sol.Bounds = new Rectangle(kenar, y, yari, h);
            sag.Bounds = new Rectangle(kenar + yari + aralik, y, genislik - yari - aralik, h);
            y += h + aralik;
        }
        _kaydirma.AutoScrollMinSize = new Size(0, y - kayma + 16);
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
        var no = ++_yukleme;
        try
        {
            var veri = await _rapor.GetirAsync();
            if (IsDisposed || no != _yukleme) return;
            _veri = veri;
            _proje.Doldur(veri.Projeler.Select(p => new SecenekDto(p.Id, p.Ad)));
            Goster();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) Program.HataGoster(ex);
        }
    }

    private void Goster()
    {
        if (_veri is null) return;
        var r = _veri.Hesapla(_proje.ProjeId);
        _lblAlt.Text = (_oturum.Kapsam == RolKapsami.Kendisi ? "Yalnızca sana atanan görevler" : "Ekibin bütün görevleri")
                       + " · " + DateTime.Today.ToString("d MMMM yyyy", Tr);

        _kartBiten.Ayarla("%" + r.TamamlanmaYuzde, $"{r.Biten}/{r.Toplam} görev bitti");
        _kartAcik.Ayarla(r.Acik.ToString(), r.Acik == 0 ? "Bekleyen iş yok" : "Henüz bitmedi");
        _kartGeciken.Ayarla(r.Geciken.ToString(), r.Geciken == 0 ? "Geciken yok" : "Son tarihi geçti", r.Geciken > 0);
        _kartYakin.Ayarla(r.YediGunIcinde.ToString(), r.YediGunIcinde == 0 ? "Yakında teslim yok" : "Teslim edilecek");

        _projeler.Doldur(r.Projeler.Select(p => new RaporSatiri(p.Ad,
            $"%{p.TamamlanmaYuzde} · {p.TamamlananGorevSayisi}/{p.GorevSayisi} görev", p.GorevSayisi, [(p.TamamlananGorevSayisi, false)],
            $"{p.Ad}\n{Metinler.Durum(p.Durum)}" + (p.BitisTarihi is { } b ? $" · Bitiş {b.ToString("d MMMM yyyy", Tr)}" : " · Bitiş tarihi yok"),
            () => Ana?.ProjeAc(p.Id))));

        var enCok = r.Durumlar.Select(d => d.Sayi).DefaultIfEmpty(1).Max();
        _durumlar.Doldur(r.Durumlar.Select(d => new RaporSatiri(d.Ad, d.Sayi.ToString(), enCok, [(d.Sayi, false)],
            $"{d.Ad}: {d.Sayi} görev (%{Math.Round(d.Sayi * 100.0 / r.Toplam)})")));

        var enYuklu = r.IsYuku.Select(k => k.Acik).DefaultIfEmpty(1).Max();
        _isYuku.Doldur(r.IsYuku.Select(k => new RaporSatiri(k.Ad,
            $"{k.Acik} açık" + (k.Geciken > 0 ? $" · {k.Geciken} geciken" : ""), enYuklu, [(k.Acik - k.Geciken, false), (k.Geciken, true)],
            $"{k.Ad}\n{k.Acik - k.Geciken} zamanında, {k.Geciken} geciken")));

        var satirlar = r.Gecikenler.Take(EnCokGeciken).Select(g => new RaporSatiri(g.Baslik,
            $"{(DateTime.Today - g.BitisTarihi!.Value.Date).Days} gün", 0, [],
            $"Son tarih: {g.BitisTarihi.Value.ToString("d MMMM yyyy", Tr)}. Açmak için tıkla.", () => Ana?.GorevAc(g.Id),
            $"{g.ProjeAdi} · {g.AtananAdi ?? RaporDto.Atanmamis}"));
        if (r.Gecikenler.Count > EnCokGeciken)
            satirlar = satirlar.Append(new RaporSatiri($"ve {r.Gecikenler.Count - EnCokGeciken} görev daha", "", 0, [], null, null, "Takvim ekranında hepsini görebilirsin"));
        _gecikenler.Doldur(satirlar);
        Yerlestir();
    }
}

/// <summary>Özet sayı kartı. Uyarı varsa sayı bordo yazılır.</summary>
internal sealed class SayiKarti(string baslik) : KartPanel
{
    private string _sayi = "–", _alt = "";
    private bool _uyari;

    public void Ayarla(string sayi, string alt, bool uyari = false)
    {
        (_sayi, _alt, _uyari) = (sayi, alt, uyari);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var baslikFont = Marka.Yazi(10.5f);
        using var sayiFont = Marka.Kalin(24f);
        using var altFont = Marka.Yazi(9.5f);
        var w = Width - 32;
        TextRenderer.DrawText(e.Graphics, baslik, baslikFont, new Rectangle(18, 14, w, 22), Marka.Metin, TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, _sayi, sayiFont, new Point(14, 36), _uyari ? Marka.Bordo : Marka.Metin);
        TextRenderer.DrawText(e.Graphics, _alt, altFont, new Rectangle(18, 84, w, 20), Marka.SoluMetin, TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Başlıklı rapor kartı. Gosterge açıksa sağ üstte "zamanında / geciken" renk açıklaması çizilir.</summary>
internal sealed class RaporKarti : KartPanel
{
    private readonly string _baslik;
    private readonly RaporListesi _liste;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Gosterge { get; init; }

    public int GerekenYukseklik => 58 + _liste.Height + 14;

    public RaporKarti(string baslik, RaporListesi liste)
    {
        _baslik = baslik;
        _liste = liste;
        liste.Location = new Point(20, 58);
        Controls.Add(liste);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_liste is not null) _liste.Width = Width - 40;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        using var f = Marka.Kalin(13f);
        TextRenderer.DrawText(g, _baslik, f, new Point(16, 18), Marka.Bordo);
        if (!Gosterge) return;
        using var kucuk = Marka.Yazi(9f);
        var x = Width - 20;
        foreach (var (metin, gecikti) in new[] { ("Geciken", true), ("Zamanında", false) })
        {
            x -= TextRenderer.MeasureText(g, metin, kucuk).Width;
            TextRenderer.DrawText(g, metin, kucuk, new Point(x, 23), Marka.SoluMetin);
            x -= 16;
            RaporListesi.Dilim(g, new Rectangle(x, 26, 12, 12), 3, gecikti);
            x -= 12;
        }
    }
}

/// <summary>Rapor satırı: ad, sağda değer, altında çubuk (Ust 0 ise çubuk yerine ikinci satır yazısı).</summary>
internal sealed record RaporSatiri(
    string Ad, string Deger, int Ust, IReadOnlyList<(int Sayi, bool Gecikti)> Dilimler,
    string? Ipucu = null, Action? Tikla = null, string? Aciklama = null);

/// <summary>Yatay çubuklu liste. Değerler her satırda yazıyla da durur, böylece renge bakmadan okunur.</summary>
internal sealed class RaporListesi : Control
{
    private const int Satir = 50;
    private readonly string _bosMetin;
    private readonly ToolTip _ipucu = new() { InitialDelay = 300 };
    private List<RaporSatiri> _satirlar = [];
    private int _uzerinde = -1;

    public RaporListesi(string bosMetin)
    {
        _bosMetin = bosMetin;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Marka.KremAcik;
        Height = Satir;
    }

    public void Doldur(IEnumerable<RaporSatiri> satirlar)
    {
        _satirlar = satirlar.ToList();
        _uzerinde = -1;
        Height = Math.Max(1, _satirlar.Count) * Satir;
        Invalidate();
    }

    /// <summary>Çubuk dilimi. Geciken dilim renkten başka çizgili desenle de ayrılır (renk körlüğü ve koyu tema için).</summary>
    public static void Dilim(Graphics g, Rectangle r, float yaricap, bool gecikti)
    {
        if (!gecikti) { Cizim.YuvarlakDoldur(g, r, yaricap, Marka.Yesil); return; }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var yol = Cizim.Yuvarlak(r, yaricap);
        using var firca = new HatchBrush(HatchStyle.WideUpwardDiagonal, Marka.BordoAcik, Marka.Bordo);
        g.FillPath(firca, yol);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using var ad = Marka.Kalin(10f);
        using var kucuk = Marka.Yazi(9.5f);
        if (_satirlar.Count == 0)
        {
            TextRenderer.DrawText(g, _bosMetin, kucuk, new Point(-3, 8), Marka.SoluMetin);
            return;
        }

        const TextFormatFlags bicim = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        for (var i = 0; i < _satirlar.Count; i++)
        {
            var s = _satirlar[i];
            var y = i * Satir;
            if (i == _uzerinde && s.Tikla is not null) Cizim.YuvarlakDoldur(g, new Rectangle(0, y, Width - 1, Satir - 4), 6, Marka.Zemin);
            var x = s.Tikla is not null ? 6 : 0; // tıklanabilir satırda vurgu zemini yazıya yapışmasın
            var w = Width - 2 * x - 1;
            var degerGenislik = TextRenderer.MeasureText(g, s.Deger, kucuk, Size.Empty, TextFormatFlags.NoPadding).Width;
            TextRenderer.DrawText(g, s.Deger, kucuk, new Point(x + w - degerGenislik, y + 5), Marka.SoluMetin, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, s.Ad, ad, new Rectangle(x, y + 4, w - degerGenislik - 12, 20), Marka.Metin, bicim);
            if (s.Aciklama is { } aciklama)
                TextRenderer.DrawText(g, aciklama, kucuk, new Rectangle(x, y + 24, w, 20), Marka.SoluMetin, bicim);
            if (s.Aciklama is not null) continue;

            Cizim.YuvarlakDoldur(g, new Rectangle(x, y + 30, w, 8), 4, Marka.BarZemin);
            var bas = x;
            foreach (var (sayi, gecikti) in s.Dilimler.Where(d => d.Sayi > 0))
            {
                var dilim = Math.Max(8, (int)((long)w * sayi / Math.Max(1, s.Ust)));
                dilim = Math.Min(dilim, x + w - bas);
                Dilim(g, new Rectangle(bas, y + 30, dilim, 8), 4, gecikti);
                bas += dilim + 2;
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var i = e.Y / Satir;
        if (i >= _satirlar.Count || e.Y < 0) i = -1;
        if (i == _uzerinde) return;
        _uzerinde = i;
        Cursor = i >= 0 && _satirlar[i].Tikla is not null ? Cursors.Hand : Cursors.Default;
        _ipucu.SetToolTip(this, i >= 0 ? _satirlar[i].Ipucu ?? "" : "");
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = -1; Invalidate(); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var i = e.Y / Satir;
        if (e.Button == MouseButtons.Left && i >= 0 && i < _satirlar.Count) _satirlar[i].Tikla?.Invoke();
    }
}
