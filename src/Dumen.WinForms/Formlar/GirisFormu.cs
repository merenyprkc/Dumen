using System.IO;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Dumen.Application.Dto;
using Dumen.Application.Servisler;
using Dumen.WinForms.Arayuz;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Giriş ekranı: krem zemin, ortada logo ve sade bir form. E-posta ya da kullanıcı adıyla girilir;
/// "Okul hesabınla devam et" Windows (okul/kurum) hesabıyla giriş yapar. Arayüz kodla kurulur.
/// </summary>
public sealed class GirisFormu : XtraForm
{
    private static readonly string HatirlaDosyasi = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dumen", "son-giris.txt");

    private readonly IKimlikServisi _kimlik;
    private readonly KartPanel _kart = new() { Size = new Size(420, 560) };
    private readonly TextEdit _txtKullanici = new();
    private readonly ButtonEdit _txtSifre = new();
    private readonly CheckEdit _chkHatirla = new();
    private readonly SimpleButton _btnGiris = Dugme.Birincil("Giriş yap", 348, 46);
    private readonly SimpleButton _btnOkul = Dugme.Ikincil("Okul hesabınla devam et", 348, 44);
    private readonly LabelControl _lblHata = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.Bordo);
    private readonly LabelControl _lblAlt = Yazi.Olustur("Dümen · Küçük ekipler ve öğrenci grupları için", Marka.Yazi(9f), Marka.SoluMetin);

    public GirisFormu(IKimlikServisi kimlik)
    {
        _kimlik = kimlik;
        Text = "Dümen - Giriş";
        ClientSize = new Size(640, 720);
        MinimumSize = new Size(520, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Marka.Zemin;
        Kur();
    }

    private void Kur()
    {
        const int x = 36, w = 348;
        var y = 36;

        var logo = new Logo { Size = new Size(60, 60), Location = new Point((_kart.Width - 60) / 2, y) };
        y += 76;

        var baslik = Ortala(Yazi.Olustur("Dümen'e hoş geldin", Marka.Kalin(18f), Marka.Bordo), y);
        y += 44;
        var alt = Ortala(Yazi.Olustur("Ekibinle işleri tek yerden yönet.", Marka.Yazi(10.5f), Marka.SoluMetin), y);
        y += 44;

        var lblKullanici = Etiket("E-posta ya da kullanıcı adı", x, y);
        y += 22;
        Kutu(_txtKullanici, x, y, w, "ornek@okul.edu.tr");
        y += 56;

        var lblSifre = Etiket("Şifre", x, y);
        var unuttum = Dugme.Baglanti("Şifremi unuttum", Marka.Yesil, () =>
            XtraMessageBox.Show(this, "Şifreni sistem yöneticin sıfırlayabilir. Giriş yaptıktan sonra avatarına tıklayıp \"Şifremi değiştir\" ile yenisini belirleyebilirsin.",
                "Şifremi unuttum", MessageBoxButtons.OK, MessageBoxIcon.Information));
        unuttum.Appearance.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Underline);
        unuttum.Location = new Point(x + w - TextRenderer.MeasureText("Şifremi unuttum", unuttum.Appearance.Font).Width, y);
        y += 22;
        Kutu(_txtSifre, x, y, w, "Şifren");
        _txtSifre.Properties.UseSystemPasswordChar = true;
        _txtSifre.Properties.Buttons.Clear();
        var goz = new EditorButton(ButtonPredefines.Glyph) { Caption = "Göster", ToolTip = "Şifreyi göster / gizle" };
        _txtSifre.Properties.Buttons.Add(goz);
        _txtSifre.ButtonClick += (_, _) => _txtSifre.Properties.UseSystemPasswordChar = !_txtSifre.Properties.UseSystemPasswordChar;
        y += 56;

        _chkHatirla.Text = "Beni hatırla";
        _chkHatirla.Properties.Appearance.Font = Marka.Yazi(10f);
        _chkHatirla.Properties.Appearance.Options.UseFont = true;
        _chkHatirla.BackColor = Color.Transparent;
        _chkHatirla.Location = new Point(x - 2, y);
        _chkHatirla.Width = 200;
        y += 40;

        _btnGiris.Location = new Point(x, y);
        _btnGiris.Click += async (_, _) => await GirisAsync();
        y += 62;

        var ayrac = new Ayrac { Location = new Point(x, y), Size = new Size(w, 20) };
        y += 32;

        _btnOkul.Location = new Point(x, y);
        _btnOkul.Click += async (_, _) => await GirisYap(() => _kimlik.WindowsIleGirisYapAsync($@"{Environment.UserDomainName}\{Environment.UserName}"));
        new ToolTip().SetToolTip(_btnOkul, "Bu bilgisayarda açık olan okul ya da kurum (Windows) hesabınla giriş yapar.");
        y += 58;

        _lblHata.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblHata.Width = w;
        _lblHata.Location = new Point(x, y);
        _lblHata.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _lblHata.Appearance.Options.UseTextOptions = true;

        _kart.Controls.AddRange([logo, baslik, alt, lblKullanici, _txtKullanici, lblSifre, unuttum, _txtSifre, _chkHatirla, _btnGiris, ayrac, _btnOkul, _lblHata]);
        Controls.AddRange([_kart, _lblAlt]);
        AcceptButton = _btnGiris;
        Resize += (_, _) => Yerlestir();
        Yerlestir();
    }

    private void Yerlestir()
    {
        _kart.Location = new Point((ClientSize.Width - _kart.Width) / 2, Math.Max(16, (ClientSize.Height - _kart.Height - 40) / 2));
        _lblAlt.Location = new Point((ClientSize.Width - _lblAlt.Width) / 2, _kart.Bottom + 16);
    }

    private LabelControl Ortala(LabelControl l, int y)
    {
        var w = TextRenderer.MeasureText(l.Text, l.Appearance.Font).Width;
        l.Location = new Point((_kart.Width - w) / 2, y);
        return l;
    }

    private static LabelControl Etiket(string metin, int x, int y)
    {
        var l = Yazi.Olustur(metin, Marka.Kalin(9.5f), Marka.Metin);
        l.Location = new Point(x, y);
        return l;
    }

    private static void Kutu(TextEdit kutu, int x, int y, int w, string ipucu)
    {
        kutu.Location = new Point(x, y);
        kutu.Properties.AutoHeight = false;
        kutu.Size = new Size(w, 42);
        kutu.Properties.Appearance.Font = Marka.Yazi(11f);
        kutu.Properties.Appearance.Options.UseFont = true;
        kutu.Properties.NullValuePrompt = ipucu;
        kutu.Properties.NullValuePromptShowForEmptyValue = true;
        kutu.Properties.Padding = new Padding(8, 0, 4, 0);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            if (File.Exists(HatirlaDosyasi))
            {
                _txtKullanici.Text = File.ReadAllText(HatirlaDosyasi).Trim();
                _chkHatirla.Checked = true;
            }
        }
        catch (IOException) { }
        (_txtKullanici.Text.Length > 0 ? (Control)_txtSifre : _txtKullanici).Focus();
    }

    private async Task GirisAsync()
    {
        _lblHata.Text = "";
        if (string.IsNullOrWhiteSpace(_txtKullanici.Text) || string.IsNullOrEmpty(_txtSifre.Text))
        {
            _lblHata.Text = "E-posta (ya da kullanıcı adı) ve şifreni yaz.";
            return;
        }
        var kullanici = _txtKullanici.Text.Trim();
        if (await GirisYap(() => _kimlik.GirisYapAsync(kullanici, _txtSifre.Text)))
            Hatirla(kullanici);
    }

    private void Hatirla(string kullanici)
    {
        try
        {
            if (_chkHatirla.Checked)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(HatirlaDosyasi)!);
                File.WriteAllText(HatirlaDosyasi, kullanici); // yalnızca kullanıcı adı; şifre asla saklanmaz
            }
            else if (File.Exists(HatirlaDosyasi))
                File.Delete(HatirlaDosyasi);
        }
        catch (IOException) { }
    }

    private async Task<bool> GirisYap(Func<Task<GirisSonucu>> islem)
    {
        UseWaitCursor = true;
        _btnGiris.Enabled = _btnOkul.Enabled = false;
        try
        {
            var sonuc = await islem();
            if (sonuc.Basarili)
            {
                DialogResult = DialogResult.OK;
                Close();
                return true;
            }
            _lblHata.Text = sonuc.Hata;
            _txtSifre.SelectAll();
            _txtSifre.Focus();
        }
        catch (Exception ex)
        {
            _lblHata.Text = ex.GetBaseException().Message;
        }
        finally
        {
            UseWaitCursor = false;
            _btnGiris.Enabled = _btnOkul.Enabled = true;
        }
        return false;
    }

    /// <summary>Yeşil yuvarlak kare içinde dümen simgesi.</summary>
    private sealed class Logo : Control
    {
        public Logo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Cizim.YuvarlakDoldur(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), 10, Marka.Yesil);
            using var f = new Font("Segoe UI Symbol", 26f);
            TextRenderer.DrawText(e.Graphics, "☸", f, ClientRectangle, Marka.KremAcik, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>Ortasında "ya da" yazan ince çizgi.</summary>
    private sealed class Ayrac : Control
    {
        public Ayrac()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using var f = Marka.Yazi(9f);
            var w = TextRenderer.MeasureText("ya da", f).Width;
            var orta = Height / 2;
            using var kalem = new Pen(Marka.Kenar);
            e.Graphics.DrawLine(kalem, 0, orta, (Width - w) / 2 - 8, orta);
            e.Graphics.DrawLine(kalem, (Width + w) / 2 + 8, orta, Width, orta);
            TextRenderer.DrawText(e.Graphics, "ya da", f, ClientRectangle, Marka.SoluMetin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
