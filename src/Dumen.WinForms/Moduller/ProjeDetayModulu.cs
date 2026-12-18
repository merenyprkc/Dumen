using System.Globalization;
using DevExpress.XtraEditors;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Formlar;

namespace Dumen.WinForms.Moduller;

/// <summary>
/// Kanban panosu. projeId verilirse o projenin panosudur; 0 verilirse "Görevlerim" panosudur:
/// bana atanan, farklı projelerdeki görevler aynı adlı durum sütunlarında toplanır ve kartta proje adı yazar.
/// Proje içi Kanban panosu. Her iş akışı durumu bir sütundur; kartlar sürüklenerek taşınır,
/// tıklayınca görev detayı açılır, sağ tıkla hızlı işlemler yapılır. Kısayollar: Enter aç,
/// Ctrl+D kopyala, Del sil, Ctrl+Z son işlemi geri al. Her işlemden sonra "Geri al"lı bildirim çıkar.
/// </summary>
public sealed class ProjeDetayModulu : XtraUserControl, IYenilenebilir
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly IServiceProvider _servisler;
    private readonly IProjeServisi _projeler;
    private readonly IGorevServisi _gorevler;
    private readonly IGorevDetayServisi _detay;
    private readonly IOturum _oturum;

    private readonly Panel _ust = new() { Dock = DockStyle.Top, Height = 158, BackColor = Marka.Zemin };
    private readonly LabelControl _lblBaslik = Yazi.Olustur("", Marka.Kalin(20f), Marka.Bordo);
    private readonly LabelControl _lblBilgi = Yazi.Olustur("", Marka.Yazi(10f), Marka.SoluMetin);
    private readonly SimpleButton _btnGorev = Dugme.Birincil("＋  Görev ekle", 140, 38);
    private readonly SimpleButton _btnAyarlar = Dugme.Ikincil("Proje ayarları", 130, 38);
    private readonly TextEdit _txtAra = new();
    private readonly SecimCipi _cipBenim = new("Sadece benimkiler");
    private readonly SecimCipi _cipFiltre = new("Filtrele  ▾");
    private readonly Panel _pano = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Marka.Zemin };
    private readonly List<KanbanSutunu> _sutunlar = [];
    private readonly ZamanCizelgesi _gantt = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly FiltreSeridi _gorunum = new();
    private IReadOnlyList<KilometretasiDto> _taslar = [];

    private enum Gorunum { Pano, Zaman }

    private ProjeOzetDto? _proje;
    private IReadOnlyList<DurumDto> _durumlar = [];
    private IReadOnlyList<KanbanGorevDto> _kartlar = [];
    private IReadOnlyList<ProjeUyeDto> _uyeler = [];
    private readonly HashSet<Oncelik> _oncelikFiltresi = [];
    private bool _sadeceGeciken;
    private int? _seciliId;
    private Func<Task>? _geriAl;
    private bool _yerlestiriliyor;
    private readonly Dictionary<int, IReadOnlyList<DurumDto>> _projeDurumlari = [];
    private readonly Dictionary<int, IReadOnlyList<ProjeUyeDto>> _projeUyeleri = [];
    private readonly HashSet<int> _projeFiltresi = [];

    /// <summary>Görevlerim panosu mu (tek proje yerine bana atanan bütün görevler)?</summary>
    private bool Benim => ProjeId == 0;

    public int ProjeId { get; }

    public ProjeDetayModulu(IServiceProvider servisler, IProjeServisi projeler, IGorevServisi gorevler,
        IGorevDetayServisi detay, IOturum oturum, int projeId)
    {
        _servisler = servisler;
        _projeler = projeler;
        _gorevler = gorevler;
        _detay = detay;
        _oturum = oturum;
        ProjeId = projeId;
        Dock = DockStyle.Fill;
        BackColor = Marka.Zemin;
        Kur();
    }

    private bool Duzenler => _oturum.YetkisiVarMi(Yetkiler.GorevDuzenle);
    private Form Pencere => FindForm()!;

    // ---------- Arayüz ----------

    private void Kur()
    {
        if (Benim)
        {
            _lblBaslik.Text = "Görevlerim";
            _btnAyarlar.Visible = false;
            _cipBenim.Visible = false;
            _btnGorev.Click += (_, _) => (FindForm() as AnaForm)?.YeniGorevAc();
        }
        var geri = Dugme.Baglanti("‹  Projeler", Marka.SoluMetin, () => (FindForm() as AnaForm)?.Ac("projeler"), altiCizili: false);
        geri.Location = new Point(32, 18);
        geri.Visible = !Benim;
        _lblBaslik.Location = new Point(30, 40);
        _lblBilgi.Location = new Point(34, 80);

        if (!Benim)
        {
            _btnGorev.Click += (_, _) => (FindForm() as AnaForm)?.YeniGorevAc(ProjeId, _durumlar.FirstOrDefault()?.Id);
            _btnAyarlar.Click += (_, _) => ProjeAyarlari();
            _btnAyarlar.Visible = _oturum.YetkisiVarMi(Yetkiler.ProjeAyarYonet);
        }
        _btnGorev.Visible = Duzenler;

        _txtAra.Properties.AutoHeight = false;
        _txtAra.Size = new Size(240, 34);
        _txtAra.Location = new Point(32, 112);
        _txtAra.Properties.NullValuePrompt = "Görevlerde ara";
        _txtAra.Properties.Appearance.Font = Marka.Yazi(10f);
        _txtAra.Properties.Appearance.Options.UseFont = true;
        _txtAra.Properties.NullValuePromptShowForEmptyValue = true;
        _txtAra.EditValueChanged += (_, _) => KartlariDiz();
        _txtAra.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) _txtAra.Text = ""; };

        _cipBenim.Location = new Point(284, 113);
        _cipBenim.Tiklandi += () => { _cipBenim.Secili = !_cipBenim.Secili; KartlariDiz(); };
        _cipFiltre.Location = new Point(Benim ? 284 : _cipBenim.Right + 8, 113);
        _cipFiltre.Tiklandi += FiltreMenusu;

        _gorunum.Ekle("Pano", Gorunum.Pano);
        _gorunum.Ekle("Zaman çizelgesi", Gorunum.Zaman);
        _gantt.CokluProje = Benim;
        _gorunum.Secildi += g =>
        {
            var zaman = (Gorunum)g == Gorunum.Zaman;
            _gantt.Visible = zaman;
            _pano.Visible = !zaman;
            if (zaman) _gantt.Focus();
        };
        GanttKur();

        _ust.Controls.AddRange([geri, _lblBaslik, _lblBilgi, _btnGorev, _btnAyarlar, _txtAra, _cipBenim, _cipFiltre, _gorunum]);
        _ust.Layout += (_, _) =>
        {
            _btnGorev.Location = new Point(_ust.Width - 32 - _btnGorev.Width, 40);
            _gorunum.Location = new Point(_ust.Width - 32 - _gorunum.Width, 113);
            _btnAyarlar.Location = new Point((_btnGorev.Visible ? _btnGorev.Left : _ust.Width - 32) - 10 - _btnAyarlar.Width, 40);
        };

        _pano.Layout += (_, _) => SutunlariYerlestir();
        Controls.Add(_gantt);
        Controls.Add(_pano);
        Controls.Add(_ust);
    }

    private void SutunlariYerlestir()
    {
        if (_sutunlar.Count == 0 || _yerlestiriliyor) return;
        _yerlestiriliyor = true;
        try
        {
            // Hesap kaydırma çubuklarına bağlı olmayan dış genişlikten yapılır; yoksa çubuk açılıp
            // kapandıkça yerleşim kendini tekrar tetikler. Sütunlar sığacak kadar daralır (en az 240px).
            var n = _sutunlar.Count;
            var w = Math.Clamp((_pano.Width - 64 - 16 * (n - 1)) / n, 240, 330);
            var sigar = 64 + n * w + 16 * (n - 1) <= _pano.Width;
            var h = Math.Max(320, _pano.Height - 20 - (sigar ? 0 : SystemInformation.HorizontalScrollBarHeight));
            var x = 32 + _pano.AutoScrollPosition.X;
            foreach (var s in _sutunlar)
            {
                s.SetBounds(x, 4, w, h);
                x += w + 16;
            }
        }
        finally
        {
            _yerlestiriliyor = false;
        }
    }

    // ---------- Veri ----------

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
            if (Benim) { await GorevlerimiYukleAsync(); return; }
            _proje = (await _projeler.ListeleAsync(arsivDahil: true)).FirstOrDefault(p => p.Id == ProjeId);
            if (_proje is null) { (FindForm() as AnaForm)?.Ac("projeler"); return; }
            var durumlar = await _detay.DurumlariGetirAsync(ProjeId);
            _taslar = await _detay.KilometretaslariAsync(ProjeId);
            _kartlar = await _detay.PanoGetirAsync(ProjeId);
            if (_uyeler.Count == 0) _uyeler = await _projeler.UyeleriGetirAsync(ProjeId);

            _lblBaslik.Text = _proje.Ad;
            var parcalar = new List<string> { _proje.Kod, Metinler.Durum(_proje.Durum), $"%{_proje.TamamlanmaYuzde} tamamlandı" };
            if (_proje.BitisTarihi is { } b) parcalar.Add("Bitiş " + b.ToString("d MMMM", Tr));
            if (_proje.ArsivMi) parcalar.Add("Arşivde");
            _lblBilgi.Text = string.Join("  ·  ", parcalar);

            if (!durumlar.Select(d => d.Id).SequenceEqual(_durumlar.Select(d => d.Id)))
            {
                _durumlar = durumlar;
                SutunlariOlustur();
            }
            KartlariDiz();
            (FindForm() as AnaForm)?.RozetleriGuncelleAsync();
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    /// <summary>Görevlerim: görevlerin projelerindeki durumlar adlarına göre ortak sütunlarda birleşir.</summary>
    private async Task GorevlerimiYukleAsync()
    {
        _kartlar = await _detay.GorevlerimAsync();
        foreach (var projeId in _kartlar.Select(k => k.Gorev.ProjeId).Distinct())
        {
            if (!_projeDurumlari.ContainsKey(projeId)) _projeDurumlari[projeId] = await _detay.DurumlariGetirAsync(projeId);
            if (!_projeUyeleri.ContainsKey(projeId)) _projeUyeleri[projeId] = await _projeler.UyeleriGetirAsync(projeId);
        }
        // Zaman çizelgesinde görevlerimin projelerinin kilometre taşları, adının başında projesiyle
        var taslar = new List<KilometretasiDto>();
        foreach (var p in _kartlar.Select(k => (k.Gorev.ProjeId, k.Gorev.ProjeAdi)).Distinct())
            taslar.AddRange((await _detay.KilometretaslariAsync(p.ProjeId)).Select(t => t with { Ad = $"{p.ProjeAdi}: {t.Ad}" }));
        _taslar = taslar;

        var acik = _kartlar.Count(k => !k.Gorev.KapaliMi);
        var geciken = _kartlar.Count(k => k.Gorev.GeciktiMi);
        _lblBilgi.Text = acik == 0 ? "Sana atanmış açık görev yok." :
            $"{acik} açık görev  ·  {_kartlar.Select(k => k.Gorev.ProjeId).Distinct().Count()} projede" + (geciken > 0 ? $"  ·  {geciken} gecikmiş" : "");

        // Ortak sütunlar: açık durumlar önce, kapanış durumları sonda; aynı ad tek sütun olur
        var adlar = _projeDurumlari.Values.SelectMany(d => d)
            .GroupBy(d => d.Ad, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => (Ad: g.First().Ad, Kapanis: g.Any(d => d.KapanisMi), Sira: g.Min(d => d.Sira)))
            .OrderBy(x => x.Kapanis).ThenBy(x => x.Sira).ToList();
        if (adlar.Count == 0)
            adlar = [("Yapılacak", false, 0), ("Devam ediyor", false, 1), ("İncelemede", false, 2), ("Tamamlandı", true, 3)];
        var durumlar = adlar.Select((x, i) => new DurumDto(-(i + 1), x.Ad, i, x.Kapanis)).ToList();
        if (!durumlar.Select(d => d.Ad).SequenceEqual(_durumlar.Select(d => d.Ad)))
        {
            _durumlar = durumlar;
            SutunlariOlustur();
        }
        KartlariDiz();
        _ = (FindForm() as AnaForm)?.RozetleriGuncelleAsync();
    }

    /// <summary>Kartın hangi sütunda durduğu (Görevlerim'de durum adına göre).</summary>
    private int SutunId(GorevOzetDto g)
    {
        if (!Benim) return g.DurumId ?? _durumlar.FirstOrDefault()?.Id ?? 0;
        var sutun = _durumlar.FirstOrDefault(d => string.Equals(d.Ad, g.DurumAdi, StringComparison.CurrentCultureIgnoreCase))
            ?? (g.KapaliMi ? _durumlar.LastOrDefault(d => d.KapanisMi) : null) ?? _durumlar.FirstOrDefault();
        return sutun?.Id ?? 0;
    }

    /// <summary>Görevlerim'de ortak sütunu görevin kendi projesindeki duruma çevirir.</summary>
    private DurumDto? GercekDurum(GorevOzetDto g, DurumDto hedef)
    {
        if (hedef.Id > 0) return hedef;
        if (!_projeDurumlari.TryGetValue(g.ProjeId, out var liste) || liste.Count == 0) return null;
        return liste.FirstOrDefault(d => string.Equals(d.Ad, hedef.Ad, StringComparison.CurrentCultureIgnoreCase))
            ?? (hedef.KapanisMi ? liste.LastOrDefault(d => d.KapanisMi) : liste.FirstOrDefault(d => !d.KapanisMi));
    }

    private void SutunlariOlustur()
    {
        foreach (var s in _sutunlar) s.Dispose();
        _sutunlar.Clear();
        for (var i = 0; i < _durumlar.Count; i++)
        {
            var durum = _durumlar[i];
            var renk = durum.KapanisMi ? Marka.Yesil : (i % 3) switch { 0 => Marka.SoluMetin, 1 => ColorTranslator.FromHtml("#4C6B8A"), _ => Marka.Kiremit };
            var sutun = new KanbanSutunu(durum, renk, Duzenler, hizliEkle: Duzenler && !Benim);
            sutun.HizliEklendi += async baslik => await HizliEkleAsync(durum, baslik);
            sutun.EkleIstendi += () => (FindForm() as AnaForm)?.YeniGorevAc(ProjeId, durum.Id);
            sutun.Birakildi += async (gorevId, sira) => await TasiAsync(gorevId, durum, sira);
            _sutunlar.Add(sutun);
            _pano.Controls.Add(sutun);
        }
        SutunlariYerlestir();
    }

    /// <summary>Filtreleri uygulayıp kartları sütunlara dağıtır.</summary>
    private void KartlariDiz()
    {
        var aranan = _txtAra.Text.Trim();
        var ben = _oturum.KullaniciId;
        var gorunen = _kartlar.Where(k =>
            (aranan.Length == 0 || k.Gorev.Baslik.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)
                || k.Gorev.ProjeAdi.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)
                || (k.Gorev.AtananAdi?.Contains(aranan, StringComparison.CurrentCultureIgnoreCase) ?? false)
                || k.Etiketler.Any(e => e.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)))
            && (!_cipBenim.Secili || k.Gorev.AtananId == ben)
            && (_projeFiltresi.Count == 0 || _projeFiltresi.Contains(k.Gorev.ProjeId))
            && (_oncelikFiltresi.Count == 0 || _oncelikFiltresi.Contains(k.Gorev.Oncelik))
            && (!_sadeceGeciken || k.Gorev.GeciktiMi)).ToList();

        var filtreSayisi = _oncelikFiltresi.Count + _projeFiltresi.Count + (_sadeceGeciken ? 1 : 0);
        _cipFiltre.Metin = filtreSayisi == 0 ? "Filtrele  ▾" : $"Filtrele ({filtreSayisi})  ▾";
        _cipFiltre.Secili = filtreSayisi > 0;
        var filtreVar = filtreSayisi > 0 || _cipBenim.Secili || aranan.Length > 0;

        _gantt.Ayarla(gorunen.Select(k => k.Gorev), _taslar, _durumlar, Duzenler);
        foreach (var sutun in _sutunlar)
        {
            var hepsi = _kartlar.Count(k => SutunId(k.Gorev) == sutun.Durum.Id);
            var kartlar = gorunen.Where(k => SutunId(k.Gorev) == sutun.Durum.Id).Select(KartOlustur).ToList();
            sutun.KartlariAyarla(kartlar, hepsi, filtreVar);
        }
    }

    private KanbanKarti KartOlustur(KanbanGorevDto k)
    {
        var kart = new KanbanKarti(k, projeGoster: Benim) { Secili = k.Gorev.Id == _seciliId };
        kart.Acildi += () => GorevAc(k.Gorev.Id);
        kart.Secildi += () =>
        {
            _seciliId = k.Gorev.Id;
            foreach (var s in _sutunlar) s.SeciliyiGoster(_seciliId);
        };
        kart.SagTiklandi += konum => SagTikMenusu(k, kart, konum);
        return kart;
    }

    /// <summary>Sürüklemede sütundaki yeri bulmak için: filtre uygulanmamış sıralı Id listesi.</summary>
    private List<int> SutundakiIdler(int durumId, int haric) =>
        _kartlar.Where(k => SutunId(k.Gorev) == durumId && k.Gorev.Id != haric).Select(k => k.Gorev.Id).ToList();

    // ---------- Zaman çizelgesi ----------

    private void GanttKur()
    {
        _gantt.GorevAcildi += GorevAc;
        _gantt.GorevSagTiklandi += (g, konum) =>
        {
            if (_kartlar.FirstOrDefault(k => k.Gorev.Id == g.Id) is { } k) SagTikMenusu(k, _gantt, konum);
        };
        _gantt.TarihDegisti += async (g, bas, bit) =>
        {
            var eskiBas = g.BaslangicTarihi;
            var eskiBit = g.BitisTarihi;
            var aralik = bas == bit ? bas?.ToString("d MMMM", Tr) : $"{bas?.ToString("d MMM", Tr)} – {bit?.ToString("d MMM", Tr)}";
            await AlanAsync(() => _detay.TarihleriAyarlaAsync(g.Id, bas, bit), $"\"{g.Baslik}\": {aralik}",
                () => _detay.TarihleriAyarlaAsync(g.Id, eskiBas, eskiBit));
        };
        _gantt.KilometretasiIstendi += async tarih =>
        {
            var ad = XtraInputBox.Show(Pencere, $"{tarih.ToString("d MMMM yyyy", Tr)} için kilometre taşının adı:", "Kilometre taşı ekle", "");
            if (string.IsNullOrWhiteSpace(ad)) return;
            await Islem(async () =>
            {
                var id = await _detay.KilometretasiEkleAsync(ProjeId, ad, tarih);
                return ($"\"{ad.Trim()}\" kilometre taşı eklendi.", () => _detay.KilometretasiSilAsync(id));
            });
        };
        _gantt.KilometretasiSagTiklandi += (t, konum) =>
        {
            if (Benim) return; // Görevlerim'de kilometre taşları yalnızca gösterilir
            var menu = new ContextMenuStrip { Font = Marka.Yazi(10f) };
            menu.Items.Add(new ToolStripLabel($"{t.Ad} · {t.Tarih.ToString("d MMMM", Tr)}") { ForeColor = Marka.SoluMetin });
            menu.Items.Add(new ToolStripSeparator());
            var sil = new ToolStripMenuItem("Kilometre taşını sil", null, async (_, _) =>
                await Islem(async () =>
                {
                    await _detay.KilometretasiSilAsync(t.Id);
                    return ($"\"{t.Ad}\" silindi.", async () => { await _detay.KilometretasiEkleAsync(ProjeId, t.Ad, t.Tarih); });
                })) { ForeColor = Marka.Bordo, Enabled = Duzenler };
            menu.Items.Add(sil);
            menu.Show(_gantt, konum);
        };
    }

    // ---------- İşlemler ----------

    private void GorevAc(int gorevId) =>
        GorevDetayFormu.Ac(this, _servisler, gorevId, Yenile);

    private void ProjeAyarlari()
    {
        using var f = new ProjeFormu(_projeler, ProjeId);
        if (f.ShowDialog(Pencere) != DialogResult.OK) return;
        _uyeler = [];
        _durumlar = [];
        Yenile();
    }

    private async Task HizliEkleAsync(DurumDto durum, string baslik)
    {
        await Islem(async () =>
        {
            var id = await _gorevler.KaydetAsync(new GorevKaydetDto { ProjeId = ProjeId, Baslik = baslik, DurumId = durum.Id });
            await _detay.TasiAsync(id, durum.Id);
            _seciliId = id;
            return ($"\"{baslik}\" eklendi.", () => _gorevler.SilAsync(id));
        });
    }

    /// <summary>Sürükle bırak ya da "Durumu değiştir": görünen sıradaki yeri sütunun gerçek sırasına çevirip taşır.</summary>
    private async Task TasiAsync(int gorevId, DurumDto hedef, int? gorunenSira)
    {
        var kart = _kartlar.FirstOrDefault(k => k.Gorev.Id == gorevId);
        if (kart is null) return;
        if (Benim)
        {
            // Görevlerim'de sıra projeye özgü olduğu için yalnızca durum değişir, görev sütunun altına gider
            var gercek = GercekDurum(kart.Gorev, hedef);
            if (gercek is null || gercek.Id == kart.Gorev.DurumId) return;
            var onceki = kart.Gorev.DurumId;
            await Islem(async () =>
            {
                await _detay.TasiAsync(gorevId, gercek.Id);
                _seciliId = gorevId;
                return ($"\"{kart.Gorev.Baslik}\" → {gercek.Ad}", onceki is { } od ? () => _detay.TasiAsync(gorevId, od) : null);
            });
            return;
        }
        var eskiDurum = kart.Gorev.DurumId;
        var eskiSira = SutundakiIdler(eskiDurum ?? 0, -1).IndexOf(gorevId);

        var hedefIdler = SutundakiIdler(hedef.Id, gorevId);
        int? sira = null;
        var gorunenler = _sutunlar.First(s => s.Durum.Id == hedef.Id).GorunenIdler.Where(i => i != gorevId).ToList();
        if (gorunenSira is { } gs && gs < gorunenler.Count) sira = hedefIdler.IndexOf(gorunenler[gs]);
        else if (gorunenler.Count > 0) sira = hedefIdler.IndexOf(gorunenler[^1]) + 1;

        if (eskiDurum == hedef.Id && (sira ?? hedefIdler.Count) == eskiSira) return;

        await Islem(async () =>
        {
            await _detay.TasiAsync(gorevId, hedef.Id, sira);
            _seciliId = gorevId;
            var mesaj = eskiDurum == hedef.Id ? "Sıra değişti." : $"\"{kart.Gorev.Baslik}\" → {hedef.Ad}";
            return (mesaj, eskiDurum is { } ed ? () => _detay.TasiAsync(gorevId, ed, eskiSira) : null);
        });
    }

    private async Task KopyalaAsync(KanbanGorevDto k) =>
        await Islem(async () =>
        {
            var id = await _detay.KopyalaAsync(k.Gorev.Id);
            _seciliId = id;
            return ($"\"{k.Gorev.Baslik}\" kopyalandı.", () => _gorevler.SilAsync(id));
        });

    private async Task SilAsync(KanbanGorevDto k) =>
        await Islem(async () =>
        {
            await _gorevler.SilAsync(k.Gorev.Id);
            _seciliId = null;
            return ($"\"{k.Gorev.Baslik}\" silindi.", () => _detay.GeriYukleAsync(k.Gorev.Id));
        });

    private async Task AlanAsync(Func<Task> islem, string mesaj, Func<Task> geriAl) =>
        await Islem(async () => { await islem(); return (mesaj, geriAl); });

    /// <summary>
    /// Bir işlemi yapar, panoyu yeniler ve "Geri al"lı bildirim gösterir.
    /// İşlem (bildirim metni, geri alma işlemi) döner; geri alma da Ctrl+Z ile yapılabilir.
    /// </summary>
    private async Task Islem(Func<Task<(string Mesaj, Func<Task>? GeriAl)>> islem)
    {
        try
        {
            var (mesaj, geriAl) = await islem();
            await YukleAsync();
            _geriAl = geriAl;
            Bildirim.Goster(Pencere, mesaj, geriAl is null ? null : () => _ = GeriAlAsync());
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
            await YukleAsync();
        }
    }

    private async Task GeriAlAsync()
    {
        var geriAl = _geriAl;
        _geriAl = null;
        if (geriAl is null) return;
        try
        {
            await geriAl();
            await YukleAsync();
            Bildirim.Goster(Pencere, "Geri alındı.");
        }
        catch (Exception ex)
        {
            Program.HataGoster(ex);
        }
    }

    private void SagTikMenusu(KanbanGorevDto k, Control kart, Point konum)
    {
        var g = k.Gorev;
        var menu = new ContextMenuStrip { Font = Marka.Yazi(10f) };
        menu.Items.Add(new ToolStripMenuItem("Aç", null, (_, _) => GorevAc(g.Id)) { ShortcutKeyDisplayString = "Enter" });
        if (Benim)
            menu.Items.Add(new ToolStripMenuItem($"Projeye git: {g.ProjeAdi}", null, (_, _) => (FindForm() as AnaForm)?.ProjeAc(g.ProjeId)));
        menu.Items.Add(new ToolStripSeparator());

        var durum = new ToolStripMenuItem("Durumu değiştir");
        var durumlar = Benim && _projeDurumlari.TryGetValue(g.ProjeId, out var pd) ? pd : _durumlar;
        foreach (var d in durumlar)
            durum.DropDownItems.Add(new ToolStripMenuItem(d.Ad, null, async (_, _) => await TasiAsync(g.Id, d, null)) { Checked = d.Id == g.DurumId });

        var kisi = new ToolStripMenuItem("Kişi ata");
        kisi.DropDownItems.Add(new ToolStripMenuItem("Bana ata", null, async (_, _) => await Ata(_oturum.KullaniciId, "sana")) { Enabled = g.AtananId != _oturum.KullaniciId });
        kisi.DropDownItems.Add(new ToolStripSeparator());
        var uyeler = Benim ? _projeUyeleri.GetValueOrDefault(g.ProjeId) ?? [] : _uyeler;
        foreach (var u in uyeler)
            kisi.DropDownItems.Add(new ToolStripMenuItem(u.AdSoyad, null, async (_, _) => await Ata(u.KullaniciId, u.AdSoyad)) { Checked = u.KullaniciId == g.AtananId });
        kisi.DropDownItems.Add(new ToolStripSeparator());
        kisi.DropDownItems.Add(new ToolStripMenuItem("Atamayı kaldır", null, async (_, _) => await Ata(null, null)) { Enabled = g.AtananId is not null });

        var oncelik = new ToolStripMenuItem("Önceliği değiştir");
        foreach (var o in Enum.GetValues<Oncelik>().Reverse())
            oncelik.DropDownItems.Add(new ToolStripMenuItem(Metinler.Oncelik(o), null, async (_, _) =>
                await AlanAsync(() => _detay.OncelikAyarlaAsync(g.Id, o), $"Öncelik: {Metinler.Oncelik(o)}", () => _detay.OncelikAyarlaAsync(g.Id, g.Oncelik)))
            { Checked = o == g.Oncelik });

        var tarih = new ToolStripMenuItem("Son tarihi değiştir");
        void TarihEkle(string metin, DateTime? t) =>
            tarih.DropDownItems.Add(new ToolStripMenuItem(metin, null, async (_, _) =>
                await AlanAsync(() => _detay.SonTarihAyarlaAsync(g.Id, t), t is { } x ? $"Son tarih: {x.ToString("d MMMM", Tr)}" : "Son tarih kaldırıldı.",
                    () => _detay.SonTarihAyarlaAsync(g.Id, g.BitisTarihi))));
        TarihEkle("Bugün", DateTime.Today);
        TarihEkle("Yarın", DateTime.Today.AddDays(1));
        TarihEkle("Bu hafta sonu (Cuma)", BuCuma());
        TarihEkle("Gelecek hafta", DateTime.Today.AddDays(7));
        tarih.DropDownItems.Add(new ToolStripMenuItem("Tarih seç...", null, async (_, _) =>
        {
            if (TarihSec(g.BitisTarihi) is { } secilen)
                await AlanAsync(() => _detay.SonTarihAyarlaAsync(g.Id, secilen), $"Son tarih: {secilen.ToString("d MMMM", Tr)}", () => _detay.SonTarihAyarlaAsync(g.Id, g.BitisTarihi));
        }));
        if (g.BitisTarihi is not null)
        {
            tarih.DropDownItems.Add(new ToolStripSeparator());
            TarihEkle("Tarihi kaldır", null);
        }

        menu.Items.AddRange([durum, kisi, oncelik, tarih, new ToolStripSeparator()]);
        menu.Items.Add(new ToolStripMenuItem("Kopyasını oluştur", null, async (_, _) => await KopyalaAsync(k)) { ShortcutKeyDisplayString = "Ctrl+D" });
        var sil = new ToolStripMenuItem("Sil", null, async (_, _) => await SilAsync(k)) { ShortcutKeyDisplayString = "Del", ForeColor = Marka.Bordo };
        menu.Items.Add(sil);
        foreach (ToolStripItem i in menu.Items)
            if (i is ToolStripMenuItem mi && mi.Text != "Aç") mi.Enabled = Duzenler;
        menu.Show(kart, konum);

        Task Ata(int? kullaniciId, string? ad) =>
            AlanAsync(() => _detay.AtaAsync(g.Id, kullaniciId), ad is null ? "Atama kaldırıldı." : $"\"{g.Baslik}\" {(ad == "sana" ? "sana" : ad + " kişisine")} atandı.",
                () => _detay.AtaAsync(g.Id, g.AtananId));
    }

    private static DateTime BuCuma()
    {
        var gun = ((int)DayOfWeek.Friday - (int)DateTime.Today.DayOfWeek + 7) % 7;
        return DateTime.Today.AddDays(gun);
    }

    private DateTime? TarihSec(DateTime? mevcut)
    {
        using var f = new XtraForm
        {
            Text = "Son tarih", ClientSize = new Size(260, 250), FormBorderStyle = FormBorderStyle.FixedToolWindow,
            StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false,
        };
        var takvim = new DevExpress.XtraEditors.Controls.CalendarControl { Dock = DockStyle.Fill, DateTime = mevcut ?? DateTime.Today };
        takvim.DoubleClick += (_, _) => f.DialogResult = DialogResult.OK;
        var tamam = Dugme.Birincil("Seç", 100, 32);
        tamam.Dock = DockStyle.Bottom;
        tamam.Click += (_, _) => f.DialogResult = DialogResult.OK;
        f.Controls.AddRange([takvim, tamam]);
        return f.ShowDialog(Pencere) == DialogResult.OK ? takvim.DateTime.Date : null;
    }

    private void FiltreMenusu()
    {
        var menu = new ContextMenuStrip { Font = Marka.Yazi(10f) };
        if (Benim)
        {
            menu.Items.Add(new ToolStripLabel("Proje") { ForeColor = Marka.SoluMetin });
            foreach (var p in _kartlar.Select(k => (k.Gorev.ProjeId, k.Gorev.ProjeAdi)).Distinct().OrderBy(p => p.ProjeAdi))
                menu.Items.Add(new ToolStripMenuItem(p.ProjeAdi, null, (_, _) =>
                {
                    if (!_projeFiltresi.Remove(p.ProjeId)) _projeFiltresi.Add(p.ProjeId);
                    KartlariDiz();
                }) { Checked = _projeFiltresi.Contains(p.ProjeId) });
            menu.Items.Add(new ToolStripSeparator());
        }
        menu.Items.Add(new ToolStripLabel("Öncelik") { ForeColor = Marka.SoluMetin });
        foreach (var o in Enum.GetValues<Oncelik>().Reverse())
            menu.Items.Add(new ToolStripMenuItem(Metinler.Oncelik(o), null, (_, _) =>
            {
                if (!_oncelikFiltresi.Remove(o)) _oncelikFiltresi.Add(o);
                KartlariDiz();
            }) { Checked = _oncelikFiltresi.Contains(o) });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Sadece gecikenler", null, (_, _) => { _sadeceGeciken = !_sadeceGeciken; KartlariDiz(); }) { Checked = _sadeceGeciken });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Filtreleri temizle", null, (_, _) =>
        {
            _oncelikFiltresi.Clear();
            _projeFiltresi.Clear();
            _sadeceGeciken = false;
            _cipBenim.Secili = false;
            _txtAra.Text = "";
            KartlariDiz();
        });
        menu.Show(_cipFiltre, new Point(0, _cipFiltre.Height + 4));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var yaziyor = ActiveControl is TextBoxBase || ActiveControl is BaseEdit || ActiveControl?.GetType().Name == "TextBoxMaskBox";
        var secili = _kartlar.FirstOrDefault(k => k.Gorev.Id == _seciliId);
        switch (keyData)
        {
            case Keys.Control | Keys.Z when !yaziyor:
                _ = GeriAlAsync();
                return true;
            case Keys.Delete when !yaziyor && secili is not null && Duzenler:
                _ = SilAsync(secili);
                return true;
            case Keys.Control | Keys.D when !yaziyor && secili is not null && Duzenler:
                _ = KopyalaAsync(secili);
                return true;
            case Keys.Enter when !yaziyor && secili is not null:
                GorevAc(secili.Gorev.Id);
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}

