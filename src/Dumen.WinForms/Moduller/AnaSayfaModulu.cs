using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using Dumen.Application.Dto;
using Dumen.Application.Servisler;

namespace Dumen.WinForms.Moduller;

/// <summary>Ana sayfa (Benim işlerim): oturumdaki kullanıcıya atanmış açık görevler.</summary>
public partial class AnaSayfaModulu : XtraUserControl, IYenilenebilir
{
    private readonly IGorevServisi _gorevler;

    public AnaSayfaModulu(IGorevServisi gorevler)
    {
        _gorevler = gorevler;
        InitializeComponent();
        gridView.RowStyle += GecikenleriBoya;
        gridView.OptionsBehavior.Editable = false;
        gridView.DoubleClick += (_, _) =>
        {
            if (gridView.GetFocusedRow() is GorevOzetDto g) (FindForm() as Formlar.AnaForm)?.GorevAc(g.Id);
        };
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode) await YukleAsync();
    }

    public async void Yenile() => await YukleAsync();

    private async Task YukleAsync()
    {
        try
        {
            gridControl.DataSource = await _gorevler.BanaAtananlarAsync();
            gridView.BestFitColumns();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private void GecikenleriBoya(object? sender, RowStyleEventArgs e)
    {
        if (gridView.GetRow(e.RowHandle) is GorevOzetDto { GeciktiMi: true })
            e.Appearance.ForeColor = Marka.Uyari;
    }
}
