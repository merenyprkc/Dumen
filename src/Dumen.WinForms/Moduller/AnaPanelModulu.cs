using System.Globalization;
using DevExpress.XtraEditors;
using Dumen.AI;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Moduller;

/// <summary>
/// Pano: girişten sonra açılan ekran. Selamlama ve günün özeti, üç özet kartı (aktif projeler,
/// geciken görevler, bu haftaki teslimler), proje ilerlemesi ve son etkinlikler. Arayüz kodla kurulur.
/// </summary>
public sealed class AnaPanelModulu : XtraUserControl, IYenilenebilir
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly IPanelServisi _panel;
    private readonly IOrnekVeriServisi _ornekVeri;
    private readonly GunlukOzetServisi _ozet;
    private readonly IOturum _oturum;
    private readonly IProjeServisi _projeler;

    private readonly Panel _kaydirma = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Marka.Zemin };
    private readonly LabelControl _lblSelam = Yazi.Olustur("", Marka.Kalin(20f), Marka.Bordo);
    private readonly LabelControl _lblOzet = Yazi.Olustur("", Marka.Yazi(11f), Marka.SoluMetin);
    private readonly LabelControl _lblTarih = Yazi.Olustur("", Marka.Yazi(10.5f), Marka.SoluMetin);
    private readonly OzetKarti _kartAktif, _kartGeciken, _kartTeslim;
    private readonly KartPanel _kartIlerleme = new(), _kartEtkinlik = new(), _kartBos = new();
    private readonly IlerlemeListesi _ilerleme = new();
    private readonly EtkinlikListesi _etkinlik = new();
    private readonly SimpleButton _btnOrnek = Dugme.Ikincil("Örnek veri ekle", 150, 40);
    private readonly SimpleButton _btnIlkProje = Dugme.Birincil("＋  İlk projeni oluştur", 210, 40);

    private PanelDto? _veri;
    private int _yukleme; // eski bir yüklemenin sonucu yenisini ezmesin

    public AnaPanelModulu(IPanelServisi panel, IOrnekVeriServisi ornekVeri, GunlukOzetServisi ozet, IOturum oturum, IProjeServisi projeler)
    {
        _panel = panel;
        _ornekVeri = ornekVeri;
        _ozet = ozet;
        _oturum = oturum;
        _projeler = projeler;
        Dock = DockStyle.Fill;
        BackColor = Marka.Zemin;

        _kartAktif = new OzetKarti("Aktif projeler", "", Marka.YesilAcik, Marka.Yesil);
        _kartGeciken = new OzetKarti("Geciken görevler", "", Marka.BordoAcik, Marka.Bordo);
        _kartTeslim = new OzetKarti("Bu haftaki teslimler", "", Marka.KiremitAcik, Marka.Kiremit);
        _kartAktif.Tiklandi += () => Ana?.Ac("projeler");
        _kartGeciken.Tiklandi += () => Ana?.Ac("gorevler");
        _kartTeslim.Tiklandi += () => Ana?.Ac("gorevler");

        Kur();
    }

    private AnaForm? Ana => FindForm() as AnaForm;

    // ---------- Arayüz ----------

    private void Kur()
    {
        _lblOzet.AutoSizeMode = LabelAutoSizeMode.Vertical;

        KartBasligi(_kartIlerleme, "Proje ilerlemesi", "Tüm projeler", () => Ana?.Ac("projeler"));
        _ilerleme.Location = new Point(20, 58);
        _ilerleme.ProjeTiklandi += ProjeyiAc;
        _kartIlerleme.Controls.Add(_ilerleme);

        KartBasligi(_kartEtkinlik, "Son etkinlikler", "Tümü", () => Ana?.Ac("gorevler"));
        _etkinlik.Location = new Point(20, 58);
        _kartEtkinlik.Controls.Add(_etkinlik);

        // Boş pano: kullanıcıyı ilk adıma yönlendirir
        var bosBaslik = Yazi.Olustur("Henüz bir projen yok", Marka.Kalin(15f), Marka.Metin);
        bosBaslik.Location = new Point(28, 26);
        var bosAciklama = Yazi.Olustur("Bir proje oluştur, görevlerini ekle; ilerlemesi burada görünsün.", Marka.Yazi(10.5f), Marka.SoluMetin);
        bosAciklama.Location = new Point(28, 62);
        _btnIlkProje.Location = new Point(28, 100);
        _btnIlkProje.Click += YeniProje;
        _btnOrnek.Location = new Point(250, 100);
        _btnOrnek.Click += OrnekVeriEkle_Click;
        _kartBos.Controls.AddRange([bosBaslik, bosAciklama, _btnIlkProje, _btnOrnek]);
        _kartBos.Size = new Size(600, 166);

        _kaydirma.Controls.AddRange([_lblSelam, _lblOzet, _lblTarih, _kartAktif, _kartGeciken, _kartTeslim, _kartIlerleme, _kartEtkinlik, _kartBos]);
        _kaydirma.Resize += (_, _) => Yerlestir();
        Controls.Add(_kaydirma);
    }

    private static void KartBasligi(KartPanel kart, string baslik, string baglanti, Action tikla)
    {
        var l = Yazi.Olustur(baslik, Marka.Kalin(13f), Marka.Bordo);
        l.Location = new Point(20, 18);
        var b = Dugme.Baglanti(baglanti, Marka.Metin, tikla);
        b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        kart.Controls.AddRange([l, b]);
        kart.Resize += (_, _) => b.Location = new Point(kart.Width - b.Width - 20, 22);
    }

    /// <summary>Yerleşim: içerik ekranın tamamına yayılır (çok geniş ekranda en fazla 1600px), 32px kenar boşluğu.</summary>
    private void Yerlestir()
    {
        const int kenar = 32, aralik = 16;
        var genislik = Math.Clamp(_kaydirma.ClientSize.Width - 2 * kenar, 560, 1600);
        var y = 28;

        _lblSelam.Location = new Point(kenar, y);
        _lblTarih.Location = new Point(kenar + genislik - _lblTarih.Width, y + 40);
        _lblOzet.Width = genislik - _lblTarih.Width - 24;
        _lblOzet.Location = new Point(kenar, y + 40);
        y += 40 + Math.Max(_lblOzet.Height, 22) + 20;

        var bos = _veri?.BosMu ?? false;
        _kartBos.Visible = bos;
        if (bos)
        {
            _kartBos.Location = new Point(kenar, y);
            _kartBos.Width = genislik;
            y += _kartBos.Height + aralik;
        }

        var kartGenislik = (genislik - 2 * aralik) / 3;
        foreach (var (k, i) in new[] { _kartAktif, _kartGeciken, _kartTeslim }.Select((k, i) => (k, i)))
            k.Bounds = new Rectangle(kenar + i * (kartGenislik + aralik), y, kartGenislik, 144);
        y += 144 + 22;

        var solGenislik = (int)((genislik - aralik) * 0.55);
        _ilerleme.Width = solGenislik - 40;
        _kartIlerleme.Bounds = new Rectangle(kenar, y, solGenislik, 58 + _ilerleme.Height + 14);
        _etkinlik.Width = genislik - aralik - solGenislik - 40;
        _kartEtkinlik.Bounds = new Rectangle(kenar + solGenislik + aralik, y, genislik - aralik - solGenislik, 58 + _etkinlik.Height + 14);

        // Kaydırma alanının sonunda biraz boşluk kalsın
        _kaydirma.AutoScrollMinSize = new Size(0, Math.Max(_kartIlerleme.Bottom, _kartEtkinlik.Bottom) + 32 - _kaydirma.AutoScrollPosition.Y);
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
            var panel = await _panel.GetirAsync();
            if (IsDisposed || no != _yukleme) return;
            Doldur(panel);

            // Özet önce kuralla yazılır, yapay zeka cevap verirse üstüne yazılır
            var (metin, yapayZeka) = await _ozet.OlusturAsync(panel);
            if (IsDisposed || no != _yukleme || !yapayZeka) return; // yapay zeka yoksa kendi cümlemiz kalır
            _lblOzet.Text = "✦ " + metin;
            Yerlestir();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) Program.HataGoster(ex);
        }
    }

    private void Doldur(PanelDto p)
    {
        _veri = p;
        var saat = DateTime.Now.Hour;
        var selam = saat < 5 ? "İyi geceler" : saat < 12 ? "Günaydın" : saat < 18 ? "İyi günler" : "İyi akşamlar";
        _lblSelam.Text = $"{selam}, {p.AdSoyad.Split(' ')[0]}";
        _lblTarih.Text = DateTime.Today.ToString("d MMMM, dddd", Tr);
        _lblOzet.Text = p.BosMu ? "Başlamak için bir proje oluştur ya da örnek veriyle dene." : OzetCumlesi(p);
        _btnOrnek.Visible = _oturum.YetkisiVarMi(Yetkiler.KullaniciYonet);

        _kartAktif.Ayarla(p.Kartlar.AktifProje.ToString(),
            p.BuAyBitenProje switch { 0 => "Bu ay biten proje yok", 1 => "Biri bu ay bitiyor", var n => $"{n} tanesi bu ay bitiyor" },
            Marka.SoluMetin, false);

        var geciken = p.Kartlar.GecikenGorev;
        _kartGeciken.Ayarla(geciken.ToString(), geciken > 0 ? "Hemen bak →" : "Geciken görevin yok", geciken > 0 ? Marka.Bordo : Marka.SoluMetin, geciken > 0);
        _kartGeciken.SayiRengi = geciken > 0 ? Marka.Bordo : Marka.Metin;

        var teslimler = p.BuHaftakiTeslimler;
        _kartTeslim.Ayarla(teslimler.Count.ToString(), teslimler.Count == 0 ? "Bu hafta teslim yok" : "En yakını " + GunAdi(teslimler[0].BitisTarihi!.Value),
            teslimler.Count > 0 ? Marka.Kiremit : Marka.SoluMetin, teslimler.Count > 0);

        _ilerleme.Doldur(p.Projeler
            .Where(x => x.Durum is not (ProjeDurumu.Tamamlandi or ProjeDurumu.IptalEdildi))
            .OrderBy(x => x.BitisTarihi ?? DateTime.MaxValue).Take(6).ToList());
        _etkinlik.Doldur(p.SonEtkinlikler.Take(5).ToList(), p.AdSoyad);
        Yerlestir();
    }

    /// <summary>Kartlarla aynı sayıları kullanan, samimi bir günlük özet cümlesi.</summary>
    private static string OzetCumlesi(PanelDto p)
    {
        var bugun = p.Gorevler.Count(g => g.BitisTarihi?.Date == DateTime.Today);
        var geciken = p.Kartlar.GecikenGorev;
        var s = bugun > 0 ? $"Bugün {bugun} görevin var." : $"{p.Kartlar.AcikGorev} açık görevin var.";
        if (p.Kartlar.AcikGorev == 0) s = "Üzerinde açık görev yok, tebrikler.";
        if (geciken == 1) s += " Biri gecikmiş, ona bakmak isteyebilirsin.";
        else if (geciken > 1) s += $" {geciken} tanesi gecikmiş, onlara bakmak isteyebilirsin.";
        return s;
    }

    private static string GunAdi(DateTime t) => (t.Date - DateTime.Today).Days switch
    {
        0 => "bugün",
        1 => "yarın",
        var n when n < 7 => t.ToString("dddd", Tr).ToLower(Tr),
        _ => t.ToString("d MMMM", Tr),
    };

    // ---------- İşlemler ----------

    private void ProjeyiAc(int projeId)
    {
        using var f = new ProjeFormu(_projeler, projeId);
        if (f.ShowDialog(FindForm()) == DialogResult.OK) Yenile();
    }

    private void YeniProje(object? sender, EventArgs e)
    {
        using var f = new ProjeFormu(_projeler);
        if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
        Bildirim.Goster(FindForm()!, "Proje oluşturuldu. Şimdi görevlerini ekleyebilirsin (Ctrl+N).");
        Yenile();
    }

    private async void OrnekVeriEkle_Click(object? sender, EventArgs e)
    {
        _btnOrnek.Enabled = false;
        try
        {
            await _ornekVeri.EkleAsync();
            Bildirim.Goster(FindForm()!, "Örnek projeler ve görevler eklendi.");
            await YukleAsync();
            if (Ana is { } ana) await ana.RozetleriGuncelleAsync();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
        finally
        {
            _btnOrnek.Enabled = true;
        }
    }
}

