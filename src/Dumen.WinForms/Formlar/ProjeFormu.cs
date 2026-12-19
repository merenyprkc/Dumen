using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Moduller;

namespace Dumen.WinForms.Formlar;

/// <summary>Proje ekleme ve düzenleme formu: bilgiler, tarihler, bütçe ve proje üyeleri. Arayüz kodla kurulur.</summary>
public sealed class ProjeFormu : XtraForm
{
    private sealed class UyeSatiri
    {
        public int KullaniciId { get; set; }
        public string AdSoyad { get; set; } = "";
        public ProjeRolu Rol { get; set; } = ProjeRolu.Uye;
    }

    private readonly IProjeServisi _projeler;
    private readonly int _projeId;

    private readonly TextEdit _txtKod = new(), _txtAd = new();
    private readonly MemoEdit _memoAciklama = new();
    private readonly LookUpEdit _cmbPortfoy = new(), _cmbSahibi = new(), _cmbUyeEkle = new();
    private readonly ImageComboBoxEdit _cmbDurum = new(), _cmbOncelik = new();
    private readonly DateEdit _dtBaslangic = new(), _dtBitis = new();
    private readonly SpinEdit _spnButce = new();
    private readonly GridControl _gridUyeler = new();
    private readonly GridView _gvUyeler = new();
    private readonly BindingList<UyeSatiri> _uyeler = [];
    private readonly LabelControl _lblHata = new();
    private readonly SimpleButton _btnKaydet = new(), _btnIptal = new();

    /// <summary>Yeni proje için 0, düzenleme için projenin Id'si.</summary>
    public ProjeFormu(IProjeServisi projeler, int projeId = 0)
    {
        IconOptions.Icon = Marka.Simgesi;
        _projeler = projeler;
        _projeId = projeId;

        Text = projeId == 0 ? "Yeni proje" : "Projeyi düzenle";
        ClientSize = new Size(640, 640);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;

        Kur();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await YukleAsync();
    }

    // ---------- Arayüz ----------

    private void Kur()
    {
        Alan("Proje kodu", _txtKod, 16, 14, 180);
        Alan("Proje adı", _txtAd, 212, 14, 412);
        _txtKod.Properties.MaxLength = 20;
        _txtAd.Properties.MaxLength = 200;
        _txtKod.Properties.NullValuePrompt = "boşsa otomatik";
        _txtKod.Properties.NullValuePromptShowForEmptyValue = true;

        Alan("Açıklama", _memoAciklama, 16, 66, 608, 70);

        Alan("Portföy", _cmbPortfoy, 16, 158, 296);
        Alan("Proje sahibi", _cmbSahibi, 328, 158, 296);

        Alan("Durum", _cmbDurum, 16, 210, 296);
        Alan("Öncelik", _cmbOncelik, 328, 210, 296);
        foreach (ProjeDurumu d in Enum.GetValues<ProjeDurumu>())
            _cmbDurum.Properties.Items.Add(new ImageComboBoxItem(Metinler.Durum(d), d));
        foreach (Oncelik o in Enum.GetValues<Oncelik>())
            _cmbOncelik.Properties.Items.Add(new ImageComboBoxItem(Metinler.Oncelik(o), o));
        _cmbDurum.EditValue = ProjeDurumu.Planlaniyor;
        _cmbOncelik.EditValue = Oncelik.Normal;

        Alan("Başlangıç", _dtBaslangic, 16, 262, 190);
        Alan("Bitiş", _dtBitis, 222, 262, 190);
        Alan("Bütçe (₺)", _spnButce, 428, 262, 196);
        foreach (var dt in new[] { _dtBaslangic, _dtBitis })
        {
            dt.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
            dt.Properties.NullText = "";
        }
        _spnButce.Properties.Increment = 1000;
        _spnButce.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _spnButce.Properties.DisplayFormat.FormatString = "N0";
        _spnButce.Properties.MinValue = 0;
        _spnButce.Properties.MaxValue = 999_999_999;

        UyeBolumu();

        _lblHata.Location = new Point(16, 566);
        _lblHata.Appearance.ForeColor = Marka.Bordo;
        _lblHata.Appearance.Options.UseForeColor = true;
        _lblHata.AutoSizeMode = LabelAutoSizeMode.None;
        _lblHata.Size = new Size(608, 18);
        Controls.Add(_lblHata);

        _btnKaydet.Text = "Kaydet";
        _btnKaydet.Size = new Size(110, 32);
        _btnKaydet.Location = new Point(404, 594);
        _btnKaydet.Click += Kaydet_Click;
        Controls.Add(_btnKaydet);

        _btnIptal.Text = "Vazgeç";
        _btnIptal.Size = new Size(110, 32);
        _btnIptal.Location = new Point(520, 594);
        _btnIptal.DialogResult = DialogResult.Cancel;
        Controls.Add(_btnIptal);

        AcceptButton = _btnKaydet;
        CancelButton = _btnIptal;
    }

