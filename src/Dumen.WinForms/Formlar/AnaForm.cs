using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using Dumen.Application.Oturum;
using Dumen.Domain;
using Dumen.WinForms.Moduller;
using Microsoft.Extensions.DependencyInjection;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Ana kabuk: üstte Ribbon, solda Accordion menü, ortada sekmeli belge alanı, sağda AI asistan paneli.
/// Her menü öğesi bir modülü (UserControl) sekme olarak açar.
/// </summary>
public partial class AnaForm : RibbonForm
{
    private readonly IServiceProvider _servisler;
    private readonly IOturum _oturum;

    public AnaForm(IServiceProvider servisler, IOturum oturum)
    {
        _servisler = servisler;
        _oturum = oturum;
        InitializeComponent();

        bsiKullanici.Caption = $"Oturum: {_oturum.AdSoyad}";
        aceYonetim.Visible = _oturum.YetkisiVarMi(Yetkiler.KullaniciYonet);
        bbiAsistan.Enabled = _oturum.YetkisiVarMi(Yetkiler.AiKullan);
        dpAsistan.Visibility = bbiAsistan.Enabled
            ? DevExpress.XtraBars.Docking.DockVisibility.Visible
            : DevExpress.XtraBars.Docking.DockVisibility.Hidden;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ModulAc<AnaPanelModulu>("Ana panel");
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

    private void bbiAsistan_ItemClick(object? sender, ItemClickEventArgs e)
    {
        dpAsistan.Visibility = dpAsistan.Visibility == DevExpress.XtraBars.Docking.DockVisibility.Visible
            ? DevExpress.XtraBars.Docking.DockVisibility.Hidden
            : DevExpress.XtraBars.Docking.DockVisibility.Visible;
    }

    private void bbiYenile_ItemClick(object? sender, ItemClickEventArgs e)
    {
        if (tabbedView.ActiveDocument?.Control is IYenilenebilir y)
            y.Yenile();
    }

    private void bbiYeniProje_ItemClick(object? sender, ItemClickEventArgs e)
    {
        ModulAc<ProjeListesiModulu>("Projeler");
        if (tabbedView.ActiveDocument?.Control is ProjeListesiModulu m)
            m.YeniProje();
    }
}
