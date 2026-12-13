using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using Dumen.Application.Oturum;
using Dumen.Domain;
using Dumen.WinForms.Moduller;
using Microsoft.Extensions.DependencyInjection;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Ana kabuk: üstte ince bir çubuk (ayarlar dişlisi ve asistan düğmesi), solda Accordion menü,
/// ortada sekmeli belge alanı, sağda AI asistan paneli. Her menü öğesi bir modülü sekme olarak açar.
/// </summary>
public partial class AnaForm : XtraForm
{
    private readonly IServiceProvider _servisler;
    private readonly IOturum _oturum;

    public AnaForm(IServiceProvider servisler, IOturum oturum)
    {
        _servisler = servisler;
        _oturum = oturum;
        InitializeComponent();

        lblKullanici.Text = _oturum.AdSoyad;

        // Üst çubuk marka renginde: yeşil zemin, krem yazı
        pnlUst.Appearance.BackColor = Marka.Yesil;
        pnlUst.Appearance.Options.UseBackColor = true;
        pnlUst.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        lblBaslik.Appearance.ForeColor = Marka.Krem;
        lblKullanici.Appearance.ForeColor = Marka.Krem;
        aceYonetim.Visible = _oturum.YetkisiVarMi(Yetkiler.KullaniciYonet);
        btnAsistan.Enabled = _oturum.YetkisiVarMi(Yetkiler.AiKullan);
        dpAsistan.Visibility = btnAsistan.Enabled
            ? DevExpress.XtraBars.Docking.DockVisibility.Visible
            : DevExpress.XtraBars.Docking.DockVisibility.Hidden;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ModulAc<AnaPanelModulu>("Ana panel");
    }

    /// <summary>Kısayollar: F5 açık ekranı yeniler, Ctrl+K asistan panelini açıp kapatır.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F5:
                if (tabbedView.ActiveDocument?.Control is IYenilenebilir y) y.Yenile();
                return true;
            case Keys.Control | Keys.K:
                AsistanAcKapat();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Modülü yeni sekmede açar; zaten açıksa o sekmeye geçer.</summary>
    public void ModulAc<T>(string baslik) where T : Control
    {
        var mevcut = tabbedView.Documents.FirstOrDefault(d => d.Control is T);
        if (mevcut is not null)
        {
            tabbedView.Controller.Activate(mevcut);
            return;
        }

        var modul = ActivatorUtilities.CreateInstance<T>(_servisler);
        modul.Text = baslik;
        var belge = tabbedView.AddDocument(modul);
        belge.Caption = baslik;
        tabbedView.Controller.Activate(belge);
    }

    private void accordion_ElementClick(object? sender, ElementClickEventArgs e)
    {
        if (e.Element.Style != ElementStyle.Item) return;
        switch (e.Element.Name)
        {
            case nameof(aceAnaSayfa): ModulAc<AnaPanelModulu>("Ana panel"); break;
            case nameof(aceProjeler): ModulAc<ProjeListesiModulu>("Projeler"); break;
            case nameof(aceGorevler): ModulAc<AnaSayfaModulu>("Görevlerim"); break;
            default:
                XtraMessageBox.Show($"'{e.Element.Text}' ekranı henüz hazır değil.", "Dümen");
                break;
        }
    }

    private void btnAsistan_Click(object? sender, EventArgs e) => AsistanAcKapat();

    private void AsistanAcKapat()
    {
        if (!btnAsistan.Enabled) return;
        dpAsistan.Visibility = dpAsistan.Visibility == DevExpress.XtraBars.Docking.DockVisibility.Visible
            ? DevExpress.XtraBars.Docking.DockVisibility.Hidden
            : DevExpress.XtraBars.Docking.DockVisibility.Visible;
    }

    private void btnAyarlar_Click(object? sender, EventArgs e)
    {
        using var ayarlar = ActivatorUtilities.CreateInstance<AyarlarFormu>(_servisler);
        ayarlar.ShowDialog(this);
    }
}
