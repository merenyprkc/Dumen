using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Moduller;
using Microsoft.Extensions.DependencyInjection;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Görev detayı: solda başlık, durum, açıklama, alt görevler, ekler ve yorumlar; sağda ayrıntılar
/// (atanan, öncelik, tarihler, etiketler). Kaydet düğmesi yoktur: her değişiklik hemen kaydedilir,
/// başlık ve açıklama alandan çıkınca ya da pencere kapanırken kaydedilir.
/// </summary>
public sealed class GorevDetayFormu : XtraForm
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly IGorevServisi _gorevler;
    private readonly IGorevDetayServisi _detay;
    private readonly IProjeServisi _projeler;
    private readonly IOturum _oturum;
    private readonly IEkServisi _ekServisi;
    private readonly int _gorevId;
    private GorevDetayDto? _d;
    private IReadOnlyList<DurumDto> _durumlar = [];
    private bool _yukleniyor;
    private bool _metinDegisti;

    // Sol taraf
    private readonly Panel _sol = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Marka.KremAcik };
    private readonly LabelControl _lblProje = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.SoluMetin);
    private readonly TextEdit _txtBaslik = new();
    private readonly ImageComboBoxEdit _cmbDurum = new();
    private readonly SimpleButton _btnTamamla = Dugme.Ikincil("✓  Tamamlandı olarak işaretle", 250, 32);
    private readonly LabelControl _lblAciklama = Baslik("Açıklama");
    private readonly MemoEdit _txtAciklama = new();
    private readonly LabelControl _lblAlt = Baslik("Alt görevler");
    private readonly IlerlemeCubugu _altIlerleme = new();
    private readonly Panel _altListe = new() { BackColor = Marka.KremAcik };
    private readonly TextEdit _txtYeniAlt = new();
    private readonly LabelControl _lblEkler = Baslik("Ekler");
    private LabelControl _btnDosyaEkle = null!;
    private readonly EkListesi _ekListe = new();
    private readonly LabelControl _lblYorumlar = Baslik("Yorumlar");
    private readonly Panel _yorumListe = new() { BackColor = Marka.KremAcik };
    private readonly MemoEdit _txtYorum = new();
    private readonly SimpleButton _btnGonder = Dugme.Birincil("Gönder", 100, 32);

    // Sağ taraf
    private readonly Panel _sag = new() { Dock = DockStyle.Right, Width = 290, BackColor = Marka.Zemin, Padding = new Padding(20) };
    private readonly LookUpEdit _cmbAtanan = new();
    private readonly ImageComboBoxEdit _cmbOncelik = new();
    private readonly DateEdit _dtBaslangic = new(), _dtBitis = new();
    private readonly TextEdit _txtEtiketler = new();
    private readonly LabelControl _lblOlusturan = Yazi.Olustur("", Marka.Yazi(9f), Marka.SoluMetin);

    /// <summary>Pencerede bir şey değişti mi (çağıran ekran kendini yenilesin diye).</summary>
    public bool Degisti { get; private set; }
    /// <summary>Kullanıcı görevi sildiyse true; çağıran "Geri al" bildirimini gösterir.</summary>
    public bool Silindi { get; private set; }
    public string GorevBasligi => _d?.Ozet.Baslik ?? "";

    public GorevDetayFormu(IGorevServisi gorevler, IGorevDetayServisi detay, IProjeServisi projeler, IOturum oturum,
        IEkServisi ekServisi, int gorevId)
    {
        _ekServisi = ekServisi;

        IconOptions.Icon = Marka.Simgesi;
        _gorevler = gorevler;
        _detay = detay;
        _projeler = projeler;
        _oturum = oturum;
        _gorevId = gorevId;

        Text = "Görev";
        ClientSize = new Size(980, 700);
        MinimumSize = new Size(860, 560);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Marka.KremAcik;
        Kur();
    }

    /// <summary>Görev penceresini açar; silinirse "Geri al"lı bildirim gösterir. Bir şey değiştiyse true döner.</summary>
    public static bool Ac(Control kaynak, IServiceProvider servisler, int gorevId, Action? yenile = null)
    {
        var pencere = kaynak.FindForm() ?? kaynak;
        using var f = ActivatorUtilities.CreateInstance<GorevDetayFormu>(servisler, gorevId);
        f.ShowDialog(pencere);
        if (f.Silindi)
        {
            var detay = servisler.GetRequiredService<IGorevDetayServisi>();
            Bildirim.Goster(pencere, $"\"{f.GorevBasligi}\" silindi.", async () =>
            {
                try { await detay.GeriYukleAsync(gorevId); yenile?.Invoke(); }
                catch (Exception ex) { Program.HataGoster(ex); }
            });
        }
        if (f.Degisti || f.Silindi) yenile?.Invoke();
        return f.Degisti || f.Silindi;
    }

    // ---------- Arayüz ----------

    private static LabelControl Baslik(string metin) => Yazi.Olustur(metin, Marka.Kalin(11f), Marka.Metin);

    private void Kur()
    {
        var duzenler = _oturum.YetkisiVarMi(Yetkiler.GorevDuzenle);

        _txtBaslik.Properties.BorderStyle = BorderStyles.NoBorder;
        _txtBaslik.Properties.AutoHeight = false;
        _txtBaslik.Height = 40;
        _txtBaslik.Properties.Appearance.Font = Marka.Kalin(16f);
        _txtBaslik.Properties.Appearance.ForeColor = Marka.Metin;
        _txtBaslik.Properties.Appearance.BackColor = Marka.KremAcik;
        _txtBaslik.Properties.Appearance.Options.UseFont = _txtBaslik.Properties.Appearance.Options.UseForeColor = _txtBaslik.Properties.Appearance.Options.UseBackColor = true;
        _txtBaslik.Properties.MaxLength = 300;
        _txtBaslik.Properties.ReadOnly = !duzenler;
        _txtBaslik.EditValueChanged += (_, _) => { if (!_yukleniyor) _metinDegisti = true; };
        _txtBaslik.Leave += async (_, _) => await MetniKaydetAsync();

        _cmbDurum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbDurum.Properties.AutoHeight = false;
        _cmbDurum.Size = new Size(200, 32);
        _cmbDurum.Properties.ReadOnly = !duzenler;
        _cmbDurum.EditValueChanged += async (_, _) => { if (!_yukleniyor && _cmbDurum.EditValue is int id) await DurumAyarlaAsync(id); };
        _btnTamamla.Click += async (_, _) => await TamamlaAsync();
        _btnTamamla.Enabled = duzenler;

        _txtAciklama.Properties.NullValuePrompt = "Ayrıntı ekle: ne yapılacak, nereden başlanacak...";
        _txtAciklama.Properties.NullValuePromptShowForEmptyValue = true;
        _txtAciklama.Properties.Appearance.Font = Marka.Yazi(10f);
        _txtAciklama.Properties.Appearance.Options.UseFont = true;
        _txtAciklama.Properties.ReadOnly = !duzenler;
        _txtAciklama.Height = 110;
        _txtAciklama.EditValueChanged += (_, _) => { if (!_yukleniyor) _metinDegisti = true; };
        _txtAciklama.Leave += async (_, _) => await MetniKaydetAsync();

        _txtYeniAlt.Properties.NullValuePrompt = "＋ Alt görev ekle (yaz ve Enter'a bas)";
        _txtYeniAlt.Properties.NullValuePromptShowForEmptyValue = true;
        _txtYeniAlt.Properties.AutoHeight = false;
        _txtYeniAlt.Height = 32;
        _txtYeniAlt.Enabled = duzenler;
        _txtYeniAlt.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await AltGorevEkleAsync();
        };

        _txtYorum.Properties.NullValuePrompt = "Yorum yaz... (Ctrl+Enter ile gönder)";
        _txtYorum.Properties.NullValuePromptShowForEmptyValue = true;
        _txtYorum.Height = 64;
        _txtYorum.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || !e.Control) return;
            e.SuppressKeyPress = true;
            await YorumGonderAsync();
        };
        _btnGonder.Click += async (_, _) => await YorumGonderAsync();
        _txtYorum.Enabled = _btnGonder.Enabled = _oturum.YetkisiVarMi(Yetkiler.YorumEkle);

        EkleriKur();

        _sol.Controls.AddRange([_lblProje, _txtBaslik, _cmbDurum, _btnTamamla, _lblAciklama, _txtAciklama,
            _lblAlt, _altIlerleme, _altListe, _txtYeniAlt, _lblEkler, _btnDosyaEkle, _ekListe,
            _lblYorumlar, _yorumListe, _txtYorum, _btnGonder]);
        _sol.Resize += (_, _) => Diz();

        SagiKur(duzenler);
        Controls.Add(_sol);
        Controls.Add(_sag);
    }

    private void SagiKur(bool duzenler)
    {
        var y = 20;
        var baslik = Baslik("Ayrıntılar");
        baslik.Location = new Point(20, y);
        _sag.Controls.Add(baslik);
        y += 40;

        Alan("Atanan", _cmbAtanan, ref y);
        _cmbAtanan.Properties.NullText = "Atanmadı";
        _cmbAtanan.Properties.ShowHeader = _cmbAtanan.Properties.ShowFooter = false;
        _cmbAtanan.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _cmbAtanan.EditValueChanged += async (_, _) => await AlanKaydetAsync(d => d.AtananId = _cmbAtanan.EditValue as int?);

        Alan("Öncelik", _cmbOncelik, ref y);
        _cmbOncelik.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var o in Enum.GetValues<Oncelik>())
            _cmbOncelik.Properties.Items.Add(new ImageComboBoxItem(Metinler.Oncelik(o), o));
        _cmbOncelik.EditValueChanged += async (_, _) => await AlanKaydetAsync(d => d.Oncelik = (Oncelik)_cmbOncelik.EditValue);

        Alan("Başlangıç", _dtBaslangic, ref y);
        Alan("Son tarih", _dtBitis, ref y);
        foreach (var dt in new[] { _dtBaslangic, _dtBitis })
        {
            dt.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
            dt.Properties.NullText = "Tarih yok";
        }
        _dtBaslangic.EditValueChanged += async (_, _) => await AlanKaydetAsync(d => d.BaslangicTarihi = _dtBaslangic.EditValue as DateTime?);
        _dtBitis.EditValueChanged += async (_, _) => await AlanKaydetAsync(d => d.BitisTarihi = _dtBitis.EditValue as DateTime?);

        Alan("Etiketler", _txtEtiketler, ref y);
        _txtEtiketler.Properties.NullValuePrompt = "Virgülle ayır: tasarım, acil";
        _txtEtiketler.Properties.NullValuePromptShowForEmptyValue = true;
        _txtEtiketler.Leave += async (_, _) => await EtiketleriKaydetAsync();
        _txtEtiketler.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await EtiketleriKaydetAsync(); } };

        foreach (var c in new Control[] { _cmbAtanan, _cmbOncelik, _dtBaslangic, _dtBitis, _txtEtiketler })
            c.Enabled = duzenler;

        _lblOlusturan.Location = new Point(20, y + 6);
        _lblOlusturan.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblOlusturan.Width = 250;
        _sag.Controls.Add(_lblOlusturan);

        var sil = Dugme.Baglanti("Görevi sil", Marka.Bordo, async () => await SilAsync(), altiCizili: false);
        sil.Appearance.Font = Marka.Kalin(10f);
        sil.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        sil.Location = new Point(20, _sag.Height - 44);
        _sag.Controls.Add(sil);
        _sag.Resize += (_, _) => sil.Top = _sag.Height - 44;
        _sag.Paint += (_, e) =>
        {
            using var kalem = new Pen(Marka.Kenar);
            e.Graphics.DrawLine(kalem, 0, 0, 0, _sag.Height);
        };
    }

    private void Alan(string metin, Control kutu, ref int y)
    {
        var l = Yazi.Olustur(metin, Marka.Yazi(9.5f), Marka.SoluMetin);
        l.Location = new Point(20, y);
        kutu.Location = new Point(20, y + 20);
        kutu.Size = new Size(250, 30);
        if (kutu is BaseEdit be) { be.Properties.AutoHeight = false; }
        _sag.Controls.AddRange([l, kutu]);
        y += 62;
    }

    /// <summary>Sol taraftaki bölümleri yukarıdan aşağı dizer.</summary>
    private void Diz()
    {
        var x = 32;
        var w = Math.Max(300, _sol.ClientSize.Width - 2 * x);
        var y = 24 + _sol.AutoScrollPosition.Y;

        _lblProje.Location = new Point(x + 2, y); y += 24;
        _txtBaslik.SetBounds(x - 2, y, w, 40); y += 50;
        _cmbDurum.Location = new Point(x, y);
        _btnTamamla.Location = new Point(x + _cmbDurum.Width + 10, y); y += 52;

        _lblAciklama.Location = new Point(x, y); y += 28;
        _txtAciklama.SetBounds(x, y, w, 110); y += 128;

        _lblAlt.Location = new Point(x, y);
        _altIlerleme.SetBounds(x + _lblAlt.Width + 70, y + 9, Math.Max(60, w - _lblAlt.Width - 70), 6);
        y += 30;
        _altListe.SetBounds(x, y, w, AltListeyiDiz(w)); y += _altListe.Height + 4;
        _txtYeniAlt.SetBounds(x, y, w, 32); y += 52;

        _lblEkler.Location = new Point(x, y);
        _btnDosyaEkle.Location = new Point(x + w - _btnDosyaEkle.Width, y + 3); y += 30;
        _ekListe.SetBounds(x, y, w, _ekListe.GerekenYukseklik); y += _ekListe.Height + 20;

        _lblYorumlar.Location = new Point(x, y); y += 30;
        _yorumListe.SetBounds(x, y, w, YorumlariDiz(w)); y += _yorumListe.Height + 6;
        _txtYorum.SetBounds(x, y, w, 64); y += 72;
        _btnGonder.Location = new Point(x + w - _btnGonder.Width, y); y += 48;

        _sol.AutoScrollMinSize = new Size(0, y - _sol.AutoScrollPosition.Y);
        // Pencere daralınca eski konumlardan kalan yatay kaydırma çubuğu kapanır (bölümler hep genişliğe sığar)
        if (_sol.HorizontalScroll.Visible) { _sol.AutoScroll = false; _sol.AutoScroll = true; }
        _sol.Invalidate();
    }

    private int AltListeyiDiz(int w)
    {
        var y = 0;
        foreach (Control satir in _altListe.Controls)
        {
            satir.SetBounds(0, y, w, 30);
            y += 32;
        }
        return y;
    }

    private int YorumlariDiz(int w)
    {
        var y = 0;
        foreach (YorumSatiri satir in _yorumListe.Controls)
        {
            satir.Width = w;
            satir.Height = satir.GerekenYukseklik(w);
            satir.Location = new Point(0, y);
            y += satir.Height + 6;
        }
        return Math.Max(y, 0);
    }

    // ---------- Veri ----------

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await YukleAsync();
        _txtBaslik.Select(_txtBaslik.Text.Length, 0);
        await EkleriYukleAsync();
    }

    private async Task YukleAsync()
    {
        try
        {
            _d = await _detay.DetayGetirAsync(_gorevId);
            if (_d is null)
            {
                XtraMessageBox.Show(this, "Bu görev bulunamadı; silinmiş olabilir.", "Görev", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
                return;
            }
            if (_durumlar.Count == 0)
            {
                _durumlar = await _detay.DurumlariGetirAsync(_d.Ozet.ProjeId);
                foreach (var d in _durumlar) _cmbDurum.Properties.Items.Add(new ImageComboBoxItem(d.Ad, (object)d.Id));
                var uyeler = await _projeler.UyeleriGetirAsync(_d.Ozet.ProjeId);
                var secenekler = uyeler.Select(u => new SecenekDto(u.KullaniciId, u.AdSoyad)).ToList();
                if (_d.Ozet.AtananId is { } a && secenekler.All(s => s.Id != a))
                    secenekler.Add(new SecenekDto(a, _d.Ozet.AtananAdi ?? "?"));
                _cmbAtanan.Properties.DataSource = secenekler;
                _cmbAtanan.Properties.DisplayMember = nameof(SecenekDto.Ad);
                _cmbAtanan.Properties.ValueMember = nameof(SecenekDto.Id);
                _cmbAtanan.Properties.Columns.Clear();
                _cmbAtanan.Properties.Columns.Add(new LookUpColumnInfo(nameof(SecenekDto.Ad), "Ad"));
            }
            Doldur();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private void Doldur()
    {
        var d = _d!;
        var o = d.Ozet;
        _yukleniyor = true;
        try
        {
            Text = o.Baslik;
            _lblProje.Text = o.ProjeAdi + (o.UstGorevId is null ? "" : "  ›  alt görev");
            if (!_metinDegisti)
            {
                _txtBaslik.Text = o.Baslik;
                _txtAciklama.Text = d.Aciklama ?? "";
            }
            _cmbDurum.EditValue = o.DurumId;
            _btnTamamla.Text = o.KapaliMi ? "↺  Yeniden aç" : "✓  Tamamlandı olarak işaretle";
            _btnTamamla.Width = o.KapaliMi ? 150 : 250;

            _cmbAtanan.EditValue = o.AtananId;
            _cmbOncelik.EditValue = o.Oncelik;
            _dtBaslangic.EditValue = o.BaslangicTarihi;
            _dtBitis.EditValue = o.BitisTarihi;
            if (!_txtEtiketler.Focused) _txtEtiketler.Text = string.Join(", ", d.Etiketler);
            var kim = d.OlusturanAdi is null ? "" : d.OlusturanAdi + " · ";
            _lblOlusturan.Text = $"Oluşturan: {kim}{d.OlusturmaTarihi.ToString("d MMMM yyyy", Tr)}";

            var biten = d.Maddeler.Count(m => m.TamamlandiMi);
            _lblAlt.Text = d.Maddeler.Count == 0 ? "Alt görevler" : $"Alt görevler   {biten}/{d.Maddeler.Count}";
            _altIlerleme.Oran = d.Maddeler.Count == 0 ? 0 : (float)biten / d.Maddeler.Count;
            _altIlerleme.Visible = d.Maddeler.Count > 0;
            AltGorevleriOlustur(d.Maddeler);
            YorumlariOlustur(d.Yorumlar);
        }
        finally
        {
            _yukleniyor = false;
        }
        Diz();
    }

    private void AltGorevleriOlustur(IReadOnlyList<KontrolMaddesiDto> maddeler)
    {
        foreach (Control c in _altListe.Controls.Cast<Control>().ToList()) c.Dispose();
        var duzenler = _oturum.YetkisiVarMi(Yetkiler.GorevDuzenle);
        foreach (var m in maddeler)
        {
            var satir = new Panel { BackColor = Marka.KremAcik };
            var chk = new CheckEdit { Text = m.Metin, Checked = m.TamamlandiMi, Enabled = duzenler, Location = new Point(0, 4), BackColor = Color.Transparent };
            chk.Properties.Appearance.Font = m.TamamlandiMi ? Marka.Yazi(10f, FontStyle.Strikeout) : Marka.Yazi(10f);
            chk.Properties.Appearance.ForeColor = m.TamamlandiMi ? Marka.SoluMetin : Marka.Metin;
            chk.Properties.Appearance.Options.UseFont = chk.Properties.Appearance.Options.UseForeColor = true;
            chk.CheckedChanged += async (_, _) => await Islem(() => _detay.MaddeAyarlaAsync(m.Id, chk.Checked));
            var sil = Dugme.Baglanti("✕", Marka.SoluMetin, async () => await Islem(() => _detay.MaddeSilAsync(m.Id)), altiCizili: false);
            sil.Visible = duzenler;
            new ToolTip().SetToolTip(sil, "Alt görevi sil");
            satir.Controls.AddRange([chk, sil]);
            satir.Resize += (_, _) => { chk.Width = satir.Width - 40; sil.Location = new Point(satir.Width - 20, 6); };
            _altListe.Controls.Add(satir);
        }
    }

    private void YorumlariOlustur(IReadOnlyList<YorumDto> yorumlar)
    {
        foreach (Control c in _yorumListe.Controls.Cast<Control>().ToList()) c.Dispose();
        if (yorumlar.Count == 0)
        {
            _yorumListe.Controls.Add(new YorumSatiri(null));
            return;
        }
        foreach (var y in yorumlar) _yorumListe.Controls.Add(new YorumSatiri(y));
    }

    // ---------- İşlemler ----------

    /// <summary>Bir işlemi yapar, pencereyi yeniden yükler; hata olursa gösterir.</summary>
    private async Task Islem(Func<Task> islem)
    {
        if (_yukleniyor) return;
        try
        {
            await islem();
            Degisti = true;
            await YukleAsync();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
            await YukleAsync();
        }
    }

    private async Task AlanKaydetAsync(Action<GorevKaydetDto> degistir)
    {
        if (_yukleniyor || _d is null) return;
        var dto = _d.KaydetDto();
        dto.Baslik = _txtBaslik.Text;
        dto.Aciklama = BosIseNull(_txtAciklama.Text);
        degistir(dto);
        await Islem(async () => { await _gorevler.KaydetAsync(dto); _metinDegisti = false; });
    }

    private async Task MetniKaydetAsync()
    {
        if (!_metinDegisti || _d is null) return;
        if (string.IsNullOrWhiteSpace(_txtBaslik.Text))
        {
            _yukleniyor = true;
            _txtBaslik.Text = _d.Ozet.Baslik; // boş başlık kaydedilmez, eskisine döner
            _yukleniyor = false;
        }
        await AlanKaydetAsync(_ => { });
    }

    private static string? BosIseNull(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private Task DurumAyarlaAsync(int durumId) =>
        _d?.Ozet.DurumId == durumId ? Task.CompletedTask : Islem(() => _detay.TasiAsync(_gorevId, durumId));

    private async Task TamamlaAsync()
    {
        if (_d is null || _durumlar.Count == 0) return;
        var hedef = _d.Ozet.KapaliMi
            ? _durumlar.FirstOrDefault(d => !d.KapanisMi)
            : _durumlar.LastOrDefault(d => d.KapanisMi);
        if (hedef is null) return;
        await Islem(() => _detay.TasiAsync(_gorevId, hedef.Id));
    }

    private async Task AltGorevEkleAsync()
    {
        var metin = _txtYeniAlt.Text.Trim();
        if (metin.Length == 0) return;
        await Islem(() => _detay.MaddeEkleAsync(_gorevId, metin));
        _txtYeniAlt.Text = "";
        _txtYeniAlt.Focus();
    }

    private async Task YorumGonderAsync()
    {
        var metin = _txtYorum.Text.Trim();
        if (metin.Length == 0) { _txtYorum.Focus(); return; }
        await Islem(() => _detay.YorumEkleAsync(_gorevId, metin));
        _txtYorum.Text = "";
        _sol.AutoScrollPosition = new Point(0, _sol.AutoScrollMinSize.Height);
    }

    private async Task EtiketleriKaydetAsync()
    {
        if (_d is null) return;
        var yeni = _txtEtiketler.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (yeni.SequenceEqual(_d.Etiketler)) return;
        await Islem(() => _detay.EtiketleriAyarlaAsync(_gorevId, yeni));
    }

    private async Task SilAsync()
    {
        if (_d is null) return;
        try
        {
            await _gorevler.SilAsync(_gorevId);
            Silindi = true;
            _metinDegisti = false;
            Close();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    // ---------- Ekler ----------

    /// <summary>Okunan en büyük dosya; resimler küçültüldüğü için yüklenen hali çok daha küçük olur.</summary>
    private const long EnBuyukOkunan = 60L * 1024 * 1024;

    private void EkleriKur()
    {
        var ekleyebilir = _oturum.YetkisiVarMi(Yetkiler.YorumEkle) && _ekServisi.Hazir;
        _btnDosyaEkle = Dugme.Baglanti("＋ Dosya ekle", Marka.Yesil, DosyaSec, altiCizili: false);
        _btnDosyaEkle.Visible = ekleyebilir;
        _ekListe.KapaliMetni = !_ekServisi.Hazir
            ? "Dosya ekleme henüz açık değil. Dosyaların saklanacağı yer ayarlanınca burada görünecek."
            : null;
        _ekListe.Ac += async ek => await EkiAcAsync(ek);
        _ekListe.Kaydet += async ek => await EkiKaydetAsync(ek);
        _ekListe.Sil += async ek => await EkiSilAsync(ek);
        if (!ekleyebilir) return;

        // Pencerenin herhangi bir yerine bırakılan dosyalar göreve eklenir
        foreach (var c in new Control[] { this, _sol, _sag, _ekListe, _altListe, _yorumListe })
        {
            c.AllowDrop = true;
            c.DragEnter += (_, e) => SurukleniyorMu(e);
            c.DragOver += (_, e) => SurukleniyorMu(e);
            c.DragLeave += (_, _) => BirakmaBitti();
            c.DragDrop += async (_, e) =>
            {
                BirakmaBitti();
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] dosyalar) await DosyalariYukleAsync(dosyalar);
            };
        }
    }

    private void SurukleniyorMu(DragEventArgs e)
    {
        var dosya = e.Data?.GetDataPresent(DataFormats.FileDrop) == true;
        e.Effect = dosya ? DragDropEffects.Copy : DragDropEffects.None;
        if (!dosya || _ekListe.Birakma) return;
        _ekListe.Birakma = true;
        _sol.ScrollControlIntoView(_ekListe);
        Diz();
    }

    /// <summary>İmleç bir denetimden diğerine geçerken de DragLeave gelir; bırakma alanı kısa bir gecikmeyle kapanır.</summary>
    private async void BirakmaBitti()
    {
        await Task.Delay(150);
        var imlec = PointToClient(Cursor.Position);
        if (ClientRectangle.Contains(imlec) && (MouseButtons & MouseButtons.Left) != 0) return;
        _ekListe.Birakma = false;
    }

    private async void DosyaSec()
    {
        using var d = new OpenFileDialog { Title = "Göreve dosya ekle", Multiselect = true, Filter = "Tüm dosyalar|*.*" };
        if (d.ShowDialog(this) == DialogResult.OK) await DosyalariYukleAsync(d.FileNames);
    }

    private async Task DosyalariYukleAsync(IEnumerable<string> yollar)
    {
        var hatalar = new List<string>();
        foreach (var yol in yollar)
        {
            var ad = Path.GetFileName(yol);
            if (Directory.Exists(yol)) { hatalar.Add($"{ad}: klasör eklenemez, içindeki dosyaları seç."); continue; }
            var bilgi = new FileInfo(yol);
            if (!bilgi.Exists) continue;
            if (bilgi.Length > EnBuyukOkunan) { hatalar.Add($"{ad}: dosya çok büyük ({DosyaTurleri.Boyut(bilgi.Length)})."); continue; }

            _ekListe.YuklemeBasladi(ad);
            Diz();
            try
            {
                var icerik = await File.ReadAllBytesAsync(yol);
                await Task.Run(() => _ekServisi.YukleAsync(_gorevId, ad, icerik));
                Degisti = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or HttpRequestException)
            {
                hatalar.Add($"{ad}: {ex.Message}");
            }
            catch (Exception ex)
            {
                Program.HataGoster(ex);
            }
            finally
            {
                _ekListe.YuklemeBitti(ad);
            }
            await EkleriYukleAsync();
        }
        if (hatalar.Count > 0 && !IsDisposed)
            XtraMessageBox.Show(this, string.Join("\n", hatalar), "Bazı dosyalar eklenemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private async Task EkleriYukleAsync()
    {
        if (!_ekServisi.Hazir || IsDisposed) { Diz(); return; }
        try
        {
            var ekler = await _ekServisi.ListeleAsync(_gorevId);
            _ekListe.Goster(ekler);
            _lblEkler.Text = ekler.Count == 0 ? "Ekler" : $"Ekler   {ekler.Count}";
        }
        catch (InvalidOperationException) { _ekListe.Goster([]); } // görev silinmiş ya da görünmüyor
        catch (Exception ex) { Program.HataGoster(ex); }
        if (!IsDisposed) Diz();
    }

    /// <summary>Dosyayı geçici klasöre indirip Windows'un o türe ayarlı programıyla açar.</summary>
    private async Task EkiAcAsync(EkDto ek)
    {
        // Bu türler eklenemez; eski sürümle eklenmiş olanlar da buradan çalıştırılmaz
        if (DosyaTurleri.CalistirilabilirMi(ek.DosyaAdi))
        {
            XtraMessageBox.Show(this, "Program ya da betik dosyaları güvenlik için Dümen'den açılmaz. Kime ait olduğundan eminsen sağ tıklayıp kaydedebilirsin.",
                "Dosya", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        await IslemleAsync(async () =>
        {
            var (ad, icerik) = await Task.Run(() => _ekServisi.IndirAsync(ek.Id));
            if (DosyaTurleri.CalistirilabilirMi(ad)) return;
            var klasor = Path.Combine(Path.GetTempPath(), "Dumen", "ekler", ek.Id.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(klasor);
            var yol = Path.Combine(klasor, ad);
            await File.WriteAllBytesAsync(yol, icerik);
            InternettenIsaretle(yol);
            Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true });
        });
    }

    /// <summary>
    /// Dosyayı tarayıcıdan inmiş gibi işaretler: Windows ve Office açarken güvenlik uyarısı gösterir, makrolar kapalı açılır.
    /// </summary>
    private static void InternettenIsaretle(string yol)
    {
        try { File.WriteAllText(yol + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException) { } // ör. NTFS olmayan disk
    }

    private async Task EkiKaydetAsync(EkDto ek)
    {
        using var d = new SaveFileDialog { Title = "Dosyayı kaydet", FileName = ek.DosyaAdi, Filter = "Tüm dosyalar|*.*" };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        await IslemleAsync(async () =>
        {
            var (_, icerik) = await Task.Run(() => _ekServisi.IndirAsync(ek.Id));
            await File.WriteAllBytesAsync(d.FileName, icerik);
            InternettenIsaretle(d.FileName);
            Bildirim.Goster(this, $"\"{ek.DosyaAdi}\" kaydedildi.");
        });
    }

    private async Task EkiSilAsync(EkDto ek)
    {
        if (XtraMessageBox.Show(this, $"\"{ek.DosyaAdi}\" silinsin mi? Bu geri alınamaz.", "Dosyayı sil",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        await IslemleAsync(async () =>
        {
            await Task.Run(() => _ekServisi.SilAsync(ek.Id));
            Degisti = true;
            await EkleriYukleAsync();
        });
    }

    private async Task IslemleAsync(Func<Task> islem)
    {
        UseWaitCursor = true;
        try { await islem(); }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or IOException)
        {
            XtraMessageBox.Show(this, ex.Message, "Dosya", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex) { Program.HataGoster(ex); }
        finally { UseWaitCursor = false; }
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        // Yazılmış ama alandan çıkılmamış başlık/açıklama kapanırken kaydedilir
        if (_metinDegisti && !Silindi)
        {
            e.Cancel = true;
            await MetniKaydetAsync();
            _metinDegisti = false;
            Close();
            return;
        }
        base.OnFormClosing(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>İnce yeşil ilerleme çubuğu.</summary>
    private sealed class IlerlemeCubugu : Control
    {
        private float _oran;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public float Oran { get => _oran; set { _oran = Math.Clamp(value, 0, 1); Invalidate(); } }

        public IlerlemeCubugu()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Marka.KremAcik;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            Cizim.YuvarlakDoldur(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f, Marka.BarZemin);
            if (_oran > 0)
                Cizim.YuvarlakDoldur(e.Graphics, new RectangleF(0, 0, Math.Max(Height, (Width - 1) * _oran), Height - 1), Height / 2f, Marka.Yesil);
        }
    }

    /// <summary>Tek yorum: avatar, ad, zaman ve metin. Yorum yoksa yönlendirici bir cümle çizer.</summary>
    private sealed class YorumSatiri : Control
    {
        private readonly YorumDto? _y;

        public YorumSatiri(YorumDto? y)
        {
            _y = y;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Marka.KremAcik;
        }

        public int GerekenYukseklik(int w)
        {
            if (_y is null) return 28;
            using var f = Marka.Yazi(10f);
            var h = TextRenderer.MeasureText(_y.Icerik, f, new Size(w - 48, 0), TextFormatFlags.WordBreak).Height;
            return 26 + h + 6;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            using var yazi = Marka.Yazi(10f);
            if (_y is null)
            {
                TextRenderer.DrawText(g, "Henüz yorum yok. Soru sor ya da ilerlemeyi yaz.", yazi, new Point(0, 4), Marka.SoluMetin);
                return;
            }
            Cizim.Avatar(g, new Rectangle(0, 2, 34, 34), _y.Yazar);
            using var kalin = Marka.Kalin(10f);
            using var kucuk = Marka.Yazi(8.5f);
            var ad = _y.BenimMi ? "Sen" : _y.Yazar;
            TextRenderer.DrawText(g, ad, kalin, new Point(46, 0), Marka.Metin);
            var adW = TextRenderer.MeasureText(g, ad, kalin).Width;
            TextRenderer.DrawText(g, Zaman.Once(_y.Tarih), kucuk, new Point(46 + adW + 4, 3), Marka.SoluMetin);
            TextRenderer.DrawText(g, _y.Icerik, yazi, new Rectangle(46, 24, Width - 48, Height - 24), Marka.Metin, TextFormatFlags.WordBreak);
        }
    }
}

/// <summary>"3 dk önce", "dün", "12 Ara" gibi kısa zaman ifadeleri.</summary>
internal static class Zaman
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static string Once(DateTime t)
    {
        var yerel = t.Kind == DateTimeKind.Utc ? t.ToLocalTime() : t;
        var fark = DateTime.Now - yerel;
        if (fark.TotalMinutes < 1) return "az önce";
        if (fark.TotalMinutes < 60) return $"{(int)fark.TotalMinutes} dk önce";
        if (fark.TotalHours < 24 && yerel.Date == DateTime.Today) return $"{(int)fark.TotalHours} saat önce";
        if (yerel.Date == DateTime.Today.AddDays(-1)) return "dün";
        return yerel.ToString(yerel.Year == DateTime.Today.Year ? "d MMM" : "d MMM yyyy", Tr);
    }

    /// <summary>Son tarih için: "Bugün", "Yarın", "20 Ara".</summary>
    public static string Kisa(DateTime t) =>
        t.Date == DateTime.Today ? "Bugün"
        : t.Date == DateTime.Today.AddDays(1) ? "Yarın"
        : t.ToString(t.Year == DateTime.Today.Year ? "d MMM" : "d MMM yyyy", Tr);
}
