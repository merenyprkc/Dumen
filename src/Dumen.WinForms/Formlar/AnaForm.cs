using DevExpress.AIIntegration.Blazor.Chat.WebView;
using DevExpress.XtraEditors;
using Dumen.AI;
using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain;
using Dumen.WinForms.Arayuz;
using Dumen.WinForms.Moduller;
using Microsoft.Extensions.DependencyInjection;

namespace Dumen.WinForms.Formlar;

/// <summary>
/// Ana kabuk: üstte ince çubuk (arama, Asistan, bildirim, Ayarlar, avatar), solda daraltılabilir menü,
/// ortada tek bir içerik alanı, sağda açılıp kapanan asistan paneli. Menü öğesi seçilince ilgili
/// ekran içerik alanında gösterilir; açılan ekranlar bellekte tutulur.
/// </summary>
public partial class AnaForm : XtraForm
{
    private readonly IServiceProvider _servisler;
    private readonly IOturum _oturum;
    private readonly UstCubuk _ust;
    private readonly GezinmeMenusu _menu = new();
    private readonly Panel _icerik = new() { Dock = DockStyle.Fill, BackColor = Marka.Zemin };
    private readonly Dictionary<string, Control> _ekranlar = [];
    private readonly AramaSonuclari _arama;
    private readonly AsistanDurumPaneli _asistanDurumu = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly AsistanDurumu _durum;

    public AnaForm(IServiceProvider servisler, IOturum oturum)
    {

        IconOptions.Icon = Marka.Simgesi;
        _servisler = servisler;
        _oturum = oturum;
        _durum = servisler.GetRequiredService<AsistanDurumu>();
        InitializeComponent();

        _ust = new UstCubuk(_oturum.AdSoyad ?? "");
        KabuguKur();
        _arama = new AramaSonuclari(_ust.Arama, servisler.GetRequiredService<IProjeServisi>(),
            servisler.GetRequiredService<IGorevServisi>(), AramaSonucuSecildi);

        var aiVar = _oturum.YetkisiVarMi(Yetkiler.AiKullan);
        _ust.BtnAsistan.Visible = aiVar;
        dpAsistan.Visibility = aiVar
            ? DevExpress.XtraBars.Docking.DockVisibility.Visible
            : DevExpress.XtraBars.Docking.DockVisibility.Hidden;
    }

    private void KabuguKur()
    {
        SuspendLayout();
        BackColor = Marka.Zemin;

        _menu.Ekle("pano", "", "Pano");
        _menu.Ekle("projeler", "", "Projeler");
        _menu.Ekle("gorevler", "", "Görevler");
        _menu.Ekle("takvim", "", "Takvim");
        _menu.Ekle("ekip", "", "Ekip");
        _menu.Ekle("raporlar", "", "Raporlar");
        _menu.OgeSecildi += Ac;
        _menu.YeniGorevIstendi += YeniGorev;

        _ust.BtnAsistan.Click += (_, _) => AsistanAcKapat();
        _ust.AyarlarTiklandi += AyarlariAc;
        _ust.ZilTiklandi += BildirimMenusu;
        _ust.AvatarTiklandi += AvatarMenusu;
        _ust.EkipTiklandi += EkipMenusu;
        _ust.EkipAdi = _oturum.EkipAdi ?? "";

        Controls.Add(_icerik);
        Controls.Add(_menu);
        Controls.Add(_ust);
        // Yerleşim sırası açıkça verilir: önce üst çubuk tam genişlikte, sonra sol menü,
        // içerik alanı en önde kalıp geriye kalan boşluğu doldurur (menünün altına girmez)
        _menu.SendToBack();
        _ust.SendToBack();
        _icerik.BringToFront();
        ResumeLayout(true);

        AsistaniTurkcelestir();
        AsistanDurumunuKur();
    }

    /// <summary>
    /// Asistan kullanılamıyorsa (Ollama kapalı, Gemini anahtarı hatalı) sohbet kapanır, yerine nedeni ve "Yeniden bağlan" çıkar.
    /// Ayarlar değişince ya da düğmeye basılınca yeniden denetlenir.
    /// </summary>
    private void AsistanDurumunuKur()
    {
        dpAsistanIcerik.Controls.Add(_asistanDurumu);
        _asistanDurumu.BringToFront();
        _asistanDurumu.YenidenBaglanIstendi += () => _ = _durum.DenetleAsync();
        _asistanDurumu.AyarlarIstendi += AyarlariAc;
        _durum.Degisti += DurumDegisti;
        if (_durum.Son is { } son) AsistanDurumunuGoster(son);
    }

