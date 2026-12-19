using DevExpress.XtraEditors;
using Dumen.AI;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Asistanın yapmak istediği değişiklikleri gösterip onay isteyen pencere. Birden fazla öneride her satırın
/// yanında işaret kutusu olur; kullanıcı istemediklerini çıkarabilir.
/// </summary>
internal sealed class AsistanOnayFormu : XtraForm
{
    private const int Genislik = 520, Kenar = 24, EnCokListe = 420;
    private readonly List<CheckEdit> _kutular = [];
    private readonly int _satirSayisi;
    private readonly SimpleButton _uygula;

    public AsistanOnayFormu(AsistanOnerisi oneri)
    {
        IconOptions.Icon = Marka.Simgesi;
        _satirSayisi = oneri.Satirlar.Count;
        Text = "Asistan";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;

        var baslik = Metin(oneri.Baslik, Marka.Kalin(13f), Marka.Bordo, Genislik - 2 * Kenar);
        baslik.Location = new Point(Kenar, 20);
        Controls.Add(baslik);

        var liste = new XtraScrollableControl { Location = new Point(0, baslik.Bottom + 14) };
        var y = 0;
        foreach (var satir in oneri.Satirlar) y = SatirEkle(liste, satir, y, oneri.Secilebilir);
        liste.Size = new Size(Genislik, Math.Min(y, EnCokListe));
        Controls.Add(liste);

        var alt = liste.Bottom + 18;
        _uygula = new SimpleButton { Text = oneri.DugmeMetni, DialogResult = DialogResult.OK, Size = new Size(120, 36), Location = new Point(Genislik - Kenar - 120, alt) };
        _uygula.Appearance.BackColor = Marka.Yesil;
        _uygula.Appearance.ForeColor = Marka.KremAcik;
        _uygula.Appearance.Options.UseBackColor = _uygula.Appearance.Options.UseForeColor = true;
        var iptal = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Size = new Size(90, 36), Location = new Point(_uygula.Left - 98, alt) };
        Controls.AddRange([_uygula, iptal]);
        CancelButton = iptal; // AcceptButton yok: sohbette yazarken basılan Enter yanlışlıkla onaylamasın
        ClientSize = new Size(Genislik, alt + 36 + 20);
        ActiveControl = iptal;
    }

    /// <summary>İşaretli satırların sıra numaraları.</summary>
    public IReadOnlyList<int> Secilenler => _kutular.Count == 0
        ? Enumerable.Range(0, _satirSayisi).ToList()
        : Enumerable.Range(0, _satirSayisi).Where(i => _kutular[i].Checked).ToList();

    private int SatirEkle(Control liste, OneriSatiri satir, int y, bool secilebilir)
    {
        var x = Kenar;
        if (secilebilir)
        {
            var kutu = new CheckEdit { Checked = true, Location = new Point(Kenar, y), Size = new Size(22, 22), AccessibleName = satir.Baslik };
            kutu.Properties.Caption = "";
            kutu.CheckedChanged += (_, _) => _uygula.Enabled = _kutular.Any(k => k.Checked);
            _kutular.Add(kutu);
            liste.Controls.Add(kutu);
            x += 28;
        }
        var genislik = Genislik - x - Kenar - SystemInformation.VerticalScrollBarWidth;

        void Ekle(string metin, Font yazi, Color renk, int bosluk)
        {
            var l = Metin(metin, yazi, renk, genislik);
            l.Location = new Point(x, y);
            liste.Controls.Add(l);
            y = l.Bottom + bosluk;
        }

        Ekle(satir.Baslik, Marka.Kalin(10.5f), Marka.Metin, 2);
        if (satir.Ayrinti is not null) Ekle(satir.Ayrinti, Marka.Yazi(9.5f), Marka.SoluMetin, 4);
        foreach (var madde in satir.AltMaddeler ?? []) Ekle("•  " + madde, Marka.Yazi(9.5f), Marka.Metin, 2);
        return y + 10;
    }

    private static Label Metin(string metin, Font yazi, Color renk, int genislik)
    {
        var l = new Label { Text = metin, Font = yazi, ForeColor = renk, BackColor = Color.Transparent, UseMnemonic = false, AutoSize = true, MaximumSize = new Size(genislik, 0) };
        l.Size = l.GetPreferredSize(new Size(genislik, 0));
        return l;
    }
}
