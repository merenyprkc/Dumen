using System.IO;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Dumen.Application.Dto;
using Dumen.Application.Servisler;
using Dumen.Istemci;
using Dumen.WinForms.Arayuz;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Giriş ekranı: krem zemin, ortada logo ve sade bir form. E-posta ya da kullanıcı adıyla girilir.
/// Hesabı olmayan "Kaydol" ile, şifresini unutan "Şifremi unuttum" ile aynı pencerede başka forma geçer. Arayüz kodla kurulur.
/// </summary>
public sealed class GirisFormu : XtraForm
{
    private static readonly string HatirlaDosyasi = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dumen", "son-giris.txt");

    private const string AltMetin = "Dümen · Küçük ekipler ve öğrenci grupları için";
    private const string UyaniyorMetni = "Sunucu uyanıyor, bu bir dakika kadar sürebilir...";

    private const string KodGonderMetni = "Kod gönder";
    private const string SifirlaMetni = "Şifreyi değiştir ve gir";
    private const string TekrarMetni = "Tekrar gönder";

    private readonly IKimlikServisi _kimlik;
    private readonly SunucuBaglantisi _sunucu;
    private readonly KartPanel _kart = new() { Size = new Size(420, 530) };
    private readonly KartPanel _kayit = new() { Size = new Size(420, 660), Visible = false };
    private readonly TextEdit _txtKullanici = new();
    private readonly ButtonEdit _txtSifre = new();
    private readonly CheckEdit _chkHatirla = new();
    private readonly SimpleButton _btnGiris = Dugme.Birincil("Giriş yap", 348, 46);
    private readonly LabelControl _lblHata = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.Bordo);

    private readonly TextEdit _kAd = new(), _kEposta = new(), _kKullanici = new();
    private readonly TextEdit _kSifre = new(), _kSifre2 = new();
    private readonly SimpleButton _btnKaydol = Dugme.Birincil("Hesap oluştur", 348, 46);
    private readonly LabelControl _kHata = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.Bordo);

    private readonly KartPanel _unuttum = new() { Size = new Size(420, 400), Visible = false };
    private readonly TextEdit _uKullanici = new();
    private readonly SimpleButton _btnKod = Dugme.Birincil(KodGonderMetni, 348, 46);
    private readonly LabelControl _uHata = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.Bordo);

    private readonly KartPanel _yeniSifre = new() { Size = new Size(420, 580), Visible = false };
    private readonly TextEdit _yKod = new(), _ySifre = new(), _ySifre2 = new();
    private readonly SimpleButton _btnSifirla = Dugme.Birincil(SifirlaMetni, 348, 46);
    private readonly LabelControl _yHata = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.Bordo);
    private readonly System.Windows.Forms.Timer _tekrarSayaci = new() { Interval = 1000 };
    private LabelControl _tekrar = null!;
    private int _tekrarKalan;

    private readonly LabelControl _lblAlt = Yazi.Olustur(AltMetin, Marka.Yazi(9f), Marka.SoluMetin);

    public GirisFormu(IKimlikServisi kimlik, SunucuBaglantisi sunucu)
    {

        IconOptions.Icon = Marka.Simgesi;
        _kimlik = kimlik;
        _sunucu = sunucu;
        Text = "Dümen - Giriş";
        ClientSize = new Size(640, 760);
        MinimumSize = new Size(520, 740);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Marka.Zemin;
        Kur();
        KayitKur();
        UnuttumKur();
        YeniSifreKur();
    }

    private void Kur()
    {
        const int x = 36, w = 348;
        var y = 36;

        var logo = new Logo { Size = new Size(72, 72), Location = new Point((_kart.Width - 72) / 2, y - 6) };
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
        {
            if (_txtKullanici.Text.Trim().Length > 0) _uKullanici.Text = _txtKullanici.Text.Trim();
            Goster(_unuttum);
        });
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
        y += 30;
        var kaydol = AltBaglanti("Bir hesabın yok mu?", "Kaydol", y, () => Goster(_kayit));
        y += 40;

        _lblHata.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblHata.Width = w;
        _lblHata.Location = new Point(x, y);
        _lblHata.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _lblHata.Appearance.Options.UseTextOptions = true;

        _kart.Controls.AddRange([logo, baslik, alt, lblKullanici, _txtKullanici, lblSifre, unuttum, _txtSifre, _chkHatirla, _btnGiris, ayrac, _lblHata]);
        _kart.Controls.AddRange(kaydol);
        Controls.AddRange([_kart, _kayit, _unuttum, _yeniSifre, _lblAlt]);
        AcceptButton = _btnGiris;
        Resize += (_, _) => Yerlestir();
        Yerlestir();
    }

    private void KayitKur()
    {
        const int x = 36, w = 348;
        var y = 32;
        var baslik = Ortala(Yazi.Olustur("Hesap oluştur", Marka.Kalin(18f), Marka.Bordo), y, _kayit);
        y += 42;
        var alt = Ortala(Yazi.Olustur("Sonra ekibini kurabilir ya da bir ekibe katılabilirsin.", Marka.Yazi(10f), Marka.SoluMetin), y, _kayit);
        y += 40;

        var alanlar = new List<Control> { baslik, alt };
        void Alan(string etiket, TextEdit kutu, string ipucu, bool sifre = false)
        {
            alanlar.Add(Etiket(etiket, x, y));
            y += 22;
            Kutu(kutu, x, y, w, ipucu);
            kutu.Properties.UseSystemPasswordChar = sifre;
            alanlar.Add(kutu);
            y += 54;
        }
        Alan("Ad soyad", _kAd, "Ör. Ayşe Yılmaz");
        Alan("E-posta", _kEposta, "ornek@okul.edu.tr");
        Alan("Kullanıcı adı", _kKullanici, "Ör. ayse.yilmaz");
        Alan("Şifre", _kSifre, "En az 8 karakter", true);
        Alan("Şifre (tekrar)", _kSifre2, "Şifreni tekrar yaz", true);

        _btnKaydol.Location = new Point(x, y + 4);
        _btnKaydol.Click += async (_, _) => await KaydolAsync();
        alanlar.Add(_btnKaydol);
        y += 64;
        alanlar.AddRange(AltBaglanti("Zaten hesabın var mı?", "Giriş yap", y, () => Goster(_kart), _kayit));
        y += 34;

        _kHata.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _kHata.Width = w;
        _kHata.Location = new Point(x, y);
        _kHata.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _kHata.Appearance.Options.UseTextOptions = true;
        alanlar.Add(_kHata);
        _kayit.Controls.AddRange([.. alanlar]);

        // E-postadan kullanıcı adı önerisi
        _kEposta.EditValueChanged += (_, _) =>
        {
            if (_kKullanici.Tag is null && _kEposta.Text.Contains('@'))
                _kKullanici.Text = new string(_kEposta.Text[.._kEposta.Text.IndexOf('@')].ToLowerInvariant()
                    .Where(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '.' or '_').ToArray());
        };
        _kKullanici.KeyPress += (_, _) => _kKullanici.Tag = true; // elle yazınca öneri durur
    }

    /// <summary>"Şifremi unuttum": hesabı sorar, e-postasına kod gönderir.</summary>
    private void UnuttumKur()
    {
        const int x = 36, w = 348;
        var y = 32;
        var baslik = Ortala(Yazi.Olustur("Şifremi unuttum", Marka.Kalin(18f), Marka.Bordo), y, _unuttum);
        y += 46;
        var alt = Aciklama("Hesabının e-postasına 6 haneli bir kod göndereceğiz. Kodla yeni şifreni belirleyebilirsin.", x, y, w);
        y += 56;
        var etiket = Etiket("E-posta ya da kullanıcı adı", x, y);
        y += 22;
        Kutu(_uKullanici, x, y, w, "ornek@okul.edu.tr");
        y += 62;
        _btnKod.Location = new Point(x, y);
        _btnKod.Click += async (_, _) => await KodGonderAsync();
        y += 62;
        _unuttum.Controls.AddRange([baslik, alt, etiket, _uKullanici, _btnKod, SatirliYazi(_uHata, x, y + 34, w)]);
        _unuttum.Controls.AddRange(AltBaglanti("Şifreni hatırladın mı?", "Giriş yap", y, () => Goster(_kart), _unuttum));
    }

    /// <summary>E-postayla gelen kod ve yeni şifre.</summary>
    private void YeniSifreKur()
    {
        const int x = 36, w = 348;
        var y = 32;
        var baslik = Ortala(Yazi.Olustur("Yeni şifre belirle", Marka.Kalin(18f), Marka.Bordo), y, _yeniSifre);
        y += 46;
        var alt = Aciklama("Hesabın varsa e-postana 6 haneli bir kod gönderildi. Birkaç dakikada gelmezse istenmeyen posta klasörüne de bak. " +
                           "Günde en fazla 5 kod gönderilir.", x, y, w);
        y += 74;
        var alanlar = new List<Control> { baslik, alt };
        void Alan(string etiket, TextEdit kutu, string ipucu, bool sifre)
        {
            alanlar.Add(Etiket(etiket, x, y));
            y += 22;
            Kutu(kutu, x, y, w, ipucu);
            kutu.Properties.UseSystemPasswordChar = sifre;
            alanlar.Add(kutu);
            y += 54;
        }
        Alan("Kod", _yKod, "6 haneli kod", false);
        Alan("Yeni şifre", _ySifre, "En az 8 karakter", true);
        Alan("Yeni şifre (tekrar)", _ySifre2, "Şifreni tekrar yaz", true);

        _btnSifirla.Location = new Point(x, y + 4);
        _btnSifirla.Click += async (_, _) => await SifirlaAsync();
        alanlar.Add(_btnSifirla);
        y += 64;
        var tekrar = AltBaglanti("Kod gelmedi mi?", TekrarMetni, y, async () => { if (_tekrarKalan == 0) await KodGonderAsync(); }, _yeniSifre);
        _tekrar = (LabelControl)tekrar[1];
        alanlar.AddRange(tekrar);
        y += 28;
        alanlar.AddRange(AltBaglanti("Şifreni hatırladın mı?", "Giriş yap", y, () => Goster(_kart), _yeniSifre));
        alanlar.Add(SatirliYazi(_yHata, x, y + 32, w));
        _yeniSifre.Controls.AddRange([.. alanlar]);

        _tekrarSayaci.Tick += (_, _) => TekrarSay(_tekrarKalan - 1);
        FormClosed += (_, _) => _tekrarSayaci.Dispose();
    }

    /// <summary>Sunucu dakikada bir kod gönderir; o süre dolana kadar bağlantıda geri sayım görünür.</summary>
    private void TekrarSay(int saniye)
    {
        _tekrarKalan = saniye;
        _tekrarSayaci.Enabled = saniye > 0;
        _tekrar.Text = saniye > 0 ? $"{TekrarMetni} ({saniye})" : TekrarMetni;
    }

    private async Task KodGonderAsync()
    {
        var ilk = _unuttum.Visible;
        var (dugme, hata, metin) = ilk ? (_btnKod, _uHata, KodGonderMetni) : (_btnSifirla, _yHata, SifirlaMetni);
        hata.Text = "";
        if (string.IsNullOrWhiteSpace(_uKullanici.Text))
        {
            hata.Text = "E-postanı ya da kullanıcı adını yaz.";
            return;
        }
        UseWaitCursor = true;
        dugme.Enabled = _uKullanici.Enabled = _tekrar.Enabled = false;
        try
        {
            await UyanirkenBekle(_kimlik.SifreKoduGonderAsync(_uKullanici.Text.Trim()), dugme, hata);
            if (IsDisposed) return;
            TekrarSay(60);
            _yKod.Text = "";
            if (ilk && _unuttum.Visible) Goster(_yeniSifre);
        }
        catch (Exception ex)
        {
            hata.Text = ex.GetBaseException().Message;
        }
        finally
        {
            UseWaitCursor = false;
            dugme.Enabled = _uKullanici.Enabled = _tekrar.Enabled = true;
            dugme.Text = metin;
        }
    }

    private async Task SifirlaAsync()
    {
        _yHata.Text = "";
        if (_yKod.Text.Trim().Length != 6)
        {
            _yHata.Text = "E-postana gelen 6 haneli kodu yaz.";
            _yKod.Focus();
            return;
        }
        if (_ySifre.Text != _ySifre2.Text)
        {
            _yHata.Text = "Şifreler aynı değil.";
            _ySifre2.Focus();
            return;
        }
        var kullanici = _uKullanici.Text.Trim();
        UseWaitCursor = true;
        _btnSifirla.Enabled = _tekrar.Enabled = false;
        try
        {
            var sonuc = await UyanirkenBekle(_kimlik.SifreSifirlaAsync(kullanici, _yKod.Text.Trim(), _ySifre.Text), _btnSifirla, _yHata);
            if (sonuc.Basarili)
            {
                Hatirla(kullanici);
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            _yHata.Text = sonuc.Hata;
        }
        catch (Exception ex)
        {
            _yHata.Text = ex.GetBaseException().Message;
        }
        finally
        {
            UseWaitCursor = false;
            _btnSifirla.Enabled = _tekrar.Enabled = true;
            _btnSifirla.Text = SifirlaMetni;
        }
    }

    private void Goster(KartPanel kart)
    {
        foreach (var k in new[] { _kart, _kayit, _unuttum, _yeniSifre }) k.Visible = k == kart;
        AcceptButton = kart == _kayit ? _btnKaydol : kart == _unuttum ? _btnKod : kart == _yeniSifre ? _btnSifirla : _btnGiris;
        _lblHata.Text = _kHata.Text = _uHata.Text = _yHata.Text = "";
        if (kart != _yeniSifre) _ySifre.Text = _ySifre2.Text = "";
        Yerlestir();
        (kart == _kayit ? _kAd : kart == _unuttum ? _uKullanici : kart == _yeniSifre ? _yKod : (Control)_txtKullanici).Focus();
    }

    private async Task KaydolAsync()
    {
        _kHata.Text = "";
        if (_kSifre.Text != _kSifre2.Text)
        {
            _kHata.Text = "Şifreler aynı değil.";
            _kSifre2.Focus();
            return;
        }
        UseWaitCursor = true;
        _btnKaydol.Enabled = false;
        try
        {
            var sonuc = await UyanirkenBekle(_kimlik.KaydolAsync(new KayitDto(_kAd.Text, _kEposta.Text, _kKullanici.Text, _kSifre.Text)), _btnKaydol, _kHata);
            if (sonuc.Basarili)
            {
                Hatirla(_kEposta.Text.Trim());
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            _kHata.Text = sonuc.Hata;
        }
        catch (Exception ex)
        {
            _kHata.Text = ex.GetBaseException().Message;
        }
        finally
        {
            UseWaitCursor = false;
            _btnKaydol.Enabled = true;
            _btnKaydol.Text = "Hesap oluştur";
        }
    }

    /// <summary>"Bir hesabın yok mu? Kaydol" gibi ortalanmış soru + bağlantı.</summary>
    private Control[] AltBaglanti(string soru, string baglanti, int y, Action tikla, KartPanel? kart = null)
    {
        kart ??= _kart;
        var l1 = Yazi.Olustur(soru, Marka.Yazi(10f), Marka.SoluMetin);
        var l2 = Dugme.Baglanti(baglanti, Marka.Yesil, tikla);
        l2.Appearance.Font = new Font("Segoe UI Semibold", 10f, FontStyle.Underline);
        var w1 = TextRenderer.MeasureText(soru, l1.Appearance.Font).Width;
        var w2 = TextRenderer.MeasureText(baglanti, l2.Appearance.Font).Width;
        var bas = (kart.Width - w1 - w2 - 4) / 2;
        l1.Location = new Point(bas, y);
        l2.Location = new Point(bas + w1 + 4, y);
        return [l1, l2];
    }

    private void Yerlestir()
    {
        var kart = new[] { _kayit, _unuttum, _yeniSifre }.FirstOrDefault(k => k.Visible) ?? _kart;
        kart.Location = new Point((ClientSize.Width - kart.Width) / 2, Math.Max(16, (ClientSize.Height - kart.Height - 40) / 2));
        _lblAlt.Location = new Point((ClientSize.Width - _lblAlt.Width) / 2, kart.Bottom + 16);
    }

    private LabelControl Ortala(LabelControl l, int y, KartPanel? kart = null)
    {
        var w = TextRenderer.MeasureText(l.Text, l.Appearance.Font).Width;
        l.Location = new Point(((kart ?? _kart).Width - w) / 2, y);
        return l;
    }

    private static LabelControl Aciklama(string metin, int x, int y, int w)
    {
        var l = Yazi.Olustur(metin, Marka.Yazi(10f), Marka.SoluMetin);
        SatirliYazi(l, x, y, w);
        return l;
    }

    /// <summary>Verilen genişlikte satırlara bölünen, ortalanmış yazı.</summary>
    private static LabelControl SatirliYazi(LabelControl l, int x, int y, int w)
    {
        l.AutoSizeMode = LabelAutoSizeMode.Vertical;
        l.Width = w;
        l.Location = new Point(x, y);
        l.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        l.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        l.Appearance.Options.UseTextOptions = true;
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
        _ = SunucuyuUyandirAsync();
    }

    /// <summary>
    /// Ücretsiz sunucu bir süre kullanılmayınca uyur. Kullanıcı bilgilerini yazarken uyandırılır; uzun sürerse haber verilir.
    /// </summary>
    private async Task SunucuyuUyandirAsync()
    {
        try
        {
            var uyanma = _sunucu.UyandirAsync();
            if (await Task.WhenAny(uyanma, Task.Delay(2000)) != uyanma && !IsDisposed) { _lblAlt.Text = UyaniyorMetni; Yerlestir(); }
            await uyanma;
            if (!IsDisposed) _lblAlt.Text = AltMetin;
        }
        catch (SunucuException ex)
        {
            if (!IsDisposed) _lblAlt.Text = ex.Message;
        }
        if (!IsDisposed) Yerlestir();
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
        _btnGiris.Enabled = false;
        try
        {
            var sonuc = await UyanirkenBekle(islem(), _btnGiris, _lblHata);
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
            _btnGiris.Enabled = true;
            _btnGiris.Text = "Giriş yap";
            _lblHata.Appearance.ForeColor = Marka.Bordo;
        }
        return false;
    }

    /// <summary>
    /// Ücretsiz sunucu uyuyorsa ilk istek bir dakika kadar sürer. İki saniyede cevap gelmezse düğmede ve altında
    /// "Sunucu uyanıyor" yazar; kullanıcı uygulamanın donduğunu düşünmez.
    /// </summary>
    private async Task<T> UyanirkenBekle<T>(Task<T> istek, SimpleButton dugme, LabelControl bilgi)
    {
        await UyanirkenBekle((Task)istek, dugme, bilgi);
        return await istek;
    }

    private async Task UyanirkenBekle(Task istek, SimpleButton dugme, LabelControl bilgi)
    {
        if (await Task.WhenAny(istek, Task.Delay(2000)) != istek && !IsDisposed)
        {
            dugme.Text = "Sunucu uyanıyor...";
            bilgi.Appearance.ForeColor = Marka.SoluMetin;
            bilgi.Text = "Sunucu bir süredir kullanılmadığı için uyuyordu, açılması bir dakika kadar sürebilir. Lütfen bekle.";
            Yerlestir();
        }
        try { await istek; }
        finally
        {
            if (!IsDisposed)
            {
                bilgi.Text = "";
                bilgi.Appearance.ForeColor = Marka.Bordo;
            }
        }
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
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(Marka.Logo, ClientRectangle);
        }
    }

    /// <summary>İnce ayırıcı çizgi.</summary>
    private sealed class Ayrac : Control
    {
        public Ayrac()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using var kalem = new Pen(Marka.Kenar);
            e.Graphics.DrawLine(kalem, 0, Height / 2, Width, Height / 2);
        }
    }
}
