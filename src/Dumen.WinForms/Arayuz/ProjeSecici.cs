using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Dumen.Application.Dto;

namespace Dumen.WinForms.Arayuz;

/// <summary>"Tüm projeler" seçeneği olan proje filtresi. Liste yenilenince seçim korunur.</summary>
internal sealed class ProjeSecici : ImageComboBoxEdit
{
    private const int Hepsi = 0;
    private bool _dolduruluyor;

    /// <summary>Kullanıcı seçimi değiştirdi.</summary>
    public event Action? Degisti;

    public int? ProjeId => EditValue is int id && id != Hepsi ? id : null;

    public ProjeSecici()
    {
        Properties.AutoHeight = false;
        Properties.Appearance.Font = Marka.Yazi(10f);
        Properties.Appearance.Options.UseFont = true;
        Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        Properties.DropDownRows = 12;
        Properties.Items.Add(new ImageComboBoxItem("Tüm projeler", (object)Hepsi));
        EditValue = Hepsi;
        EditValueChanged += (_, _) => { if (!_dolduruluyor) Degisti?.Invoke(); };
    }

    public void Doldur(IEnumerable<SecenekDto> projeler)
    {
        var secili = ProjeId;
        var liste = projeler.ToList();
        _dolduruluyor = true;
        Properties.Items.Clear();
        Properties.Items.Add(new ImageComboBoxItem("Tüm projeler", (object)Hepsi));
        foreach (var p in liste) Properties.Items.Add(new ImageComboBoxItem(p.Ad, (object)p.Id));
        EditValue = liste.Any(p => p.Id == secili) ? secili : Hepsi;
        _dolduruluyor = false;
    }
}
