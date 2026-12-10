using DevExpress.XtraEditors;
using Dumen.Application.Servisler;

namespace Dumen.WinForms.Formlar;

public partial class GirisFormu : XtraForm
{
    private readonly IKimlikServisi _kimlik;

    public GirisFormu(IKimlikServisi kimlik)
    {
        _kimlik = kimlik;
        InitializeComponent();
    }

    private async void btnGiris_Click(object? sender, EventArgs e)
    {
        lblHata.Text = "";
        if (string.IsNullOrWhiteSpace(txtKullaniciAdi.Text) || string.IsNullOrEmpty(txtSifre.Text))
        {
            lblHata.Text = "Kullanıcı adı ve şifre girin.";
            return;
        }
        await GirisYap(() => _kimlik.GirisYapAsync(txtKullaniciAdi.Text.Trim(), txtSifre.Text));
    }

    private async void btnWindows_Click(object? sender, EventArgs e)
    {
        lblHata.Text = "";
        var hesap = $@"{Environment.UserDomainName}\{Environment.UserName}";
        await GirisYap(() => _kimlik.WindowsIleGirisYapAsync(hesap));
    }

    private async Task GirisYap(Func<Task<Application.Dto.GirisSonucu>> islem)
    {
        UseWaitCursor = true;
        btnGiris.Enabled = btnWindows.Enabled = false;
        try
        {
            var sonuc = await islem();
            if (sonuc.Basarili)
            {
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            lblHata.Text = sonuc.Hata;
            txtSifre.SelectAll();
            txtSifre.Focus();
        }
        catch (Exception ex)
        {
            lblHata.Text = ex.GetBaseException().Message;
        }
        finally
        {
            UseWaitCursor = false;
            btnGiris.Enabled = btnWindows.Enabled = true;
        }
    }
}
