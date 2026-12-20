using System.Globalization;
using DevExpress.XtraEditors;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Moduller;

/// <summary>Takvim ekranı: ay gezinmesi, "Tümü / Görevlerim" ve proje filtresi, altında aylık takvim.</summary>
public sealed class TakvimModulu : XtraUserControl, IYenilenebilir
{
    private enum Filtre { Tumu, Benim }

    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly ITakvimServisi _takvim;
    private readonly IGorevDetayServisi _detay;
    private readonly IOturum _oturum;

    private readonly Panel _ust = new() { Dock = DockStyle.Top, Height = 150, BackColor = Marka.Zemin };
    private readonly Panel _alt = new() { Dock = DockStyle.Fill, BackColor = Marka.Zemin, Padding = new Padding(32, 0, 32, 12) };
    private readonly LabelControl _lblBaslik = Yazi.Olustur("Takvim", Marka.Kalin(20f), Marka.Bordo);
    private readonly LabelControl _lblAlt = Yazi.Olustur("", Marka.Yazi(10.5f), Marka.SoluMetin);
    private readonly LabelControl _lblAy = Yazi.Olustur("", Marka.Kalin(13f), Marka.Metin);
    private readonly SimpleButton _btnGeri = Dugme.Ikincil("‹", 38, 38), _btnIleri = Dugme.Ikincil("›", 38, 38), _btnBugun = Dugme.Ikincil("Bugün", 84, 38);
    private readonly FiltreSeridi _filtreler = new();
    private readonly ProjeSecici _proje = new();
    private readonly AyTakvimi _ay = new() { Dock = DockStyle.Fill };

    private DateTime _gorunenAy = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private TakvimDto? _veri;
    private Filtre _filtre = Filtre.Tumu;
    private int _yukleme; // hızlı ay değiştirince eski ayın sonucu yenisini ezmesin

    public TakvimModulu(ITakvimServisi takvim, IGorevDetayServisi detay, IOturum oturum)
    {
        _takvim = takvim;
        _detay = detay;
        _oturum = oturum;
        Dock = DockStyle.Fill;
        BackColor = Marka.Zemin;
        Kur();
    }

    private AnaForm? Ana => FindForm() as AnaForm;

    private void Kur()
    {
        _lblBaslik.Location = new Point(32, 26);
        _lblAlt.Location = new Point(34, 68);
        _lblAy.AutoSizeMode = LabelAutoSizeMode.None;
        _lblAy.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _lblAy.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        foreach (var b in new[] { _btnGeri, _btnIleri }) b.Appearance.Font = Marka.Kalin(15f);
        _btnGeri.Click += (_, _) => AyaGit(_gorunenAy.AddMonths(-1));
        _btnIleri.Click += (_, _) => AyaGit(_gorunenAy.AddMonths(1));
        _btnBugun.Click += (_, _) => AyaGit(DateTime.Today);

        // Üye zaten yalnızca kendi görevlerini görür; ona bu filtre gösterilmez
        _filtreler.Location = new Point(32, 104);
        _filtreler.Ekle("Tümü", Filtre.Tumu);
        _filtreler.Ekle("Görevlerim", Filtre.Benim);
        _filtreler.Visible = _oturum.Kapsam != RolKapsami.Kendisi;
        _filtreler.Secildi += f => { _filtre = (Filtre)f; Goster(); };
        _proje.Degisti += Goster;

        _ust.Controls.AddRange([_lblBaslik, _lblAlt, _lblAy, _btnGeri, _btnIleri, _btnBugun, _filtreler, _proje]);
        _ust.Layout += (_, _) =>
        {
            var sag = _ust.Width - 32;
            _btnBugun.Location = new Point(sag - 84, 28);
            _btnIleri.Location = new Point(_btnBugun.Left - 12 - 38, 28);
            _lblAy.Bounds = new Rectangle(_btnIleri.Left - 160, 28, 160, 38);
            _btnGeri.Location = new Point(_lblAy.Left - 38, 28);
            _proje.Bounds = new Rectangle(sag - 220, 104, 220, 33);
        };

        _ay.EklenebilirMi = _oturum.YetkisiVarMi(Yetkiler.GorevDuzenle);
        _ay.TasinabilirMi = o => o is { Tur: TakvimOgeTuru.Gorev, BittiMi: false }
                                 && _oturum.YetkisiVarMi(Yetkiler.GorevDuzenle) && _oturum.KapsamdaMi(o.AtananId);
        _ay.AyDegisecek += yon => AyaGit(_gorunenAy.AddMonths(yon));
        _ay.OgeTiklandi += o =>
        {
            if (o.Tur == TakvimOgeTuru.Gorev) Ana?.GorevAc(o.Id);
            else Ana?.ProjeAc(o.ProjeId);
        };
        _ay.GorevEklenecek += gun => Ana?.YeniGorevAc(_proje.ProjeId, sonTarih: gun);
        _ay.GorevTasindi += async (o, gun) => await TasiAsync(o, gun);

        _alt.Controls.Add(_ay);
        Controls.Add(_alt);
        Controls.Add(_ust);
    }

