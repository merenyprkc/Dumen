using DevExpress.XtraEditors;
using Dumen.AI;

namespace Dumen.WinForms.Arayuz;

/// <summary>
/// Asistan kullanılamadığında sohbetin yerine çıkan panel: neden kullanılamadığı, "Yeniden bağlan" ve gerekirse "Ayarlar".
/// Bağlantı denetlenirken düğmeler kapanır ve "Bağlanılıyor..." yazar.
/// </summary>
internal sealed class AsistanDurumPaneli : Control
{
    private readonly LabelControl _simge = new() { AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(48, 48) };
    private readonly LabelControl _baslik = Yazi.Olustur("", Marka.Kalin(12f), Marka.Metin);
    private readonly LabelControl _aciklama = Yazi.Olustur("", Marka.Yazi(9.5f), Marka.SoluMetin);
    private readonly SimpleButton _btnBaglan = Dugme.Birincil("Yeniden bağlan", 220, 38);
    private readonly SimpleButton _btnAyarlar = Dugme.Ikincil("Ayarlar'ı aç", 220, 36);

    public event Action? YenidenBaglanIstendi;
    public event Action? AyarlarIstendi;

    public AsistanDurumPaneli()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Marka.KremAcik;

        _simge.Appearance.Font = Marka.Simge(26f);
        _simge.Appearance.ForeColor = Marka.Kiremit;
        _simge.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _simge.Appearance.Options.UseFont = _simge.Appearance.Options.UseForeColor = _simge.Appearance.Options.UseTextOptions = true;
        foreach (var l in new[] { _baslik, _aciklama })
        {
            l.AutoSizeMode = LabelAutoSizeMode.Vertical;
            l.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            l.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            l.Appearance.Options.UseTextOptions = true;
        }
        _btnBaglan.Click += (_, _) => YenidenBaglanIstendi?.Invoke();
        _btnAyarlar.Click += (_, _) => AyarlarIstendi?.Invoke();
        Controls.AddRange([_simge, _baslik, _aciklama, _btnBaglan, _btnAyarlar]);
    }

    public void Goster(AsistanDurumSonucu durum)
    {
        var bekliyor = durum == AsistanDurumSonucu.Kontrol;
        _simge.Text = bekliyor ? "\uE895" : "\uE7BA"; // eşitleme / uyarı
        _simge.Appearance.ForeColor = bekliyor ? Marka.SoluMetin : Marka.Kiremit;
        _baslik.Text = durum.Baslik;
        _aciklama.Text = durum.Aciklama;
        _btnBaglan.Enabled = _btnAyarlar.Enabled = !bekliyor;
        _btnBaglan.Text = bekliyor ? "Bağlanılıyor..." : "Yeniden bağlan";
        _btnAyarlar.Visible = durum.AyarlarIleCozulur || bekliyor;
        Diz();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Diz();
    }

    private void Diz()
    {
        var w = Math.Min(300, Math.Max(160, Width - 40));
        var x = (Width - w) / 2;
        _baslik.Width = _aciklama.Width = w;
        var yukseklik = 48 + 14 + _baslik.Height + 8 + _aciklama.Height + 24 + _btnBaglan.Height + 10 + _btnAyarlar.Height;
        var y = Math.Max(24, (Height - yukseklik) / 2 - 20);
        _simge.Location = new Point((Width - _simge.Width) / 2, y); y += 48 + 14;
        _baslik.Location = new Point(x, y); y += _baslik.Height + 8;
        _aciklama.Location = new Point(x, y); y += _aciklama.Height + 24;
        _btnBaglan.Width = _btnAyarlar.Width = Math.Min(220, w);
        _btnBaglan.Location = new Point((Width - _btnBaglan.Width) / 2, y); y += _btnBaglan.Height + 10;
        _btnAyarlar.Location = new Point((Width - _btnAyarlar.Width) / 2, y);
    }
}