/// <summary>Kanban sütunu: başlık (renkli nokta, ad, sayı), kart listesi ve altta hızlı görev ekleme.</summary>
internal sealed class KanbanSutunu : Control
{
    private int KartGenisligi => Math.Max(180, Width - 32);

    private readonly Color _renk;
    private readonly bool _duzenler;
    private readonly bool _hizliEkle;
    private readonly SutunListesi _liste = new();
    private readonly TextEdit _txtEkle = new();
    private readonly Panel _yerTutucu = new() { Height = 4, Width = 200, BackColor = Marka.Yesil, Margin = new Padding(8, 0, 0, 6) };
    private Rectangle _ekleAlani;
    private bool _ekleUzerinde;
    private int _toplam;

    public DurumDto Durum { get; }
    public IEnumerable<int> GorunenIdler => _liste.Controls.OfType<KanbanKarti>().Select(k => k.Gorev.Gorev.Id);

    public event Action<string>? HizliEklendi;
    /// <summary>"＋ Görev ekle"ye tıklandı; dinleyen varsa satır içi kutu yerine yeni görev penceresi açılır.</summary>
    public event Action? EkleIstendi;
    /// <summary>(görev Id, görünen listede bırakıldığı sıra; null = en alt)</summary>
    public event Action<int, int?>? Birakildi;

