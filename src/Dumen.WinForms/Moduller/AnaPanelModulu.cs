using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Dumen.AI;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Moduller;

/// <summary>
/// Ana panel: girişten sonra açılan kullanıcı paneli. Özet kartları, projelerim, ekiplerim,
/// bana atanan görevler, yaklaşan tarihler ve son etkinlik. Arayüz kodla kurulur (tasarımcı dosyası yok).
/// </summary>
public sealed class AnaPanelModulu : XtraUserControl, IYenilenebilir
{
    private readonly IPanelServisi _panel;
    private readonly IOrnekVeriServisi _ornekVeri;
    private readonly GunlukOzetServisi _ozet;
    private readonly IOturum _oturum;

    private readonly LabelControl _lblSelam = new();
    private readonly LabelControl _lblOzet = new();
    private readonly SimpleButton _btnOrnek = new();
    private readonly LabelControl _lblAcik = new(), _lblGeciken = new(), _lblBiten = new(), _lblAktif = new();
    private readonly GridControl _gridProjeler = new(), _gridEkipler = new(), _gridGorevler = new(), _gridTarihler = new();
    private readonly ListBoxControl _lstEtkinlik = new();

    private int _yukleme; // eski bir yüklemenin sonucu yenisini ezmesin

    public AnaPanelModulu(IPanelServisi panel, IOrnekVeriServisi ornekVeri, GunlukOzetServisi ozet, IOturum oturum)
    {
        _panel = panel;
        _ornekVeri = ornekVeri;
        _ozet = ozet;
        _oturum = oturum;
        Dock = DockStyle.Fill;
        Padding = new Padding(8);
        KurulumYap();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode) await YukleAsync();
    }

    public async void Yenile() => await YukleAsync();

    // ---------- Veri ----------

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
            if (IsDisposed || no != _yukleme) return;
            _lblOzet.Text = (yapayZeka ? "✦ " : "") + metin;
        }
        catch (Exception ex)
        {
            if (!IsDisposed) Program.HataGoster(ex);
        }
    }

    private void Doldur(PanelDto p)
    {
        _lblSelam.Text = $"Merhaba, {p.AdSoyad}";
        _lblOzet.Text = p.BosMu
            ? "Henüz hiç proje, ekip veya görev yok."
            : p.KisaOzet();

        _btnOrnek.Visible = p.BosMu && _oturum.YetkisiVarMi(Yetkiler.KullaniciYonet);

        _lblAcik.Text = p.Kartlar.AcikGorev.ToString();
        _lblGeciken.Text = p.Kartlar.GecikenGorev.ToString();
        _lblBiten.Text = p.Kartlar.BuHaftaBiten.ToString();
        _lblAktif.Text = p.Kartlar.AktifProje.ToString();
        _lblGeciken.Appearance.ForeColor = p.Kartlar.GecikenGorev > 0 ? Marka.Uyari : Marka.Yesil;

        _gridProjeler.DataSource = p.Projeler;
        _gridEkipler.DataSource = p.Ekipler;
        _gridGorevler.DataSource = p.Gorevler;
        _gridTarihler.DataSource = p.YaklasanTarihler;

        _lstEtkinlik.Items.Clear();
        foreach (var e in p.SonEtkinlikler)
            _lstEtkinlik.Items.Add($"{e.Kisi}: {e.Metin}  ·  {Once(e.Tarih)}");
        if (p.SonEtkinlikler.Count == 0)
            _lstEtkinlik.Items.Add("Henüz etkinlik yok.");
    }

    private async void OrnekVeriEkle_Click(object? sender, EventArgs e)
    {
        _btnOrnek.Enabled = false;
        try
        {
            await _ornekVeri.EkleAsync();
            await YukleAsync();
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

    // ---------- Gezinme ----------

    private AnaForm? Ana => FindForm() as AnaForm;
    private void ProjelereGit() => Ana?.ModulAc<ProjeListesiModulu>("Projeler");
    private void GorevlereGit() => Ana?.ModulAc<AnaSayfaModulu>("Görevlerim");

    // ---------- Arayüz kurulumu ----------

    private void KurulumYap()
    {
        var kok = Tablo(1, [Boyut.Mutlak(64), Boyut.Mutlak(92), Boyut.Yuzde(38), Boyut.Yuzde(62)], []);
        kok.Controls.Add(BaslikPaneli(), 0, 0);
        kok.Controls.Add(KartSatiri(), 0, 1);

        var orta = Tablo(2, [Boyut.Yuzde(100)], [Boyut.Yuzde(62), Boyut.Yuzde(38)]);
        orta.Controls.Add(Grup("Projelerim", _gridProjeler), 0, 0);
        orta.Controls.Add(Grup("Ekiplerim", _gridEkipler), 1, 0);
        kok.Controls.Add(orta, 0, 2);

        var sag = Tablo(1, [Boyut.Yuzde(55), Boyut.Yuzde(45)], []);
        sag.Controls.Add(Grup("Yaklaşan tarihler", _gridTarihler), 0, 0);
        _lstEtkinlik.Dock = DockStyle.Fill;
        _lstEtkinlik.HorizontalScrollbar = true;
        sag.Controls.Add(Grup("Son etkinlik", _lstEtkinlik), 0, 1);

        var alt = Tablo(2, [Boyut.Yuzde(100)], [Boyut.Yuzde(62), Boyut.Yuzde(38)]);
        alt.Controls.Add(Grup("Bana atanan görevler", _gridGorevler), 0, 0);
        alt.Controls.Add(sag, 1, 0);
        kok.Controls.Add(alt, 0, 3);

        Controls.Add(kok);

        ProjeGridiKur();
        EkipGridiKur();
        GorevGridiKur();
        TarihGridiKur();
    }

    private Control BaslikPaneli()
    {
        var panel = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        _lblSelam.Appearance.Font = new Font("Segoe UI Semibold", 16f);
        _lblSelam.Appearance.Options.UseFont = true;
        _lblSelam.Location = new Point(6, 2);

        _lblOzet.Appearance.ForeColor = Marka.SoluMetin;
        _lblOzet.Appearance.Options.UseForeColor = true;
        _lblOzet.Location = new Point(8, 36);

        _btnOrnek.Text = "Örnek veri ekle";
        _btnOrnek.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnOrnek.Size = new Size(130, 30);
        _btnOrnek.Location = new Point(panel.Width - 140, 10);
        _btnOrnek.Visible = false;
        _btnOrnek.Click += OrnekVeriEkle_Click;

        panel.Controls.AddRange([_lblSelam, _lblOzet, _btnOrnek]);
        panel.SizeChanged += (_, _) => _btnOrnek.Left = panel.Width - _btnOrnek.Width - 10;
        return panel;
    }

    private Control KartSatiri()
    {
        var satir = Tablo(1, [Boyut.Yuzde(100)], [Boyut.Yuzde(25), Boyut.Yuzde(25), Boyut.Yuzde(25), Boyut.Yuzde(25)]);
        satir.Controls.Add(Kart("Açık görevlerim", _lblAcik, GorevlereGit), 0, 0);
        satir.Controls.Add(Kart("Geciken", _lblGeciken, GorevlereGit), 1, 0);
        satir.Controls.Add(Kart("Bu hafta biten", _lblBiten, null), 2, 0);
        satir.Controls.Add(Kart("Aktif projeler", _lblAktif, ProjelereGit), 3, 0);
        return satir;
    }

    private static Control Kart(string baslik, LabelControl sayi, Action? tikla)
    {
        var kart = new GroupControl { Dock = DockStyle.Fill, Margin = new Padding(4), ShowCaption = false };

        var lblBaslik = new LabelControl { Text = baslik, Location = new Point(12, 10) };
        lblBaslik.Appearance.ForeColor = Marka.SoluMetin;
        lblBaslik.Appearance.Options.UseForeColor = true;

        sayi.Text = "–";
        sayi.Location = new Point(12, 32);
        sayi.Appearance.Font = new Font("Segoe UI Semibold", 22f);
        sayi.Appearance.ForeColor = Marka.Yesil;
        sayi.Appearance.Options.UseFont = true;
        sayi.Appearance.Options.UseForeColor = true;
        kart.Appearance.BackColor = Marka.KremAcik;
        kart.Appearance.Options.UseBackColor = true;

        kart.Controls.AddRange([lblBaslik, sayi]);
        if (tikla is not null)
            foreach (Control c in new Control[] { kart, lblBaslik, sayi })
            {
                c.Cursor = Cursors.Hand;
                c.Click += (_, _) => tikla();
            }
        return kart;
    }

    private static GroupControl Grup(string baslik, Control icerik)
    {
        icerik.Dock = DockStyle.Fill;
        var g = new GroupControl { Text = baslik, Dock = DockStyle.Fill, Margin = new Padding(4) };
        g.Controls.Add(icerik);
        return g;
    }

    // ---------- Grid ayarları ----------

    private void ProjeGridiKur()
    {
        var gv = GridKur(_gridProjeler);
        Kolon(gv, "Kod", "Kod", 80, sabit: true);
        Kolon(gv, "Ad", "Proje", 160);
        var ilerleme = Kolon(gv, "TamamlanmaYuzde", "İlerleme", 120);
        var cubuk = new RepositoryItemProgressBar { ShowTitle = true, PercentView = false, Maximum = 100 };
        cubuk.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Custom;
        cubuk.DisplayFormat.FormatString = "0'%'";
        _gridProjeler.RepositoryItems.Add(cubuk);
        ilerleme.ColumnEdit = cubuk;
        Kolon(gv, "Durum", "Durum", 100);
        var bitis = Kolon(gv, "BitisTarihi", "Bitiş", 90, sabit: true);
        bitis.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        bitis.DisplayFormat.FormatString = "dd.MM.yyyy";

        gv.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == "Durum" && e.Value is ProjeDurumu d) e.DisplayText = Metinler.Durum(d);
        };
        // Süresi geçmiş ve bitmemiş projelerin bitiş tarihi kırmızı
        gv.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == "BitisTarihi" &&
                gv.GetRow(e.RowHandle) is ProjeOzetDto { BitisTarihi: { } t, TamamlanmaYuzde: < 100 } && t.Date < DateTime.Today)
                e.Appearance.ForeColor = Marka.Uyari;
        };
        gv.DoubleClick += (_, _) => ProjelereGit();
    }

    private void EkipGridiKur()
    {
        var gv = GridKur(_gridEkipler);
        Kolon(gv, "Ad", "Ekip", 130);
        Kolon(gv, "YoneticiAdi", "Yönetici", 110);
        Kolon(gv, "UyeSayisi", "Üye", 55, sabit: true);
    }

    private void GorevGridiKur()
    {
        var gv = GridKur(_gridGorevler);
        Kolon(gv, "Baslik", "Görev", 200);
        Kolon(gv, "ProjeAdi", "Proje", 120);
        Kolon(gv, "DurumAdi", "Durum", 90);
        Kolon(gv, "Oncelik", "Öncelik", 75, sabit: true);
        var bitis = Kolon(gv, "BitisTarihi", "Bitiş", 90, sabit: true);
        bitis.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        bitis.DisplayFormat.FormatString = "dd.MM.yyyy";

        gv.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == "Oncelik" && e.Value is Oncelik o) e.DisplayText = Metinler.Oncelik(o);
        };
        gv.RowStyle += (_, e) =>
        {
            if (gv.GetRow(e.RowHandle) is GorevOzetDto { GeciktiMi: true })
                e.Appearance.ForeColor = Marka.Uyari;
        };
        gv.DoubleClick += (_, _) => GorevlereGit();
    }

    private void TarihGridiKur()
    {
        var gv = GridKur(_gridTarihler);
        var tarih = Kolon(gv, "Tarih", "Tarih", 90, sabit: true);
        tarih.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        tarih.DisplayFormat.FormatString = "dd.MM.yyyy";
        Kolon(gv, "Baslik", "Ne", 170);
        Kolon(gv, "ProjeAdi", "Proje", 100);
        Kolon(gv, "TurAdi", "Tür", 90);
    }

    private static GridView GridKur(GridControl grid)
    {
        var gv = new GridView(grid);
        grid.MainView = gv;
        grid.ViewCollection.Add(gv);
        gv.OptionsBehavior.Editable = false;
        gv.OptionsView.ShowGroupPanel = false;
        gv.OptionsView.ShowIndicator = false;
        gv.OptionsView.ColumnAutoWidth = true;
        gv.OptionsSelection.EnableAppearanceFocusedCell = false;
        gv.OptionsSelection.EnableAppearanceFocusedRow = false; // seçili satır, gecikme rengini örtmesin
        return gv;
    }

    /// <param name="sabit">Kısa içerikli sütunlar (tarih, kod, sayı) daralıp kesilmesin diye sabit genişlikte tutulur.</param>
    private static GridColumn Kolon(GridView gv, string alan, string baslik, int genislik, bool sabit = false)
    {
        var k = gv.Columns.AddVisible(alan, baslik);
        k.Width = genislik;
        k.OptionsColumn.FixedWidth = sabit;
        return k;
    }

    // ---------- Yardımcılar ----------

    private static string Once(DateTime t)
    {
        var s = DateTime.Now - t;
        if (s.TotalMinutes < 1) return "az önce";
        if (s.TotalHours < 1) return $"{(int)s.TotalMinutes} dk önce";
        if (s.TotalDays < 1) return $"{(int)s.TotalHours} sa önce";
        return $"{(int)s.TotalDays} gün önce";
    }

    private readonly record struct Boyut(SizeType Tur, float Deger)
    {
        public static Boyut Mutlak(float px) => new(SizeType.Absolute, px);
        public static Boyut Yuzde(float yuzde) => new(SizeType.Percent, yuzde);
    }

    /// <summary>Verilen boyutlarla TableLayoutPanel kurar. Satır ya da sütun listesi boşsa tek eleman varsayılır.</summary>
    private static TableLayoutPanel Tablo(int sutunSayisi, Boyut[] satirlar, Boyut[] sutunlar)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(0) };
        if (sutunlar.Length == 0) sutunlar = Enumerable.Repeat(Boyut.Yuzde(100f / sutunSayisi), sutunSayisi).ToArray();
        t.ColumnCount = sutunlar.Length;
        t.RowCount = satirlar.Length;
        foreach (var s in sutunlar) t.ColumnStyles.Add(new ColumnStyle(s.Tur, s.Deger));
        foreach (var s in satirlar) t.RowStyles.Add(new RowStyle(s.Tur, s.Deger));
        return t;
    }
}

/// <summary>Enum değerlerinin arayüzde görünen Türkçe karşılıkları.</summary>
internal static class Metinler
{
    public static string Durum(ProjeDurumu d) => d switch
    {
        ProjeDurumu.Planlaniyor => "Planlanıyor",
        ProjeDurumu.Devam => "Devam ediyor",
        ProjeDurumu.Beklemede => "Beklemede",
        ProjeDurumu.Tamamlandi => "Tamamlandı",
        ProjeDurumu.IptalEdildi => "İptal edildi",
        _ => d.ToString(),
    };

    public static string Oncelik(Oncelik o) => o switch
    {
        Domain.Oncelik.Dusuk => "Düşük",
        Domain.Oncelik.Normal => "Normal",
        Domain.Oncelik.Yuksek => "Yüksek",
        Domain.Oncelik.Acil => "Acil",
        _ => o.ToString(),
    };
}
