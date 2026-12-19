using DevExpress.XtraEditors;
using Dumen.AI;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Microsoft.Extensions.Options;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Sağ üstteki dişli ikonundan açılan ayarlar penceresi: tema, hesap (şifre değiştirme) ve yapay zeka asistanı.
/// Arayüz kodla kurulur.
/// </summary>
public sealed class AyarlarFormu : XtraForm
{
    private readonly IAyarServisi _ayar;
    private readonly IKimlikServisi _kimlik;
    private readonly ComboBoxEdit _cmbTema = new();
    private bool _yukleniyor = true;
    private readonly IAsistanAyarDeposu _asistanAyari;
    private readonly AsistanBaglantisi _asistanBaglantisi;
    private readonly RadioGroup _rdSaglayici = new();
    private readonly TextEdit _txtAnahtar = new();
    private readonly ComboBoxEdit _cmbOllama = new();
    private readonly LabelControl _lblAsistan = new();
    private readonly SimpleButton _btnAsistan = new();
    private readonly List<Control> _geminiAlani = [], _ollamaAlani = [];

    public AyarlarFormu(IAyarServisi ayar, IKimlikServisi kimlik, IOptions<AiAyarlari> ai,
        IAsistanAyarDeposu asistanAyari, AsistanBaglantisi asistanBaglantisi, IOturum oturum)
    {

        IconOptions.Icon = Marka.Simgesi;
        _ayar = ayar;
        _kimlik = kimlik;
        _asistanAyari = asistanAyari;
        _asistanBaglantisi = asistanBaglantisi;

        Text = "Ayarlar";
        ClientSize = new Size(460, 608);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;

        Controls.Add(GorunumGrubu());
        Controls.Add(HesapGrubu(oturum));
        Controls.Add(AiGrubu(ai.Value.Etkin));

        var kapat = new SimpleButton { Text = "Kapat", Size = new Size(100, 30), Location = new Point(348, 564) };
        kapat.DialogResult = DialogResult.OK;
        Controls.Add(kapat);
        AcceptButton = CancelButton = kapat;
    }

    private static GroupControl Grup(string baslik, int y, int yukseklik)
    {
        var g = new GroupControl { Text = baslik, Location = new Point(12, y), Size = new Size(436, yukseklik) };
        // Temanın gri başlık şeridi koyu temada okunmuyor
        g.CustomDrawCaption += (_, e) =>
        {
            using var zemin = new SolidBrush(Marka.YesilAcik);
            using var yazi = Marka.Kalin(9f);
            e.Graphics.FillRectangle(zemin, e.Info.CaptionBounds);
            TextRenderer.DrawText(e.Graphics, baslik, yazi, Rectangle.Inflate(e.Info.CaptionBounds, -12, 0), Marka.Metin, TextFormatFlags.VerticalCenter);
            e.Handled = true;
        };
        return g;
    }

    private GroupControl GorunumGrubu()
    {
        var g = Grup("Görünüm", 12, 84);
        g.Controls.Add(new LabelControl { Text = "Tema", Location = new Point(14, 42) });

        _cmbTema.Location = new Point(120, 38);
        _cmbTema.Size = new Size(300, 24);
        _cmbTema.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        foreach (var (_, ad) in Temalar.Liste) _cmbTema.Properties.Items.Add(ad);
        _cmbTema.SelectedIndex = Math.Max(0, ListedeSira(Temalar.Gecerli));
        _cmbTema.SelectedIndexChanged += CmbTema_SelectedIndexChanged;
        g.Controls.Add(_cmbTema);

        _yukleniyor = false;
        return g;
    }

    private GroupControl HesapGrubu(IOturum oturum)
    {
        var g = Grup("Hesap", 106, 100);
        g.Controls.Add(new LabelControl { Text = $"Giriş yapan: {oturum.AdSoyad}", Location = new Point(14, 38) });

        var btn = new SimpleButton { Text = "Şifre değiştir...", Size = new Size(140, 28), Location = new Point(14, 62) };
        btn.Click += (_, _) =>
        {
            using var f = new SifreDegistirFormu(_kimlik);
            f.ShowDialog(this);
        };
        g.Controls.Add(btn);
        return g;
    }