    private void DurumDegisti(AsistanDurumSonucu d)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(() => AsistanDurumunuGoster(d));
        else AsistanDurumunuGoster(d);
    }

    private void AsistanDurumunuGoster(AsistanDurumSonucu d)
    {
        if (IsDisposed) return;
        _asistanDurumu.Goster(d);
        _asistanDurumu.Visible = !d.Hazir;
        aiChat.Visible = aiChat.Enabled = d.Hazir;
    }

    /// <summary>Asistan panelindeki yazılar Türkçe; altta tasarımdaki hızlı öneri düğmeleri.</summary>
    private void AsistaniTurkcelestir()
    {
        aiChat.EmptyStateText = "Merhaba! Projelerin hakkında soru sorabilir ya da \"Yarına rapor görevi ekle\" gibi bir şey isteyebilirsin. Değişiklik yapmadan önce sana sorarım.";
        aiChat.InputBoxNullText = "Bir şey sor ya da iste...";
        aiChat.SetPromptSuggestions([
            new PromptSuggestion("Bu haftaki teslimlerim", "Bu hafta bitmesi gerekenler", "Bu hafta teslim etmem gereken görevleri tarihleriyle listele."),
            new PromptSuggestion("Projeyi özetle", "Durum, ilerleme ve gecikmeler", "Projelerimin durumunu kısaca özetle: ilerleme yüzdeleri ve geciken görevler."),
            new PromptSuggestion("Riskleri bul", "Gecikebilecek işler", "Projelerimde gecikme riski olan görevleri ve nedenlerini söyle."),
            new PromptSuggestion("Görev oluştur", "Ne yapılacağını anlat", "Yeni bir görev eklemek istiyorum."),
        ]);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Acik = this;
        Ac(_acilisEkrani ?? "pano");
        _acilisEkrani = null;
        if (_acilisMesaji is { } mesaj) Bildirim.Goster(this, mesaj, saniye: 10);
        _acilisMesaji = null;
        _ = RozetleriGuncelleAsync();
        if (_ust.BtnAsistan.Visible && _durum.Son?.Hazir != true) _ = _durum.DenetleAsync();
        _istekSayaci.Tick += async (_, _) =>
        {
            _istekSayaci.Stop(); // yavaş bağlantıda sorgular üst üste binmesin
            await YetkileriKontrolEtAsync();
            if (YenidenAc) return;
            await IstekleriKontrolEtAsync();
            if (!IsDisposed) _istekSayaci.Start();
        };
        _istekSayaci.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (Acik == this) Acik = null;
        _durum.Degisti -= DurumDegisti;
        _istekSayaci.Stop();
        _tepsi?.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>Rolüm değiştiyse ya da ekipten çıkarıldıysam yetkileri yeniden okuyup pencereyi yeniden açar.</summary>
    private async Task YetkileriKontrolEtAsync()
    {
        if (!CanFocus) return; // açık bir pencere varken ekip değiştirilmez; kayıtları servisler zaten denetler
        try
        {
            var ekip = _servisler.GetRequiredService<IEkipServisi>();
            if (await ekip.OturumGuncelMiAsync() || IsDisposed || YenidenAc || !CanFocus) return;
            await ekip.OturumuYenileAsync();
            _acilisMesaji = _oturum.EkipId is null ? null : $"Ekipteki yetkilerin değişti. Şu an \"{_oturum.EkipAdi}\" ekibindesin, rolün: {_oturum.RolAdi ?? "yok"}.";
            YenidenAc = true;
            Close();
        }
        catch (Exception ex)
        {
            Serilog.Log.Warning(ex, "Yetkiler kontrol edilemedi");
        }
    }

    // ---------- Katılma isteği bildirimleri ----------

    private readonly System.Windows.Forms.Timer _istekSayaci = new() { Interval = 10_000 };
    private NotifyIcon? _tepsi;
    private IReadOnlyList<IstekBildirimiDto> _istekler = [];
    private int _acilGorev;

    /// <summary>Bildirimi gösterilmiş istekler. Statik: tema ya da ekip değişip pencere yeniden açılınca tekrar bildirilmesin.</summary>
    private static readonly HashSet<(int UyelikId, DateTime Tarih)> _bildirilen = [];

    /// <summary>Onaylayabileceğim ekiplere gelen istekleri okur, rozetleri günceller ve yeni olanları bildirir.</summary>
    private async Task IstekleriKontrolEtAsync()
    {
        try
        {
            var liste = await _servisler.GetRequiredService<IEkipServisi>().OnayimiBekleyenlerAsync();
            if (IsDisposed || Disposing || YenidenAc) return;
            _istekler = liste;
            _menu.RozetAyarla("ekip", liste.Count(i => i.EkipId == _oturum.EkipId));
            _ust.ZilRozeti = _acilGorev + liste.Count;

            var yeni = liste.Where(i => _bildirilen.Add((i.UyelikId, i.Tarih))).ToList();
            if (yeni.Count == 0) return;
            if (AktifEkran is EkipModulu ekip) ekip.Yenile();
            IstekBildir(yeni);
        }
        catch (Exception ex)
        {
            // Bağlantı kesilirse kullanıcıyı rahatsız etme; bir sonraki denemede yeniden bakılır
            Serilog.Log.Warning(ex, "Katılma istekleri kontrol edilemedi");
        }
    }

    private void IstekBildir(IReadOnlyList<IstekBildirimiDto> yeni)
    {
        var ilk = yeni[0];
        var metin = yeni.Count == 1
            ? $"{ilk.AdSoyad}, \"{ilk.EkipAdi}\" ekibine katılmak istiyor."
            : $"{yeni.Count} kişi ekibine katılmak istiyor.";
        // Birden çok istekte önce açık olan ekibinkine gidilir
        var hedef = yeni.FirstOrDefault(i => i.EkipId == _oturum.EkipId)?.EkipId ?? ilk.EkipId;
        Bildirim.Goster(this, metin, () => IstekleriAc(hedef), "İncele", 12);

        if (ActiveForm is not null) return;
        // Pencere arkada ya da simge durumundaysa Windows bildirimi de çıkar
        _tepsi?.Dispose();
        _tepsi = new NotifyIcon { Icon = Marka.Simgesi, Text = "Dümen", Visible = true };
        void OneGel()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Maximized;
            Activate();
            IstekleriAc(hedef);
        }
        _tepsi.BalloonTipClicked += (_, _) => OneGel();
        _tepsi.Click += (_, _) => OneGel();
        _tepsi.ShowBalloonTip(10_000, "Yeni katılma isteği", metin, ToolTipIcon.None);
    }

    /// <summary>İsteğin geldiği ekibin İstekler sekmesini açar; başka bir ekipse önce o ekibe geçer.</summary>
    private async void IstekleriAc(int ekipId)
    {
        if (!CanFocus) return; // açık bir pencere (ör. görev detayı) varken ekran değiştirilmez
        if (ekipId == _oturum.EkipId)
        {
            Ac("istekler");
            return;
        }
        try
        {
            await _servisler.GetRequiredService<IEkipServisi>().EkibeGecAsync(ekipId);
            _acilisEkrani = "istekler";
            YenidenAc = true;
            Close();
        }
        catch (Exception ex) { Program.HataGoster(ex); }
    }

    /// <summary>Zil menüsü: katılma istekleri ile geciken ve bugün biten görevler.</summary>
    private void BildirimMenusu()
    {
        var menu = new ContextMenuStrip { Font = Marka.Yazi(10f), ShowImageMargin = false };
        if (_istekler.Count > 0)
        {
            menu.Items.Add(new ToolStripLabel("KATILMA İSTEKLERİ") { Font = Marka.Kalin(8.5f), ForeColor = Marka.SoluMetin });
            foreach (var i in _istekler)
                menu.Items.Add($"{i.AdSoyad}  →  {i.EkipAdi}", null, (_, _) => IstekleriAc(i.EkipId));
        }
        if (_acilGorev > 0)
        {
            if (menu.Items.Count > 0) menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add($"Geciken ya da bugün biten {_acilGorev} görevin var", null, (_, _) => Ac("gorevler"));
        }
        if (menu.Items.Count == 0) menu.Items.Add(new ToolStripLabel("Yeni bildirim yok") { ForeColor = Marka.SoluMetin });
        var k = _ust.ZilKontrolu;
        menu.Show(k, new Point(k.Width - menu.PreferredSize.Width, k.Height + 6));
    }

    /// <summary>Menüdeki "Görevler" sayısı ve zil rozeti: açık ve geciken görevlerim.</summary>
    public async Task RozetleriGuncelleAsync()
    {
        try
        {
            var gorevler = await _servisler.GetRequiredService<IGorevServisi>().BanaAtananlarAsync();
            _menu.RozetAyarla("gorevler", gorevler.Count);
            _acilGorev = gorevler.Count(g => g.GeciktiMi || g.BitisTarihi?.Date == DateTime.Today);
            _ust.ZilRozeti = _acilGorev + _istekler.Count;
        }
        catch
        {
            // Rozetler yardımcı bilgi; alınamazsa ekran yine çalışır
        }
        await IstekleriKontrolEtAsync();
    }

    /// <summary>Kısayollar: Ctrl+K arama, Ctrl+J asistan, Ctrl+N yeni görev, F5 yenile.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F5:
                if (AktifEkran is IYenilenebilir y) y.Yenile();
                _ = RozetleriGuncelleAsync();
                return true;
            case Keys.Control | Keys.K:
                _ust.Arama.Focus();
                _ust.Arama.SelectAll();
                return true;
            case Keys.Control | Keys.J:
                AsistanAcKapat();
                return true;
            case Keys.Control | Keys.N:
                YeniGorev();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private Control? AktifEkran => _icerik.Controls.Count > 0 ? _icerik.Controls[0] : null;

    /// <summary>Menü anahtarına göre ekranı açar.</summary>
    public void Ac(string anahtar)
    {
        switch (anahtar)
        {
            case "pano": Goster<AnaPanelModulu>(anahtar); break;
            case "projeler": Goster<ProjeListesiModulu>(anahtar); break;
            case "gorevler": Goster(anahtar, () => ActivatorUtilities.CreateInstance<ProjeDetayModulu>(_servisler, 0)); break;
            case "takvim": Goster<TakvimModulu>(anahtar); break;
            case "ekip": Goster<EkipModulu>(anahtar); break;
            case "istekler":
                Goster<EkipModulu>("ekip");
                (AktifEkran as EkipModulu)?.IstekleriGoster();
                break;
            case "raporlar": Goster<RaporlarModulu>(anahtar); break;
        }
    }

    /// <summary>Projenin Kanban panosunu açar. Menüde "Projeler" seçili kalır; aynı anda tek proje panosu tutulur.</summary>
    public void ProjeAc(int projeId)
    {
        var anahtar = "proje:" + projeId;
        foreach (var eski in _ekranlar.Where(x => x.Key.StartsWith("proje:") && x.Key != anahtar).ToList())
        {
            _ekranlar.Remove(eski.Key);
            if (AktifEkran != eski.Value) eski.Value.Dispose();
        }
        Goster(anahtar, () => ActivatorUtilities.CreateInstance<ProjeDetayModulu>(_servisler, projeId));
        _menu.Sec("projeler");
    }

    /// <summary>Görev detayı penceresini açar; kapanınca açık ekranı ve rozetleri yeniler.</summary>
    public void GorevAc(int gorevId) =>
        GorevDetayFormu.Ac(this, _servisler, gorevId, () =>
        {
            if (AktifEkran is IYenilenebilir y) y.Yenile();
            _ = RozetleriGuncelleAsync();
        });

    /// <summary>Eski modüllerin kullandığı ad; ekranı menüdeki karşılığıyla açar.</summary>
    public void ModulAc<T>(string baslik) where T : Control
    {
        var anahtar = typeof(T) == typeof(ProjeListesiModulu) ? "projeler" : "pano";
        Ac(anahtar);
    }

    private void Goster<T>(string anahtar) where T : Control =>
        Goster(anahtar, () => ActivatorUtilities.CreateInstance<T>(_servisler));

    private void Goster(string anahtar, Func<Control> olustur)
    {
        _menu.Sec(anahtar);
        if (!_ekranlar.TryGetValue(anahtar, out var ekran))
        {
            ekran = olustur();
            ekran.Dock = DockStyle.Fill;
            _ekranlar[anahtar] = ekran;
        }
        else if (ekran is IYenilenebilir y)
        {
            y.Yenile(); // geri dönülen ekran güncel veriyi göstersin
        }

        if (AktifEkran == ekran) return;
        _icerik.SuspendLayout();
        _icerik.Controls.Clear();
        _icerik.Controls.Add(ekran);
        _icerik.ResumeLayout();
    }

    /// <summary>Asistanın onay penceresi ve bildirimleri bu pencere üzerinde açılır.</summary>
    internal static AnaForm? Acik { get; private set; }

    /// <summary>Asistan bir değişiklik kaydetti: açık ekran yenilenir, "Geri al" düğmeli bildirim çıkar.</summary>
    internal void AsistanDegistirdi(string metin, Func<Task>? geriAl)
    {
        void Yenile()
        {
            if (AktifEkran is IYenilenebilir y) y.Yenile();
            _ = RozetleriGuncelleAsync();
        }
        Yenile();
        Bildirim.Goster(this, metin, geriAl is null ? null : async () =>
        {
            try { await geriAl(); Yenile(); }
            catch (Exception ex) { Program.HataGoster(ex); }
        }, saniye: 10);
    }

    private void AsistanAcKapat()
    {
        if (!_ust.BtnAsistan.Visible) return;
        dpAsistan.Visibility = dpAsistan.Visibility == DevExpress.XtraBars.Docking.DockVisibility.Visible
            ? DevExpress.XtraBars.Docking.DockVisibility.Hidden
            : DevExpress.XtraBars.Docking.DockVisibility.Visible;
    }

    private void AyarlariAc()
    {
        var tema = Temalar.Gecerli;
        using (var ayarlar = ActivatorUtilities.CreateInstance<AyarlarFormu>(_servisler))
            ayarlar.ShowDialog(this);
        // Sağlayıcı ya da anahtar değişmiş olabilir: asistan yeniden denetlenir
        if (_ust.BtnAsistan.Visible) _ = _durum.DenetleAsync();
        if (Temalar.Gecerli != tema)
        {
            // Ekranlar renkleri kurulurken alır: tema değişince pencere aynı ekranla yeniden açılır
            _acilisEkrani = _menu.Secili;
            YenidenAc = true;
            Close();
        }
    }

    private void AvatarMenusu()
    {
        var menu = new ContextMenuStrip { Font = Marka.Yazi(10f), ShowImageMargin = false };
        menu.Items.Add(new ToolStripLabel(_oturum.AdSoyad) { Font = Marka.Kalin(10f), ForeColor = Marka.Metin });
        menu.Items.Add(new ToolStripLabel($"{_oturum.EkipAdi} · {_oturum.RolAdi}") { Font = Marka.Yazi(9f), ForeColor = Marka.SoluMetin });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Ayarlar", null, (_, _) => AyarlariAc());
        menu.Items.Add("Şifremi değiştir", null, (_, _) =>
        {
            using var f = new SifreDegistirFormu(_servisler.GetRequiredService<IKimlikServisi>());
            f.ShowDialog(this);
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Çıkış yap", null, (_, _) => System.Windows.Forms.Application.Restart());
        menu.Show(_ust.AvatarKontrolu, new Point(_ust.AvatarKontrolu.Width - menu.Width, _ust.AvatarKontrolu.Height + 6));
    }

    /// <summary>Pencere yeniden açılınca gösterilecek menü ekranı (tema değişikliğinden sonra aynı ekrana dönmek için).</summary>
    private static string? _acilisEkrani;

    /// <summary>Pencere yeniden açılınca bir kez gösterilecek bildirim (ör. yetkiler değişti).</summary>
    private static string? _acilisMesaji;

    /// <summary>true ise pencere kapanınca (ör. ekip değişti) ana pencere yeniden açılır.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool YenidenAc { get; private set; }

    /// <summary>Üstteki ekip düğmesinin menüsü: ekiplerim (rolleriyle), bekleyen isteklerim, yeni ekip kur, koda katıl.</summary>
    private async void EkipMenusu()
    {
        var servis = _servisler.GetRequiredService<IEkipServisi>();
        IReadOnlyList<EkipSecenekDto> ekipler;
        IReadOnlyList<BekleyenIstekDto> bekleyenler;
        try
        {
            ekipler = await servis.EkiplerimAsync();
            bekleyenler = await servis.BekleyenIsteklerimAsync();
        }
        catch (Exception ex) { Program.HataGoster(ex); return; }

        var menu = new ContextMenuStrip { Font = Marka.Yazi(10f) };
        menu.Items.Add(new ToolStripLabel("EKİPLERİM") { Font = Marka.Kalin(8.5f), ForeColor = Marka.SoluMetin });
        foreach (var e in ekipler)
        {
            var oge = new ToolStripMenuItem(e.Ad) { Checked = e.Id == _oturum.EkipId, ShortcutKeyDisplayString = e.RolAdi, ShowShortcutKeys = true };
            if (e.Id == _oturum.EkipId) oge.Font = Marka.Kalin(10f);
            else
                oge.Click += async (_, _) =>
                {
                    try
                    {
                        await servis.EkibeGecAsync(e.Id);
                        YenidenAc = true;
                        Close();
                    }
                    catch (Exception ex) { Program.HataGoster(ex); }
                };
            menu.Items.Add(oge);
        }
        if (bekleyenler.Count > 0)
        {
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripLabel("ONAY BEKLEYEN İSTEKLERİM") { Font = Marka.Kalin(8.5f), ForeColor = Marka.SoluMetin });
            foreach (var b in bekleyenler)
            {
                var oge = new ToolStripMenuItem(b.EkipAdi) { ShortcutKeyDisplayString = "bekliyor", ShowShortcutKeys = true, ForeColor = Marka.SoluMetin };
                oge.DropDownItems.Add("İsteği geri çek", null, async (_, _) =>
                {
                    try
                    {
                        await servis.IstegiGeriCekAsync(b.UyelikId);
                        Bildirim.Goster(this, $"\"{b.EkipAdi}\" ekibine gönderdiğin istek geri çekildi.");
                    }
                    catch (Exception ex) { Program.HataGoster(ex); }
                });
                menu.Items.Add(oge);
            }
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("＋  Yeni ekip kur", null, (_, _) => EkipBaslangicAc("kur"));
        menu.Items.Add("Koda katıl...", null, (_, _) => EkipBaslangicAc("katil"));
        var k = _ust.EkipKontrolu;
        menu.Show(k, new Point(0, k.Height + 6));
    }

    private void EkipBaslangicAc(string adim)
    {
        var onceki = _oturum.EkipId;
        using var f = ActivatorUtilities.CreateInstance<EkipBaslangicFormu>(_servisler, false);
        f.Adim = adim;
        if (f.ShowDialog(this) == DialogResult.OK && _oturum.EkipId != onceki)
        {
            YenidenAc = true;
            Close();
        }
    }

    /// <summary>Ekip ekranından "Ekipten ayrıl" sonrası: kalan ekiplerden birine (yoksa başlangıç ekranına) geçilir.</summary>
    public void EkiptenAyrildi()
    {
        YenidenAc = true;
        Close();
    }

    /// <summary>Kısa "Yeni görev" penceresini açar (Ctrl+N ile aynı).</summary>
    /// <param name="projeId">Formda seçili gelecek proje.</param>
    /// <param name="durumId">Görevin ekleneceği sütun (durum).</param>
    public void YeniGorevAc(int? projeId = null, int? durumId = null, DateTime? sonTarih = null) => YeniGorev(projeId, durumId, sonTarih);

    private void YeniGorev() => YeniGorev(null, null);

    private async void YeniGorev(int? projeId, int? durumId, DateTime? sonTarih = null)
    {
        using var f = ActivatorUtilities.CreateInstance<HizliGorevFormu>(_servisler);
        // Bir proje panosundayken (Ctrl+N dahil) o proje seçili gelir
        f.BaslangicProjeId = projeId ?? (AktifEkran is ProjeDetayModulu { ProjeId: > 0 } pano ? pano.ProjeId : null);
        f.DurumId = durumId;
        f.SonTarih = sonTarih;
        if (f.ShowDialog(this) != DialogResult.OK) return;
        var id = f.EklenenId;
        var gorevler = _servisler.GetRequiredService<IGorevServisi>();
        Bildirim.Goster(this, $"\"{f.Baslik}\" görevi eklendi.", async () =>
        {
            try
            {
                await gorevler.SilAsync(id);
                if (AktifEkran is IYenilenebilir y2) y2.Yenile();
                await RozetleriGuncelleAsync();
            }
            catch (Exception ex) { Program.HataGoster(ex); }
        });
        if (AktifEkran is IYenilenebilir y) y.Yenile();
        await RozetleriGuncelleAsync();
    }

    private void AramaSonucuSecildi(object sonuc)
    {
        switch (sonuc)
        {
            case ProjeOzetDto p:
                ProjeAc(p.Id);
                break;
            case GorevOzetDto g:
                GorevAc(g.Id);
                break;
        }
    }
}

