using DevExpress.XtraEditors;
using Dumen.Application.Dto;
using Dumen.Application.Servisler;

namespace Dumen.WinForms.Moduller;

/// <summary>Proje listesi. Proje detay ekranı ve tam proje formu sonraki adımda eklenecek.</summary>
public partial class ProjeListesiModulu : XtraUserControl, IYenilenebilir
{
    private readonly IProjeServisi _projeler;

    public ProjeListesiModulu(IProjeServisi projeler)
    {
        _projeler = projeler;
        InitializeComponent();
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
            gridControl.DataSource = await _projeler.ListeleAsync(chkArsiv.Checked);
            gridView.BestFitColumns();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    /// <summary>Geçici hızlı oluşturma; tam proje formu (LayoutControl) geliştirme sırasının 2. adımında.</summary>
    public async void YeniProje()
    {
        var ad = XtraInputBox.Show("Proje adı:", "Yeni proje", "");
        if (string.IsNullOrWhiteSpace(ad)) return;
        try
        {
            var kod = new string(ad.Where(char.IsLetterOrDigit).Take(6).ToArray()).ToUpperInvariant();
            await _projeler.KaydetAsync(new ProjeKaydetDto
            {
                Ad = ad,
                Kod = $"{kod}-{DateTime.Now:HHmmss}",
                BaslangicTarihi = DateTime.Today,
            });
            await YukleAsync();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private async void chkArsiv_CheckedChanged(object? sender, EventArgs e) => await YukleAsync();
}