    public KanbanSutunu(DurumDto durum, Color renk, bool duzenler, bool hizliEkle)
    {
        Durum = durum;
        _renk = renk;
        _duzenler = duzenler;
        _hizliEkle = hizliEkle;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Marka.Zemin;

        _liste.AllowDrop = duzenler;
        _liste.DragOver += (_, e) => SurukleUzerinde(e);
        _liste.DragLeave += (_, _) => YerTutucuyuKaldir();
        _liste.DragDrop += (_, e) => Birak(e);

        _txtEkle.Visible = false;
        _txtEkle.Properties.AutoHeight = false;
        _txtEkle.Properties.NullValuePrompt = "Görev adı yaz, Enter'a bas";
        _txtEkle.Properties.NullValuePromptShowForEmptyValue = true;
        _txtEkle.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                var metin = _txtEkle.Text.Trim();
                _txtEkle.Text = "";
                if (metin.Length > 0) HizliEklendi?.Invoke(metin);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                HizliEkleKapat();
            }
        };
        _txtEkle.Leave += (_, _) => { if (_txtEkle.Text.Trim().Length == 0) HizliEkleKapat(); };

        Controls.AddRange([_liste, _txtEkle]);
    }

    public void KartlariAyarla(IReadOnlyList<KanbanKarti> kartlar, int toplam, bool filtreVar)
    {
        _toplam = toplam;
        _liste.BosMetin = filtreVar && toplam > 0 ? "Filtreye uyan görev yok."
            : _hizliEkle ? "Görev yok. Kartları buraya sürükleyebilir ya da aşağıdan ekleyebilirsin."
            : _duzenler ? "Görev yok. Kartları buraya sürükleyebilirsin." : "Görev yok.";
        _liste.SuspendLayout();
        foreach (Control c in _liste.Controls.Cast<Control>().ToList())
        {
            _liste.Controls.Remove(c);
            if (c != _yerTutucu) c.Dispose();
        }
        foreach (var k in kartlar)
        {
            k.Width = KartGenisligi;
            k.Margin = new Padding(8, 0, 0, 8);
            k.AllowDrop = _duzenler;
            k.SurukleBaslat = _duzenler;
            k.DragOver += (_, e) => SurukleUzerinde(e);
            k.DragDrop += (_, e) => Birak(e);
            _liste.Controls.Add(k);
        }
        _liste.ResumeLayout();
        _liste.Invalidate();
        Invalidate();
    }

    public void SeciliyiGoster(int? id)
    {
        foreach (var k in _liste.Controls.OfType<KanbanKarti>())
        {
            k.Secili = k.Gorev.Gorev.Id == id;
            k.Invalidate();
        }
    }

    public void HizliEkleAc()
    {
        if (!_hizliEkle) return;
        _txtEkle.Visible = true;
        OnLayout(new LayoutEventArgs(this, null));
        _txtEkle.Focus();
        Invalidate();
    }

    private void HizliEkleKapat()
    {
        _txtEkle.Text = "";
        _txtEkle.Visible = false;
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        const int ust = 48;
        var alt = _hizliEkle ? 48 : 8;
        _liste.SetBounds(0, ust, Width, Math.Max(40, Height - ust - alt));
        foreach (Control c in _liste.Controls) c.Width = KartGenisligi;
        _yerTutucu.Width = KartGenisligi;
        _ekleAlani = new Rectangle(8, Height - alt + 6, KartGenisligi, 36);
        _txtEkle.Bounds = _ekleAlani;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Cizim.YuvarlakDoldur(g, new RectangleF(0, 0, Width - 1, Height - 1), 10, Marka.BarZemin);

        using (var b = new SolidBrush(_renk)) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.FillEllipse(b, 16, 20, 10, 10); }
        using var kalin = Marka.Kalin(10.5f);
        TextRenderer.DrawText(g, Durum.Ad, kalin, new Point(34, 14), Marka.Metin);
        var adW = TextRenderer.MeasureText(g, Durum.Ad, kalin).Width;
        using var kucuk = Marka.Kalin(8.5f);
        Cizim.Etiket(g, _toplam.ToString(), kucuk, new Point(34 + adW + 4, 15), Marka.KremAcik, Marka.SoluMetin);

        if (_hizliEkle && !_txtEkle.Visible)
        {
            if (_ekleUzerinde) Cizim.YuvarlakDoldur(g, _ekleAlani, 6, Marka.Kenar);
            using var yazi = Marka.Yazi(10f);
            TextRenderer.DrawText(g, "＋  Görev ekle", yazi, new Rectangle(_ekleAlani.X + 10, _ekleAlani.Y, _ekleAlani.Width, _ekleAlani.Height),
                Marka.SoluMetin, TextFormatFlags.VerticalCenter);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var uzerinde = _hizliEkle && _ekleAlani.Contains(e.Location);
        Cursor = uzerinde ? Cursors.Hand : Cursors.Default;
        if (uzerinde != _ekleUzerinde) { _ekleUzerinde = uzerinde; Invalidate(_ekleAlani); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_ekleUzerinde) { _ekleUzerinde = false; Invalidate(_ekleAlani); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (!_hizliEkle || !_ekleAlani.Contains(e.Location)) return;
        if (EkleIstendi is not null) EkleIstendi();
        else HizliEkleAc();
    }

    // ---------- Sürükle bırak ----------

    private void SurukleUzerinde(DragEventArgs e)
    {
        if (e.Data?.GetData(typeof(KanbanKarti)) is not KanbanKarti) { e.Effect = DragDropEffects.None; return; }
        e.Effect = DragDropEffects.Move;
        var sira = BirakmaSirasi(new Point(e.X, e.Y));
        var simdiki = _liste.Controls.GetChildIndex(_yerTutucu, false);
        if (simdiki == -1) { _liste.Controls.Add(_yerTutucu); simdiki = _liste.Controls.Count - 1; }
        if (simdiki != sira) _liste.Controls.SetChildIndex(_yerTutucu, Math.Min(sira, _liste.Controls.Count - 1));
    }

    /// <summary>Fare konumuna göre görünen kartlar arasındaki sıra (yer tutucu sayılmaz).</summary>
    private int BirakmaSirasi(Point ekran)
    {
        var p = _liste.PointToClient(ekran);
        var sira = 0;
        foreach (var k in _liste.Controls.OfType<KanbanKarti>())
        {
            if (p.Y < k.Top + k.Height / 2) return sira;
            sira++;
        }
        return sira;
    }

    private void YerTutucuyuKaldir()
    {
        if (_liste.Controls.Contains(_yerTutucu)) _liste.Controls.Remove(_yerTutucu);
    }

    private void Birak(DragEventArgs e)
    {
        var sira = BirakmaSirasi(new Point(e.X, e.Y));
        YerTutucuyuKaldir();
        if (e.Data?.GetData(typeof(KanbanKarti)) is not KanbanKarti kart) return;
        var kartlar = _liste.Controls.OfType<KanbanKarti>().ToList();
        int? hedef = sira >= kartlar.Count ? null : sira;
        // Aynı sütunda kendi yerinin altına bırakılırsa kendisi sayılmaz
        var eski = kartlar.IndexOf(kart);
        if (eski >= 0 && hedef is { } h && h > eski) hedef = h - 1;
        BeginInvoke(() => Birakildi?.Invoke(kart.Gorev.Gorev.Id, hedef));
    }

    /// <summary>Kart listesi; boşken ortasına yönlendirici bir cümle çizer.</summary>
    private sealed class SutunListesi : FlowLayoutPanel
    {
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string BosMetin { get; set; } = "";

        public SutunListesi()
        {
            FlowDirection = FlowDirection.TopDown;
            WrapContents = false;
            AutoScroll = true;
            BackColor = Marka.BarZemin;
            DoubleBuffered = true;
            Padding = new Padding(0, 0, 0, 4);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Controls.OfType<KanbanKarti>().Any()) return;
            using var f = Marka.Yazi(9.5f);
            var r = new Rectangle(20, 12, Width - 40, 80);
            TextRenderer.DrawText(e.Graphics, BosMetin, f, r, Marka.SoluMetin, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
        }
    }
}

