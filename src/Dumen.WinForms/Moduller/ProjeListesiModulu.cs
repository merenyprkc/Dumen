using DevExpress.XtraEditors;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Moduller;

/// <summary>Proje listesi: yeni proje, düzenleme (çift tıklama) ve arşivleme.</summary>
public partial class ProjeListesiModulu : XtraUserControl, IYenilenebilir
{
    private readonly IProjeServisi _projeler;
    private readonly IOturum _oturum;
    private readonly SimpleButton _btnYeni = new() { Text = "Yeni proje" };
    private readonly SimpleButton _btnDuzenle = new() { Text = "Düzenle" };
    private readonly SimpleButton _btnArsiv = new() { Text = "Arşivle" };

    public ProjeListesiModulu(IProjeServisi projeler, IOturum oturum)
    {
        _projeler = projeler;
        _oturum = oturum;
        InitializeComponent();
        DugmeleriKur();
    }

    private void DugmeleriKur()
    {
        var x = 230;
        foreach (var b in new[] { _btnYeni, _btnDuzenle, _btnArsiv })
        {
            b.Size = new Size(100, 26);
            b.Location = new Point(x, 5);
            panelUst.Controls.Add(b);
            x += 108;
        }
        _btnYeni.Appearance.BackColor = DevExpress.LookAndFeel.DXSkinColors.FillColors.Primary;
        _btnYeni.Appearance.Options.UseBackColor = true;
        _btnYeni.Enabled = _oturum.YetkisiVarMi(Yetkiler.ProjeOlustur);

        // Sade görünüm: gruplama şeridi gizli, arama kutusu Türkçe, durum ve öncelik Türkçe yazılır
        gridView.OptionsView.ShowGroupPanel = false;
        gridView.OptionsFind.FindNullPrompt = "Projelerde ara...";
        gridView.OptionsFind.ShowFindButton = false;
        gridView.OptionsFind.ShowClearButton = false;
        gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is ProjeDurumu d) e.DisplayText = Metinler.Durum(d);
            else if (e.Value is Oncelik o) e.DisplayText = Metinler.Oncelik(o);
        };
        _btnDuzenle.Enabled = _btnArsiv.Enabled = _oturum.YetkisiVarMi(Yetkiler.ProjeAyarYonet);

        _btnYeni.Click += (_, _) => YeniProje();
        _btnDuzenle.Click += (_, _) => Duzenle();
        _btnArsiv.Click += BtnArsiv_Click;
        gridView.DoubleClick += (_, _) => Duzenle();
        gridView.FocusedRowObjectChanged += (_, _) => ArsivDugmesiniGuncelle();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode) await YukleAsync();
    }

    public async void Yenile() => await YukleAsync();

    private ProjeOzetDto? Secili => gridView.GetFocusedRow() as ProjeOzetDto;

    private async Task YukleAsync(int? seciliId = null)
    {
        try
        {
            var onceki = seciliId ?? Secili?.Id;
            var liste = await _projeler.ListeleAsync(chkArsiv.Checked);
            gridControl.DataSource = liste;
            gridView.BestFitColumns();
            if (onceki is { } id)
            {
                var i = liste.ToList().FindIndex(p => p.Id == id);
                if (i >= 0) gridView.FocusedRowHandle = gridView.GetRowHandle(i);
            }
            ArsivDugmesiniGuncelle();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private void ArsivDugmesiniGuncelle() => _btnArsiv.Text = Secili?.ArsivMi == true ? "Geri al" : "Arşivle";

    public async void YeniProje()
    {
        if (!_btnYeni.Enabled) return;
        using var form = new ProjeFormu(_projeler);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            await YukleAsync();
    }

    private async void Duzenle()
    {
        if (!_btnDuzenle.Enabled || Secili is not { } proje) return;
        using var form = new ProjeFormu(_projeler, proje.Id);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            await YukleAsync(proje.Id);
    }

    private async void BtnArsiv_Click(object? sender, EventArgs e)
    {
        if (Secili is not { } proje) return;
        var arsivle = !proje.ArsivMi;
        if (arsivle && XtraMessageBox.Show(FindForm(),
                $"'{proje.Ad}' projesi arşive alınsın mı? Listeden kalkar, \"Arşivdekileri de göster\" ile geri getirebilirsiniz.",
                "Dümen", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            await _projeler.ArsivleAsync(proje.Id, arsivle);
            await YukleAsync();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private async void chkArsiv_CheckedChanged(object? sender, EventArgs e) => await YukleAsync();
}