    private GroupControl AiGrubu(bool etkin)
    {
        var g = Grup("Yapay zeka asistanı", 216, 336);
        if (!etkin)
        {
            g.Controls.Add(new LabelControl { Text = "Asistan kapalı (appsettings.json, Ai:Etkin).", Location = new Point(14, 38) });
            return g;
        }
        var ayar = _asistanAyari.Getir();

        _rdSaglayici.Location = new Point(10, 32);
        _rdSaglayici.Size = new Size(412, 60);
        _rdSaglayici.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _rdSaglayici.Properties.Columns = 1;
        _rdSaglayici.Properties.Items.Add(new DevExpress.XtraEditors.Controls.RadioGroupItem(AiSaglayiciTuru.Gemini, "Google Gemini (ücretsiz, önerilen)"));
        _rdSaglayici.Properties.Items.Add(new DevExpress.XtraEditors.Controls.RadioGroupItem(AiSaglayiciTuru.Ollama, "Bu bilgisayardaki model (Ollama, internetsiz)"));
        _rdSaglayici.EditValue = ayar.Saglayici;
        _rdSaglayici.EditValueChanged += (_, _) => SaglayiciGoster();
        g.Controls.Add(_rdSaglayici);

        // Gemini: anahtar ve nasıl alınacağı
        _geminiAlani.Add(new LabelControl { Text = "Gemini anahtarın", Location = new Point(14, 104) });
        _txtAnahtar.Location = new Point(14, 124);
        _txtAnahtar.Size = new Size(408, 24);
        _txtAnahtar.Properties.UseSystemPasswordChar = true;
        _txtAnahtar.Properties.NullValuePrompt = "Anahtarı buraya yapıştır";
        _txtAnahtar.Text = ayar.GeminiAnahtari ?? "";
        _geminiAlani.Add(_txtAnahtar);
        var baglanti = new HyperlinkLabelControl { Text = "Ücretsiz anahtar al (Google AI Studio)", Location = new Point(14, 156) };
        baglanti.HyperlinkClick += (_, _) => System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("https://aistudio.google.com/apikey") { UseShellExecute = true });
        _geminiAlani.Add(baglanti);
        _geminiAlani.Add(Not("Sorduğun şeyler, görev adları, açıklamalar, yorumlar ve ekipteki isimler Google'a gönderilir. Ücretsiz sürümde Google bunları " +
                             "ürünlerini geliştirmek için kullanabilir ve çalışanları okuyabilir, bu yüzden gizli bilgi yazma. " +
                             "Anahtarın yalnızca bu bilgisayarda, şifreli saklanır.", 180, 75));

        // Ollama: yüklü modellerden seçim
        _ollamaAlani.Add(new LabelControl { Text = "Model", Location = new Point(14, 104) });
        _cmbOllama.Location = new Point(14, 124);
        _cmbOllama.Size = new Size(408, 24);
        _cmbOllama.Text = ayar.OllamaModeli;
        _ollamaAlani.Add(_cmbOllama);
        _ollamaAlani.Add(Not("Hiçbir bilgi internete gönderilmez ama cevaplar daha yavaştır ve Gemini kadar isabetli değildir. " +
                             "Ollama'nın açık olması gerekir.", 156, 50));

        _btnAsistan.Text = "Kaydet";
        _btnAsistan.Size = new Size(100, 28);
        _btnAsistan.Location = new Point(14, 256);
        _btnAsistan.Click += AsistanKaydet_Click;
        _lblAsistan.AutoSizeMode = LabelAutoSizeMode.None;
        _lblAsistan.Location = new Point(14, 290);
        _lblAsistan.Size = new Size(408, 36);
        _lblAsistan.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblAsistan.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        _lblAsistan.Appearance.Options.UseTextOptions = true;