/// <summary>Panodaki özet kartı: başlık, sağ üstte renkli ikon, büyük sayı, altında açıklama ya da bağlantı.</summary>
internal sealed class OzetKarti : KartPanel
{
    private readonly string _baslik, _simge;
    private readonly Color _simgeZemin, _simgeRengi;
    private string _sayi = "–", _alt = "";
    private Color _altRengi = Marka.SoluMetin;
    private bool _baglanti, _uzerinde;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color SayiRengi { get; set; } = Marka.Metin;
    public event Action? Tiklandi;

    public OzetKarti(string baslik, string simge, Color simgeZemin, Color simgeRengi)
    {
        _baslik = baslik;
        _simge = simge;
        _simgeZemin = simgeZemin;
        _simgeRengi = simgeRengi;
        Cursor = Cursors.Hand;
    }

    public void Ayarla(string sayi, string alt, Color altRengi, bool baglanti)
    {
        _sayi = sayi;
        _alt = alt;
        _altRengi = altRengi;
        _baglanti = baglanti;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; KenarRengi = Marka.Yesil; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; KenarRengi = Marka.Kenar; Invalidate(); }
    protected override void OnClick(EventArgs e) { base.OnClick(e); Tiklandi?.Invoke(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        using var baslikFont = Marka.Yazi(10.5f);
        using var sayiFont = Marka.Kalin(28f);
        using var altFont = _baglanti ? Marka.Kalin(9.5f) : Marka.Yazi(9.5f);
        using var simgeFont = Marka.Simge(12f);

        TextRenderer.DrawText(g, _baslik, baslikFont, new Point(18, 28), Marka.Metin);
        var simge = new Rectangle(Width - 54, 18, 36, 36);
        Cizim.YuvarlakDoldur(g, simge, 8, _simgeZemin);
        TextRenderer.DrawText(g, _simge, simgeFont, simge, _simgeRengi, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, _sayi, sayiFont, new Point(14, 58), SayiRengi);
        TextRenderer.DrawText(g, _alt, altFont, new Point(18, 110), _altRengi);
        if (_uzerinde && _baglanti)
        {
            var w = TextRenderer.MeasureText(g, _alt, altFont).Width;
            using var kalem = new Pen(_altRengi);
            g.DrawLine(kalem, 20, 128, 16 + w, 128);
        }
    }
}

/// <summary>Projelerin adı, ilerleme yüzdesi, bitiş tarihi ve ilerleme çubuğu. Satıra tıklayınca proje açılır.</summary>
internal sealed class IlerlemeListesi : Control
{
    private const int Satir = 52;
    private static readonly CultureInfo Tr = new("tr-TR");
    private IReadOnlyList<ProjeOzetDto> _projeler = [];
    private int _uzerindeki = -1;

