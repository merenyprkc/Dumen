using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Dumen.Application.Dto;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Rolün adı, kapsamı (hangi görevler) ve yetkileri. Hem ekip kurarken hem de Ekip ekranında kullanılır;
/// kaydetmez, sonucu <see cref="Sonuc"/> ile döner.
/// </summary>
public sealed class RolDuzenleFormu : XtraForm
{
    private readonly TextEdit _txtAd = new();
    private readonly RadioGroup _kapsam = new();
    private readonly Dictionary<string, CheckEdit> _kutular = [];
    private readonly RolTaslakDto _rol;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public RolTaslakDto? Sonuc { get; private set; }

    public static string KapsamMetni(RolKapsami k) => k switch
    {
        RolKapsami.TumEkip => "Ekibin bütün görevleri",
        RolKapsami.AltEkip => "Yalnızca kendi alt ekibinin görevleri",
        _ => "Yalnızca kendisine atanan görevler",
    };

    public RolDuzenleFormu(RolTaslakDto? rol = null)
    {

        IconOptions.Icon = Marka.Simgesi;
        _rol = rol ?? new RolTaslakDto(0, "", RolKapsami.Kendisi, [Yetkiler.GorevDurumDegistir, Yetkiler.AiKullan]);
        Text = _rol.Id == 0 && rol is null ? "Yeni rol" : "Rolü düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 680);
        BackColor = Marka.KremAcik;
        Kur();
    }

    private void Kur()
    {
        const int x = 28, w = 504;
        var y = 22;
        var yonetici = _rol.YoneticiRoluMu;

        Controls.Add(Etiket("Rolün adı", x, y));
        y += 22;
        _txtAd.Location = new Point(x, y);
        _txtAd.Properties.AutoHeight = false;
        _txtAd.Size = new Size(w, 38);
        _txtAd.Properties.Appearance.Font = Marka.Yazi(11f);
        _txtAd.Properties.Appearance.Options.UseFont = true;
        _txtAd.Properties.NullValuePrompt = "Ör. Tasarım sorumlusu";
        _txtAd.Text = _rol.Ad;
        Controls.Add(_txtAd);
        y += 52;

        Controls.Add(Etiket("Bu rol hangi görevleri görür ve yönetir?", x, y));
        y += 24;
        foreach (var k in Enum.GetValues<RolKapsami>())
            _kapsam.Properties.Items.Add(new RadioGroupItem(k, KapsamMetni(k)));
        _kapsam.EditValue = yonetici ? RolKapsami.TumEkip : _rol.Kapsam;
        _kapsam.Location = new Point(x, y);
        _kapsam.Size = new Size(w, 86);
        _kapsam.Properties.Columns = 1;
        _kapsam.Properties.Appearance.Font = Marka.Yazi(10f);
        _kapsam.Properties.Appearance.Options.UseFont = true;
        _kapsam.Properties.Appearance.BackColor = Marka.KremAcik;
        _kapsam.Properties.Appearance.Options.UseBackColor = true;
        _kapsam.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _kapsam.Enabled = !yonetici;
        Controls.Add(_kapsam);
        y += 94;

        Controls.Add(Etiket("Yetkiler", x, y));
        y += 24;
        var liste = new XtraScrollableControl { Location = new Point(x, y), Size = new Size(w, ClientSize.Height - y - 80 - (yonetici ? 26 : 0)), BackColor = Marka.KremAcik };
        var ly = 0;
        foreach (var grup in Yetkiler.Tumu.GroupBy(t => t.Grup))
        {
            var g = Yazi.Olustur(grup.Key.ToUpper(new System.Globalization.CultureInfo("tr-TR")), Marka.Kalin(8.5f), Marka.SoluMetin);
            g.Location = new Point(2, ly + 4);
            liste.Controls.Add(g);
            ly += 26;
            foreach (var (kod, aciklama, _) in grup)
            {
                var c = new CheckEdit
                {
                    Text = aciklama,
                    Checked = yonetici || _rol.Yetkiler.Contains(kod),
                    Enabled = !yonetici,
                    Location = new Point(0, ly),
                    Width = w - 30,
                    BackColor = Color.Transparent,
                };
                c.Properties.Appearance.Font = Marka.Yazi(10f);
                c.Properties.Appearance.Options.UseFont = true;
                _kutular[kod] = c;
                liste.Controls.Add(c);
                ly += 26;
            }
            ly += 6;
        }
        Controls.Add(liste);
        y += liste.Height + 8;

        if (yonetici)
        {
            var not = Yazi.Olustur("Yönetici rolü her zaman tam yetkilidir, yalnızca adı değiştirilebilir.", Marka.Yazi(9.5f), Marka.Kiremit);
            not.Location = new Point(x, y);
            Controls.Add(not);
        }

        var kaydet = Dugme.Birincil("Kaydet", 120, 38);
        var vazgec = Dugme.Ikincil("Vazgeç", 100, 38);
        kaydet.Location = new Point(ClientSize.Width - x - 120, ClientSize.Height - 56);
        vazgec.Location = new Point(kaydet.Left - 110, kaydet.Top);
        kaydet.Click += (_, _) => Kaydet();
        vazgec.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.AddRange([kaydet, vazgec]);
        AcceptButton = kaydet;
        CancelButton = vazgec;
    }

    private void Kaydet()
    {
        var ad = _txtAd.Text.Trim();
        if (ad.Length == 0)
        {
            XtraMessageBox.Show(this, "Rolün adını yaz.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            _txtAd.Focus();
            return;
        }
        var secili = _kutular.Where(k => k.Value.Checked).Select(k => k.Key).ToList();
        Sonuc = _rol with { Ad = ad, Kapsam = (RolKapsami)_kapsam.EditValue, Yetkiler = secili };
        DialogResult = DialogResult.OK;
        Close();
    }

    private static LabelControl Etiket(string metin, int x, int y)
    {
        var l = Yazi.Olustur(metin, Marka.Kalin(9.5f), Marka.Metin);
        l.Location = new Point(x, y);
        return l;
    }
}