        g.Controls.AddRange([.. _geminiAlani, .. _ollamaAlani, _btnAsistan, _lblAsistan]);
        SaglayiciGoster();
        return g;
    }

    private static LabelControl Not(string metin, int y, int yukseklik)
    {
        var l = new LabelControl { Text = metin, Location = new Point(14, y), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(408, yukseklik) };
        l.Appearance.ForeColor = Marka.SoluMetin;
        l.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        l.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        l.Appearance.Options.UseForeColor = l.Appearance.Options.UseTextOptions = true;
        return l;
    }

    private void SaglayiciGoster()
    {
        var gemini = _rdSaglayici.EditValue is AiSaglayiciTuru.Gemini;
        foreach (var c in _geminiAlani) c.Visible = gemini;
        foreach (var c in _ollamaAlani) c.Visible = !gemini;
        _lblAsistan.Text = "";
        if (!gemini && _cmbOllama.Properties.Items.Count == 0) _ = OllamaModelleriniGetirAsync();
    }

    private async Task OllamaModelleriniGetirAsync()
    {
        var modeller = await _asistanBaglantisi.OllamaModelleriAsync();
        if (IsDisposed || _rdSaglayici.EditValue is not AiSaglayiciTuru.Ollama) return;
        if (modeller is null) AsistanMesaji("Ollama şu an açık değil.", true);
        else if (modeller.Count == 0) AsistanMesaji("Ollama'da uygun model yok. Komut satırında \"ollama pull qwen3:8b\" yazarak indirebilirsin.", true);
        else if (_cmbOllama.Properties.Items.Count == 0) _cmbOllama.Properties.Items.AddRange(modeller.ToArray());
    }

    private void AsistanMesaji(string metin, bool hata)
    {
        _lblAsistan.Appearance.ForeColor = hata ? Marka.Bordo : Marka.Yesil;
        _lblAsistan.Appearance.Options.UseForeColor = true;
        _lblAsistan.Text = metin;
    }

    private async void AsistanKaydet_Click(object? sender, EventArgs e)
    {
        var saglayici = (AiSaglayiciTuru)_rdSaglayici.EditValue;
        var anahtar = _txtAnahtar.Text.Trim();
        var model = _cmbOllama.Text.Trim();
        if (saglayici == AiSaglayiciTuru.Gemini && anahtar.Length == 0) { AsistanMesaji("Önce anahtarı yapıştır.", true); return; }
        if (saglayici == AiSaglayiciTuru.Ollama && model.Length == 0) { AsistanMesaji("Bir model seç.", true); return; }

        _btnAsistan.Enabled = false;
        AsistanMesaji("Deneniyor...", false);
        try
        {
            if (saglayici == AiSaglayiciTuru.Gemini && await _asistanBaglantisi.AnahtariDeneAsync(anahtar) is { } hata)
            {
                if (!IsDisposed) AsistanMesaji(hata, true);
                return;
            }
            var eski = _asistanAyari.Getir();
            _asistanAyari.Kaydet(new AsistanAyari(saglayici, anahtar.Length == 0 ? null : anahtar, model.Length == 0 ? eski.OllamaModeli : model));
            if (!IsDisposed) AsistanMesaji("Kaydedildi. Asistanı kullanmaya başlayabilirsin.", false);
        }
        catch (Exception ex) { Program.HataGoster(ex); }
        finally { if (!IsDisposed) _btnAsistan.Enabled = true; }
    }

    private async void CmbTema_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_yukleniyor || _cmbTema.SelectedIndex < 0) return;
        var anahtar = Temalar.Liste[_cmbTema.SelectedIndex].Anahtar;
        Temalar.Uygula(anahtar);
        BackColor = Marka.Zemin;
        try
        {
            await _ayar.TemaKaydetAsync(anahtar);
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private static int ListedeSira(string anahtar)
    {
        for (var i = 0; i < Temalar.Liste.Count; i++)
            if (Temalar.Liste[i].Anahtar == anahtar) return i;
        return 0;
    }
}

/// <summary>Mevcut şifreyi sorup yenisini iki kez isteyen küçük pencere.</summary>
internal sealed class SifreDegistirFormu : XtraForm
{
    private readonly IKimlikServisi _kimlik;
    private readonly TextEdit _eski = Sifre(), _yeni = Sifre(), _tekrar = Sifre();
    private readonly LabelControl _hata = new();
    private readonly SimpleButton _tamam = new();

    public SifreDegistirFormu(IKimlikServisi kimlik)
    {

        IconOptions.Icon = Marka.Simgesi;
        _kimlik = kimlik;
        Text = "Şifre değiştir";
        ClientSize = new Size(380, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;

        Satir("Mevcut şifre", _eski, 20);
        Satir("Yeni şifre (en az 8 karakter)", _yeni, 72);
        Satir("Yeni şifre (tekrar)", _tekrar, 124);

        _hata.Location = new Point(20, 180);
        _hata.Appearance.ForeColor = Marka.Bordo;
        _hata.Appearance.Options.UseForeColor = true;
        Controls.Add(_hata);

        _tamam.Text = "Değiştir";
        _tamam.Size = new Size(100, 30);
        _tamam.Location = new Point(150, 206);
        _tamam.Click += Tamam_Click;
        Controls.Add(_tamam);

        var iptal = new SimpleButton { Text = "Vazgeç", Size = new Size(100, 30), Location = new Point(260, 206), DialogResult = DialogResult.Cancel };
        Controls.Add(iptal);
        AcceptButton = _tamam;
        CancelButton = iptal;
    }

    private static TextEdit Sifre()
    {
        var t = new TextEdit { Size = new Size(340, 24) };
        t.Properties.UseSystemPasswordChar = true;
        return t;
    }

    private void Satir(string baslik, TextEdit kutu, int y)
    {
        Controls.Add(new LabelControl { Text = baslik, Location = new Point(20, y) });
        kutu.Location = new Point(20, y + 20);
        Controls.Add(kutu);
    }

    private async void Tamam_Click(object? sender, EventArgs e)
    {
        _hata.Text = "";
        if (_yeni.Text != _tekrar.Text)
        {
            _hata.Text = "Yeni şifreler aynı değil.";
            return;
        }

        _tamam.Enabled = false;
        try
        {
            await _kimlik.SifreDegistirAsync(_eski.Text, _yeni.Text);
            XtraMessageBox.Show(this, "Şifreniz değiştirildi.", "Dümen", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
        }
        catch (ArgumentException ex)
        {
            _hata.Text = ex.Message;
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
        finally
        {
            _tamam.Enabled = true;
        }
    }
}