    // ---------- Veri ----------

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode) await YukleAsync();
    }

    public async void Yenile() => await YukleAsync();

    private async void AyaGit(DateTime ay)
    {
        _gorunenAy = new DateTime(ay.Year, ay.Month, 1);
        Goster(); // ay hemen değişir, kayıtlar gelince dolar
        await YukleAsync();
    }

    private async Task YukleAsync()
    {
        var no = ++_yukleme;
        try
        {
            var (ilk, son) = AyTakvimi.Aralik(_gorunenAy);
            var veri = await _takvim.GetirAsync(ilk, son);
            if (IsDisposed || no != _yukleme) return;
            _veri = veri;
            _proje.Doldur(veri.Projeler);
            Goster();
        }
        catch (Exception ex)
        {
            if (!IsDisposed && no == _yukleme) Program.HataGoster(ex);
        }
    }

    private void Goster()
    {
        _lblAy.Text = _gorunenAy.ToString("MMMM yyyy", Tr);
        var proje = _proje.ProjeId;
        var benim = _filtre == Filtre.Benim;
        bool Uygun(int projeId, int? atananId) => (proje is null || projeId == proje) && (!benim || atananId == _oturum.KullaniciId);

        // "Görevlerim"de kilometre taşları ve proje bitişleri de görünür: kendi planını onlara göre yaparsın
        var ogeler = (_veri?.Ogeler ?? []).Where(o => Uygun(o.ProjeId, o.Tur == TakvimOgeTuru.Gorev ? o.AtananId : _oturum.KullaniciId)).ToList();
        _ay.Ayarla(_gorunenAy, ogeler);

        if (_veri is null) return;
        var buAy = ogeler.Where(o => o.Tur == TakvimOgeTuru.Gorev && !o.BittiMi && o.Tarih.Year == _gorunenAy.Year && o.Tarih.Month == _gorunenAy.Month).ToList();
        var geciken = buAy.Count(o => o.GeciktiMi);
        var tarihsiz = _veri.TarihsizGorevler.Count(g => Uygun(g.ProjeId, g.AtananId));
        _lblAlt.Text = (buAy.Count == 0 ? "Bu ay bekleyen teslim yok" : $"Bu ay {buAy.Count} teslim bekliyor")
                       + (geciken > 0 ? $" · {geciken} tanesi gecikti" : "")
                       + (tarihsiz > 0 ? $" · {tarihsiz} görevin tarihi yok" : "");
    }

    // ---------- İşlemler ----------

    /// <summary>Son tarihi değiştirir. Başlangıç yeni tarihten sonraya kalırsa görevin süresi korunarak o da kaydırılır.</summary>
    private async Task TasiAsync(TakvimOgesi o, DateTime gun)
    {
        var bas = o.Baslangic is { } b && b.Date > gun ? b.Date + (gun - o.Tarih.Date) : o.Baslangic;
        async Task Kaydet(DateTime? yeniBas, DateTime yeniBit)
        {
            try { await _detay.TarihleriAyarlaAsync(o.Id, yeniBas, yeniBit); }
            catch (Exception ex) { Program.HataGoster(ex); }
            await YukleAsync();
            if (Ana is { } ana) await ana.RozetleriGuncelleAsync();
        }

        await Kaydet(bas, gun);
        if (_veri?.Ogeler.Any(x => x.Tur == TakvimOgeTuru.Gorev && x.Id == o.Id && x.Tarih.Date == gun) != true || Ana is not { } pencere) return;
        Bildirim.Goster(pencere, $"\"{o.Baslik}\" son tarihi: {gun.ToString("d MMMM dddd", Tr)}", async () => await Kaydet(o.Baslangic, o.Tarih));
    }
}