    public event Action<int>? ProjeTiklandi;

    public IlerlemeListesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Marka.KremAcik;
        Height = Satir;
    }

    public void Doldur(IReadOnlyList<ProjeOzetDto> projeler)
    {
        _projeler = projeler;
        Height = Math.Max(1, projeler.Count) * Satir;
        Invalidate();
    }

    /// <summary>Geçen süreye göre beklenenden 25 puan geride kalan ya da süresi geçen proje.</summary>
    public static bool GecikmeRiski(ProjeOzetDto p)
    {
        if (p.BitisTarihi is not { } bitis) return false;
        if (bitis.Date < DateTime.Today) return true;
        if (p.BaslangicTarihi is not { } bas || bitis <= bas) return false;
        var beklenen = (DateTime.Today - bas.Date).TotalDays / (bitis.Date - bas.Date).TotalDays * 100;
        return beklenen - p.TamamlanmaYuzde >= 25;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using var ad = Marka.Kalin(10.5f);
        using var kucuk = Marka.Yazi(9.5f);
        using var etiket = Marka.Yazi(8.5f);

        if (_projeler.Count == 0)
        {
            TextRenderer.DrawText(g, "Devam eden proje yok.", kucuk, new Point(0, 14), Marka.SoluMetin);
            return;
        }

        for (var i = 0; i < _projeler.Count; i++)
        {
            var p = _projeler[i];
            var y = i * Satir;
            if (i == _uzerindeki) Cizim.YuvarlakDoldur(g, new Rectangle(-6, y, Width + 12, Satir - 4), 6, Marka.Zemin);

            var sag = $"%{p.TamamlanmaYuzde}" + (p.BitisTarihi is { } b ? " · " + b.ToString("d MMM", Tr) : "");
            var sagGenislik = TextRenderer.MeasureText(g, sag, kucuk).Width;
            TextRenderer.DrawText(g, sag, kucuk, new Point(Width - sagGenislik, y + 6), Marka.SoluMetin);

            var adGenislik = Math.Min(TextRenderer.MeasureText(g, p.Ad, ad).Width, Width - sagGenislik - 140);
            TextRenderer.DrawText(g, p.Ad, ad, new Rectangle(0, y + 4, adGenislik, 22), Marka.Metin, TextFormatFlags.EndEllipsis);
            var risk = GecikmeRiski(p);
            if (risk)
                Cizim.Etiket(g, "◷ Gecikme riski", etiket, new Point(adGenislik + 8, y + 5), Marka.KiremitAcik, Marka.Kiremit);

            var bar = new Rectangle(0, y + 32, Width - 1, 7);
            Cizim.YuvarlakDoldur(g, bar, 3.5f, Marka.BarZemin);
            if (p.TamamlanmaYuzde > 0)
                Cizim.YuvarlakDoldur(g, new Rectangle(0, y + 32, Math.Max(7, bar.Width * p.TamamlanmaYuzde / 100), 7), 3.5f, Marka.Yesil);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var i = e.Y / Satir;
        if (i >= _projeler.Count) i = -1;
        if (i == _uzerindeki) return;
        _uzerindeki = i;
        Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerindeki = -1; Invalidate(); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var i = e.Y / Satir;
        if (i < _projeler.Count) ProjeTiklandi?.Invoke(_projeler[i].Id);
    }
}

/// <summary>Son etkinlikler: avatar, kişi adı, ne yaptığı ve ne zaman.</summary>
internal sealed class EtkinlikListesi : Control
{
    private const int Satir = 64;
    private IReadOnlyList<SonEtkinlikDto> _etkinlikler = [];
    private string _ben = "";