/// <summary>Kanban kartı: öncelik ve etiketler, başlık, son tarih, alt görev ve yorum sayısı, atanan kişi.</summary>
internal sealed class KanbanKarti : Control
{
    private Point _basilan;
    private bool _surukleniyor;
    private bool _uzerinde;

    public KanbanGorevDto Gorev { get; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Secili { get; set; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool SurukleBaslat { get; set; }

    public event Action? Acildi;
    public event Action? Secildi;
    public event Action<Point>? SagTiklandi;

    private readonly bool _projeGoster;

    public KanbanKarti(KanbanGorevDto gorev, bool projeGoster = false)
    {
        Gorev = gorev;
        _projeGoster = projeGoster;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Marka.BarZemin;
        Cursor = Cursors.Hand;
        Width = 258;
        Height = Yukseklik(258);
    }

    private bool UstSatirVar => Gorev.Gorev.Oncelik is Oncelik.Yuksek or Oncelik.Acil || Gorev.Etiketler.Count > 0;

    private int BaslikYuksekligi(int w)
    {
        using var f = Marka.Kalin(10.5f);
        var h = TextRenderer.MeasureText(Gorev.Gorev.Baslik, f, new Size(w - 28, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
        return Math.Min(h, 3 * f.Height);
    }

    private int Yukseklik(int w) => 14 + (_projeGoster ? 24 : 0) + (UstSatirVar ? 30 : 0) + BaslikYuksekligi(w) + 14 + 26 + 12;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        var h = Yukseklik(Width);
        if (Height != h) Height = h;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        var o = Gorev.Gorev;
        var kenar = Secili ? Marka.Yesil : _uzerinde ? Marka.Kiremit : Marka.Kenar;
        Cizim.YuvarlakDoldur(g, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 8, Marka.KremAcik, kenar);
        if (Secili)
            using (var kalem = new Pen(Marka.Yesil, 2)) using (var yol = Cizim.Yuvarlak(new RectangleF(1, 1, Width - 3, Height - 3), 8)) g.DrawPath(kalem, yol);

        const int x = 14;
        var y = 14;
        using var etiket = Marka.Yazi(8.5f);
        if (_projeGoster)
        {
            // Görevin ait olduğu proje
            using var pSimge = Marka.Simge(8.5f);
            using var pYazi = Marka.Kalin(8.5f);
            TextRenderer.DrawText(g, "\uE8B7", pSimge, new Point(x, y + 1), Marka.Kiremit);
            TextRenderer.DrawText(g, o.ProjeAdi, pYazi, new Rectangle(x + 18, y - 1, Width - 2 * x - 18, 18), Marka.Kiremit,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
            y += 24;
        }
        if (UstSatirVar)
        {
            var ex = x;
            if (o.Oncelik == Oncelik.Acil) ex += Cizim.Etiket(g, "Acil", etiket, new Point(ex, y), Marka.BordoAcik, Marka.Bordo) + 6;
            else if (o.Oncelik == Oncelik.Yuksek) ex += Cizim.Etiket(g, "Yüksek", etiket, new Point(ex, y), Marka.KiremitAcik, Marka.Kiremit) + 6;
            var gosterilen = 0;
            foreach (var et in Gorev.Etiketler)
            {
                var w = TextRenderer.MeasureText(g, et, etiket).Width + 16;
                if (ex + w > Width - 40 && gosterilen > 0)
                {
                    Cizim.Etiket(g, $"+{Gorev.Etiketler.Count - gosterilen}", etiket, new Point(ex, y), Marka.Zemin, Marka.SoluMetin);
                    break;
                }
                ex += Cizim.Etiket(g, et, etiket, new Point(ex, y), Marka.YesilAcik, Marka.Yesil) + 6;
                gosterilen++;
            }
            y += 30;
        }

        using var baslik = Marka.Kalin(10.5f);
        var bh = BaslikYuksekligi(Width);
        TextRenderer.DrawText(g, o.Baslik, baslik, new Rectangle(x, y, Width - 28, bh), o.KapaliMi ? Marka.SoluMetin : Marka.Metin,
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        y += bh + 14;

        // Alt satır: son tarih, alt görev ve yorum sayısı, avatar
        using var kucuk = Marka.Yazi(9f);
        using var simge = Marka.Simge(9f);
        var ax = x;
        var ortaY = y + 13;
        void Bilgi(string glif, string metin, Color renk)
        {
            TextRenderer.DrawText(g, glif, simge, new Point(ax, ortaY - 7), renk);
            ax += 16;
            TextRenderer.DrawText(g, metin, kucuk, new Point(ax, ortaY - 8), renk);
            ax += TextRenderer.MeasureText(g, metin, kucuk).Width + 8;
        }
        if (o.BitisTarihi is { } t)
        {
            var renk = o.GeciktiMi ? Marka.Bordo : !o.KapaliMi && t.Date <= DateTime.Today.AddDays(1) ? Marka.Kiremit : Marka.SoluMetin;
            Bilgi(o.GeciktiMi ? "\uE7BA" : "\uE787", Zaman.Kisa(t), renk);
        }
        if (Gorev.MaddeSayisi > 0)
            Bilgi("", $"{Gorev.TamamlananMadde}/{Gorev.MaddeSayisi}", Gorev.TamamlananMadde == Gorev.MaddeSayisi ? Marka.Yesil : Marka.SoluMetin);
        if (Gorev.YorumSayisi > 0)
            Bilgi("", Gorev.YorumSayisi.ToString(), Marka.SoluMetin);
        if (o.KapaliMi)
            Bilgi("", "Bitti", Marka.Yesil);

        if (o.AtananAdi is { } ad && !_projeGoster)
            Cizim.Avatar(g, new Rectangle(Width - 14 - 26, ortaY - 13, 26, 26), ad);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        Secildi?.Invoke();
        _basilan = e.Location;
        _surukleniyor = false;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button != MouseButtons.Left || !SurukleBaslat || _surukleniyor) return;
        var esik = SystemInformation.DragSize;
        if (Math.Abs(e.X - _basilan.X) < esik.Width && Math.Abs(e.Y - _basilan.Y) < esik.Height) return;
        _surukleniyor = true;
        DoDragDrop(this, DragDropEffects.Move);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right) SagTiklandi?.Invoke(e.Location);
        else if (e.Button == MouseButtons.Left && !_surukleniyor) Acildi?.Invoke();
        _surukleniyor = false;
    }
}

/// <summary>Yuvarlak, açılıp kapanan filtre düğmesi ("Sadece benimkiler", "Filtrele").</summary>
internal sealed class SecimCipi : Control
{
    private string _metin;
    private bool _secili;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Metin { get => _metin; set { _metin = value; Boyutla(); Invalidate(); } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Secili { get => _secili; set { _secili = value; Invalidate(); } }

    public event Action? Tiklandi;

    public SecimCipi(string metin)
    {
        _metin = metin;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Marka.Zemin;
        Cursor = Cursors.Hand;
        Boyutla();
    }

    private void Boyutla()
    {
        using var f = Marka.Kalin(9.5f);
        Size = new Size(TextRenderer.MeasureText(_metin, f).Width + 26, 32);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Cizim.YuvarlakDoldur(g, new RectangleF(0, 0, Width - 1, Height - 1), (Height - 1) / 2f, _secili ? Marka.Yesil : Marka.KremAcik, _secili ? null : Marka.Kenar);
        using var f = Marka.Kalin(9.5f);
        TextRenderer.DrawText(g, _metin, f, ClientRectangle, _secili ? Color.White : Marka.Metin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        Tiklandi?.Invoke();
    }
}
