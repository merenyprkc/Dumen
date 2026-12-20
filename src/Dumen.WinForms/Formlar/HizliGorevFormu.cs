using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Moduller;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// "Yeni görev" düğmesinin (Ctrl+N) açtığı kısa form: başlık yazıp Enter'a basmak yeter.
/// Proje son seçilen projede kalır, atanan kişi varsayılan olarak giriş yapan kişidir.
/// </summary>
public sealed class HizliGorevFormu : XtraForm
{
    private static int? _sonProjeId;

    private readonly IProjeServisi _projeler;
    private readonly IGorevServisi _gorevler;
    private readonly IOturum _oturum;
    private readonly TextEdit _txtBaslik = new();
    private readonly LookUpEdit _cmbProje = new(), _cmbAtanan = new();
    private readonly DateEdit _dtBitis = new();
    private readonly ImageComboBoxEdit _cmbOncelik = new();
    private readonly LabelControl _lblHata = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.Bordo);
    private readonly SimpleButton _btnEkle = Dugme.Birincil("Görevi ekle", 130, 36);

    public string Baslik => _txtBaslik.Text.Trim();

    /// <summary>Açılışta seçili gelecek proje (proje panosundan açılınca o proje).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int? BaslangicProjeId { get; set; }
    /// <summary>Görevin ekleneceği durum (panoda bir sütundan açılınca o sütun); yoksa projenin ilk durumu.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int? DurumId { get; set; }
    /// <summary>Açılışta dolu gelecek son tarih (takvimde bir günden açılınca o gün).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public DateTime? SonTarih { get => _dtBitis.EditValue as DateTime?; set => _dtBitis.EditValue = value; }
    /// <summary>Eklenen görevin Id'si ("Geri al" için).</summary>
    public int EklenenId { get; private set; }

    public HizliGorevFormu(IProjeServisi projeler, IGorevServisi gorevler, IOturum oturum)
    {

        IconOptions.Icon = Marka.Simgesi;
        _projeler = projeler;
        _gorevler = gorevler;
        _oturum = oturum;

        Text = "Yeni görev";
        ClientSize = new Size(520, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;

        var lblBaslik = Yazi.Olustur("Ne yapılacak?", Marka.Kalin(10f), Marka.Metin);
        lblBaslik.Location = new Point(24, 20);
        _txtBaslik.Location = new Point(24, 44);
        _txtBaslik.Size = new Size(472, 34);
        _txtBaslik.Properties.AutoHeight = false;
        _txtBaslik.Properties.Appearance.Font = Marka.Yazi(11f);
        _txtBaslik.Properties.Appearance.Options.UseFont = true;
        _txtBaslik.Properties.NullValuePrompt = "Örn: Giriş ekranını tasarla";
        _txtBaslik.Properties.NullValuePromptShowForEmptyValue = true;
        _txtBaslik.Properties.MaxLength = 300;
        Controls.AddRange([lblBaslik, _txtBaslik]);

        Alan("Proje", _cmbProje, 24, 96, 232);
        Alan("Kime atansın?", _cmbAtanan, 264, 96, 232);
        Alan("Son tarih", _dtBitis, 24, 156, 232);
        Alan("Öncelik", _cmbOncelik, 264, 156, 232);
        _dtBitis.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _dtBitis.Properties.NullText = "Tarih yok";
        _cmbOncelik.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var o in Enum.GetValues<Oncelik>())
            _cmbOncelik.Properties.Items.Add(new ImageComboBoxItem(Metinler.Oncelik(o), o));
        _cmbOncelik.EditValue = Oncelik.Normal;

        _lblHata.Location = new Point(24, 226);
        Controls.Add(_lblHata);

        var ipucu = Yazi.Olustur("Enter ile ekle, Esc ile kapat", Marka.Yazi(9f), Marka.SoluMetin);
        ipucu.Location = new Point(24, 282);
        Controls.Add(ipucu);

        _btnEkle.Location = new Point(366, 272);
        _btnEkle.Click += Ekle_Click;
        var iptal = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Size = new Size(90, 36), Location = new Point(268, 272) };
        Controls.AddRange([_btnEkle, iptal]);
        AcceptButton = _btnEkle;
        CancelButton = iptal;
    }

    private void Alan(string baslik, Control kutu, int x, int y, int genislik)
    {
        var l = Yazi.Olustur(baslik, Marka.Yazi(9.5f), Marka.SoluMetin);
        l.Location = new Point(x, y);
        kutu.Location = new Point(x, y + 20);
        kutu.Size = new Size(genislik, 28);
        Controls.AddRange([l, kutu]);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _txtBaslik.Focus();
        try
        {
            var projeler = (await _projeler.ListeleAsync()).Select(p => new SecenekDto(p.Id, p.Ad)).ToList();
            var kisiler = (await _projeler.SecenekleriGetirAsync()).Kullanicilar;
            Listele(_cmbProje, projeler);
            Listele(_cmbAtanan, kisiler);
            _cmbAtanan.EditValue = _oturum.KullaniciId;
            if (projeler.Count == 0)
            {
                _lblHata.Text = "Önce bir proje oluşturmalısın (Projeler › Yeni proje).";
                _btnEkle.Enabled = false;
                return;
            }
            _cmbProje.EditValue = projeler.Any(p => p.Id == BaslangicProjeId) ? BaslangicProjeId
                : projeler.Any(p => p.Id == _sonProjeId) ? _sonProjeId : projeler[0].Id;
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private static void Listele(LookUpEdit kutu, IReadOnlyList<SecenekDto> liste)
    {
        kutu.Properties.DataSource = liste;
        kutu.Properties.DisplayMember = nameof(SecenekDto.Ad);
        kutu.Properties.ValueMember = nameof(SecenekDto.Id);
        kutu.Properties.Columns.Clear();
        kutu.Properties.Columns.Add(new LookUpColumnInfo(nameof(SecenekDto.Ad), "Ad"));
        kutu.Properties.ShowHeader = false;
        kutu.Properties.ShowFooter = false;
        kutu.Properties.NullText = "(seçilmedi)";
    }

    private async void Ekle_Click(object? sender, EventArgs e)
    {
        _lblHata.Text = "";
        if (Baslik.Length == 0) { _lblHata.Text = "Görevin ne olduğunu yaz."; _txtBaslik.Focus(); return; }
        if (_cmbProje.EditValue is not int projeId) { _lblHata.Text = "Bir proje seç."; return; }

        _btnEkle.Enabled = false;
        try
        {
            EklenenId = await _gorevler.KaydetAsync(new GorevKaydetDto
            {
                ProjeId = projeId,
                DurumId = projeId == BaslangicProjeId ? DurumId : null,
                Baslik = Baslik,
                AtananId = _cmbAtanan.EditValue as int?,
                BitisTarihi = _dtBitis.EditValue as DateTime?,
                Oncelik = _cmbOncelik.EditValue is Oncelik o ? o : Oncelik.Normal,
            });
            _sonProjeId = projeId;
            DialogResult = DialogResult.OK;
        }
        catch (ArgumentException ex) { _lblHata.Text = ex.Message; }
        catch (YetkiYokException) { _lblHata.Text = "Görev eklemek için yetkin yok."; }
        catch (Exception ex) { Program.HataGoster(ex); }
        finally { _btnEkle.Enabled = true; }
    }
}
