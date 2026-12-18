using DevExpress.XtraEditors;
using Dumen.AI;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Microsoft.Extensions.Options;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Sağ üstteki dişli ikonundan açılan ayarlar penceresi: tema, hesap (şifre değiştirme) ve yapay zeka bilgisi.
/// Arayüz kodla kurulur.
/// </summary>
public sealed class AyarlarFormu : XtraForm
{
    private readonly IAyarServisi _ayar;
    private readonly IKimlikServisi _kimlik;
    private readonly ComboBoxEdit _cmbTema = new();
    private bool _yukleniyor = true;

    public AyarlarFormu(IAyarServisi ayar, IKimlikServisi kimlik, IOptions<AiAyarlari> ai, IOturum oturum)
    {

        IconOptions.Icon = Marka.Simgesi;
        _ayar = ayar;
        _kimlik = kimlik;

        Text = "Ayarlar";
        ClientSize = new Size(460, 420);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;

        Controls.Add(GorunumGrubu());
        Controls.Add(HesapGrubu(oturum));
        Controls.Add(AiGrubu(ai.Value));

        var kapat = new SimpleButton { Text = "Kapat", Size = new Size(100, 30), Location = new Point(348, 376) };
        kapat.DialogResult = DialogResult.OK;
        Controls.Add(kapat);
        AcceptButton = CancelButton = kapat;
    }

    private GroupControl GorunumGrubu()
    {
        var g = new GroupControl { Text = "Görünüm", Location = new Point(12, 12), Size = new Size(436, 84) };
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
        var g = new GroupControl { Text = "Hesap", Location = new Point(12, 106), Size = new Size(436, 100) };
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

    private static GroupControl AiGrubu(AiAyarlari ai)
    {
        var g = new GroupControl { Text = "Yapay zeka asistanı", Location = new Point(12, 216), Size = new Size(436, 150) };
        g.Controls.Add(new LabelControl { Text = $"Durum: {(ai.Etkin ? "Açık" : "Kapalı")}", Location = new Point(14, 38) });
        g.Controls.Add(new LabelControl { Text = $"Sağlayıcı: {ai.Saglayici}", Location = new Point(14, 60) });
        g.Controls.Add(new LabelControl { Text = $"Model: {ai.Model}", Location = new Point(14, 82) });
        g.Controls.Add(new LabelControl { Text = $"Adres: {ai.Endpoint}", Location = new Point(14, 104) });

        var not = new LabelControl
        {
            Text = "Değiştirmek için appsettings.json'daki \"Ai\" bölümünü düzenleyin.",
            Location = new Point(14, 126), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(408, 18),
        };
        not.Appearance.ForeColor = Marka.SoluMetin;
        not.Appearance.Options.UseForeColor = true;
        g.Controls.Add(not);
        return g;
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