    public EtkinlikListesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Marka.KremAcik;
        Height = Satir;
    }

    public void Doldur(IReadOnlyList<SonEtkinlikDto> etkinlikler, string ben)
    {
        _etkinlikler = etkinlikler;
        _ben = ben;
        Height = Math.Max(1, etkinlikler.Count) * Satir;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using var ad = Marka.Kalin(10f);
        using var metin = Marka.Yazi(10f);
        using var kucuk = Marka.Yazi(8.5f);

        if (_etkinlikler.Count == 0)
        {
            TextRenderer.DrawText(g, "Henüz etkinlik yok.", metin, new Point(0, 14), Marka.SoluMetin);
            return;
        }

        for (var i = 0; i < _etkinlikler.Count; i++)
        {
            var et = _etkinlikler[i];
            var y = i * Satir;
            Cizim.Avatar(g, new Rectangle(0, y + 2, 32, 32), et.Kisi);
            var kisi = et.Kisi == _ben ? "Sen" : et.Kisi.Split(' ')[0];
            var adGenislik = TextRenderer.MeasureText(g, kisi + ",", ad, Size.Empty, TextFormatFlags.NoPadding).Width;
            TextRenderer.DrawText(g, kisi + ",", ad, new Point(44, y + 2), Marka.Metin, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, KucukHarf(et.Metin), metin, new Rectangle(44 + adGenislik + 4, y + 1, Width - 48 - adGenislik, 20), Marka.Metin,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Once(et.Tarih), kucuk, new Point(44, y + 24), Marka.SoluMetin, TextFormatFlags.NoPadding);
        }
    }

    private static string KucukHarf(string s) => s.Length > 0 && char.IsUpper(s[0]) && !s.StartsWith('"') ? char.ToLower(s[0], new CultureInfo("tr-TR")) + s[1..] : s;

    private static string Once(DateTime t)
    {
        var s = DateTime.Now - t;
        if (s.TotalMinutes < 1) return "az önce";
        if (s.TotalHours < 1) return $"{(int)s.TotalMinutes} dk önce";
        if (s.TotalDays < 1) return $"{(int)s.TotalHours} saat önce";
        if (s.TotalDays < 2) return "dün";
        return $"{(int)s.TotalDays} gün önce";
    }
}