    private void UyeBolumu()
    {
        Controls.Add(new LabelControl { Text = "Proje üyeleri", Location = new Point(16, 314) });

        _cmbUyeEkle.Location = new Point(16, 334);
        _cmbUyeEkle.Size = new Size(400, 24);
        Controls.Add(_cmbUyeEkle);

        var btnEkle = new SimpleButton { Text = "Ekle", Size = new Size(90, 26), Location = new Point(424, 333) };
        btnEkle.Click += (_, _) => UyeEkle();
        Controls.Add(btnEkle);

        var btnCikar = new SimpleButton { Text = "Çıkar", Size = new Size(90, 26), Location = new Point(520, 333) };
        btnCikar.Click += (_, _) => UyeCikar();
        Controls.Add(btnCikar);

        _gridUyeler.Location = new Point(16, 366);
        _gridUyeler.Size = new Size(608, 190);
        _gridUyeler.MainView = _gvUyeler;
        _gridUyeler.ViewCollection.Add(_gvUyeler);
        _gvUyeler.GridControl = _gridUyeler;
        _gvUyeler.OptionsView.ShowGroupPanel = false;
        _gvUyeler.OptionsView.ShowIndicator = false;
        _gvUyeler.OptionsView.ColumnAutoWidth = true;
        _gridUyeler.DataSource = _uyeler;

        var ad = _gvUyeler.Columns.AddVisible(nameof(UyeSatiri.AdSoyad), "Kişi");
        ad.OptionsColumn.AllowEdit = false;

        var rol = _gvUyeler.Columns.AddVisible(nameof(UyeSatiri.Rol), "Proje rolü");
        var rolEditoru = new RepositoryItemImageComboBox { TextEditStyle = TextEditStyles.DisableTextEditor };
        foreach (ProjeRolu r in Enum.GetValues<ProjeRolu>())
            rolEditoru.Items.Add(new ImageComboBoxItem(RolAdi(r), r));
        _gridUyeler.RepositoryItems.Add(rolEditoru);
        rol.ColumnEdit = rolEditoru;
        rol.Width = 160;
        rol.OptionsColumn.FixedWidth = true;

        Controls.Add(_gridUyeler);
    }

    private void Alan(string baslik, Control kutu, int x, int y, int genislik, int yukseklik = 24)
    {
        Controls.Add(new LabelControl { Text = baslik, Location = new Point(x, y) });
        kutu.Location = new Point(x, y + 20);
        kutu.Size = new Size(genislik, yukseklik);
        Controls.Add(kutu);
    }

    private static string RolAdi(ProjeRolu r) => r switch
    {
        ProjeRolu.Yonetici => "Yönetici",
        ProjeRolu.Uye => "Üye",
        ProjeRolu.Izleyici => "İzleyici",
        _ => r.ToString(),
    };

    // ---------- Veri ----------

    private async Task YukleAsync()
    {
        try
        {
            var secenekler = await _projeler.SecenekleriGetirAsync();
            Listele(_cmbSahibi, secenekler.Kullanicilar);
            Listele(_cmbUyeEkle, secenekler.Kullanicilar, "Eklenecek kişiyi seçin...");
            Listele(_cmbPortfoy, secenekler.Portfoyler);
            if (!secenekler.ButceGorur)
            {
                _spnButce.Enabled = false;
                _spnButce.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
                _spnButce.Properties.NullText = "Görme yetkin yok";
                _spnButce.EditValue = null;
            }

            if (_projeId == 0)
            {
                _dtBaslangic.EditValue = DateTime.Today;
                return;
            }

            var p = await _projeler.GetirAsync(_projeId);
            if (p is null)
            {
                XtraMessageBox.Show(this, "Proje bulunamadı, silinmiş olabilir.", "Dümen");
                DialogResult = DialogResult.Cancel;
                return;
            }

            _txtKod.Text = p.Kod;
            _txtAd.Text = p.Ad;
            _memoAciklama.Text = p.Aciklama;
            _cmbPortfoy.EditValue = p.PortfoyId;
            _cmbSahibi.EditValue = p.SahibiId;
            _cmbDurum.EditValue = p.Durum;
            _cmbOncelik.EditValue = p.Oncelik;
            _dtBaslangic.EditValue = p.BaslangicTarihi;
            _dtBitis.EditValue = p.BitisTarihi;
            _spnButce.EditValue = p.Butce;

            foreach (var u in await _projeler.UyeleriGetirAsync(_projeId))
                _uyeler.Add(new UyeSatiri { KullaniciId = u.KullaniciId, AdSoyad = u.AdSoyad, Rol = u.Rol });
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private static void Listele(LookUpEdit kutu, IReadOnlyList<SecenekDto> liste, string bosMetin = "(seçilmedi)")
    {
        kutu.Properties.DataSource = liste;
        kutu.Properties.DisplayMember = nameof(SecenekDto.Ad);
        kutu.Properties.ValueMember = nameof(SecenekDto.Id);
        kutu.Properties.Columns.Clear();
        kutu.Properties.Columns.Add(new LookUpColumnInfo(nameof(SecenekDto.Ad), "Ad"));
        kutu.Properties.ShowHeader = false;
        kutu.Properties.ShowFooter = false;
        kutu.Properties.TextEditStyle = TextEditStyles.Standard;
        kutu.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        kutu.Properties.NullText = bosMetin;
    }

    private void UyeEkle()
    {
        if (_cmbUyeEkle.EditValue is not int id) return;
        if (_uyeler.Any(u => u.KullaniciId == id))
        {
            _lblHata.Text = "Bu kişi zaten projede.";
            return;
        }
        _lblHata.Text = "";
        var ad = ((IReadOnlyList<SecenekDto>)_cmbUyeEkle.Properties.DataSource).First(s => s.Id == id).Ad;
        _uyeler.Add(new UyeSatiri { KullaniciId = id, AdSoyad = ad, Rol = ProjeRolu.Uye });
        _cmbUyeEkle.EditValue = null;
    }

    private void UyeCikar()
    {
        if (_gvUyeler.GetFocusedRow() is UyeSatiri satir)
            _uyeler.Remove(satir);
    }

    private async void Kaydet_Click(object? sender, EventArgs e)
    {
        _lblHata.Text = "";
        if (string.IsNullOrWhiteSpace(_txtAd.Text))
        {
            _lblHata.Text = "Proje adı boş olamaz.";
            _txtAd.Focus();
            return;
        }
        if (_dtBaslangic.EditValue is DateTime b && _dtBitis.EditValue is DateTime s && b > s)
        {
            _lblHata.Text = "Bitiş tarihi başlangıçtan önce olamaz.";
            return;
        }

        var dto = new ProjeKaydetDto
        {
            Id = _projeId,
            Kod = string.IsNullOrWhiteSpace(_txtKod.Text) ? $"PRJ-{DateTime.Now:yyMMddHHmm}" : _txtKod.Text.Trim(),
            Ad = _txtAd.Text.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(_memoAciklama.Text) ? null : _memoAciklama.Text.Trim(),
            PortfoyId = _cmbPortfoy.EditValue as int?,
            SahibiId = _cmbSahibi.EditValue as int?,
            BaslangicTarihi = _dtBaslangic.EditValue as DateTime?,
            BitisTarihi = _dtBitis.EditValue as DateTime?,
            Butce = _spnButce.EditValue is null or DBNull ? null : Convert.ToDecimal(_spnButce.EditValue),
            Durum = _cmbDurum.EditValue is ProjeDurumu d ? d : ProjeDurumu.Planlaniyor,
            Oncelik = _cmbOncelik.EditValue is Oncelik o ? o : Oncelik.Normal,
            // Düzenlemede üye listesi yüklendiyse eşitlenir; yüklenmediyse üyelere dokunulmaz
            Uyeler = _uyeler.Count == 0 && _projeId == 0 ? null
                : _uyeler.Select(u => new ProjeUyeDto(u.KullaniciId, u.AdSoyad, u.Rol)).ToList(),
        };

        _btnKaydet.Enabled = false;
        try
        {
            await _projeler.KaydetAsync(dto);
            DialogResult = DialogResult.OK;
        }
        catch (ArgumentException ex)
        {
            _lblHata.Text = ex.Message;
        }
        catch (YetkiYokException)
        {
            _lblHata.Text = "Bu işlem için yetkiniz yok.";
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
        finally
        {
            _btnKaydet.Enabled = true;
        }
    }
}
