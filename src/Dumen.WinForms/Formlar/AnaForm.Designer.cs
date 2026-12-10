namespace Dumen.WinForms.Formlar
{
    partial class AnaForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.ribbon = new DevExpress.XtraBars.Ribbon.RibbonControl();
            this.bbiYeniProje = new DevExpress.XtraBars.BarButtonItem();
            this.bbiYenile = new DevExpress.XtraBars.BarButtonItem();
            this.bbiAsistan = new DevExpress.XtraBars.BarButtonItem();
            this.skinGallery = new DevExpress.XtraBars.SkinRibbonGalleryBarItem();
            this.bsiKullanici = new DevExpress.XtraBars.BarStaticItem();
            this.rpGiris = new DevExpress.XtraBars.Ribbon.RibbonPage();
            this.rpgProje = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
            this.rpgGorunum = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
            this.rpgAi = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
            this.rpGorunum = new DevExpress.XtraBars.Ribbon.RibbonPage();
            this.rpgTema = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
            this.statusBar = new DevExpress.XtraBars.Ribbon.RibbonStatusBar();
            this.accordion = new DevExpress.XtraBars.Navigation.AccordionControl();
            this.aceCalismaAlani = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceAnaSayfa = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceProjeler = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceGorevler = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceTakvim = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceZaman = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceRaporlarGrup = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceRaporlar = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceYonetim = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceKullanicilar = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.aceAiAyarlari = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            this.documentManager = new DevExpress.XtraBars.Docking2010.DocumentManager(this.components);
            this.tabbedView = new DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView(this.components);
            this.dockManager = new DevExpress.XtraBars.Docking.DockManager(this.components);
            this.dpAsistan = new DevExpress.XtraBars.Docking.DockPanel();
            this.dpAsistanIcerik = new DevExpress.XtraBars.Docking.ControlContainer();
            this.aiChat = new DevExpress.AIIntegration.WinForms.Chat.AIChatControl();
            ((System.ComponentModel.ISupportInitialize)(this.ribbon)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.accordion)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.documentManager)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dockManager)).BeginInit();
            this.dpAsistan.SuspendLayout();
            this.dpAsistanIcerik.SuspendLayout();
            this.SuspendLayout();
            //
            // ribbon
            //
            this.ribbon.ExpandCollapseItem.Id = 0;
            this.ribbon.Items.AddRange(new DevExpress.XtraBars.BarItem[] {
                this.ribbon.ExpandCollapseItem,
                this.bbiYeniProje,
                this.bbiYenile,
                this.bbiAsistan,
                this.skinGallery,
                this.bsiKullanici});
            this.ribbon.Location = new System.Drawing.Point(0, 0);
            this.ribbon.MaxItemId = 6;
            this.ribbon.Name = "ribbon";
            this.ribbon.Pages.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPage[] {
                this.rpGiris,
                this.rpGorunum});
            this.ribbon.RibbonStyle = DevExpress.XtraBars.Ribbon.RibbonControlStyle.Office2019;
            this.ribbon.ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False;
            this.ribbon.StatusBar = this.statusBar;
            //
            // bbiYeniProje
            //
            this.bbiYeniProje.Caption = "Yeni proje";
            this.bbiYeniProje.Id = 1;
            this.bbiYeniProje.ImageOptions.ImageUri.Uri = "New";
            this.bbiYeniProje.Name = "bbiYeniProje";
            this.bbiYeniProje.ItemClick += new DevExpress.XtraBars.ItemClickEventHandler(this.bbiYeniProje_ItemClick);
            //
            // bbiYenile
            //
            this.bbiYenile.Caption = "Yenile";
            this.bbiYenile.Id = 2;
            this.bbiYenile.ImageOptions.ImageUri.Uri = "Refresh";
            this.bbiYenile.ItemShortcut = new DevExpress.XtraBars.BarShortcut(System.Windows.Forms.Keys.F5);
            this.bbiYenile.Name = "bbiYenile";
            this.bbiYenile.ItemClick += new DevExpress.XtraBars.ItemClickEventHandler(this.bbiYenile_ItemClick);
            //
            // bbiAsistan
            //
            this.bbiAsistan.Caption = "Dümen Asistanı";
            this.bbiAsistan.Id = 3;
            this.bbiAsistan.ImageOptions.ImageUri.Uri = "Comment";
            this.bbiAsistan.ItemShortcut = new DevExpress.XtraBars.BarShortcut((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.K));
            this.bbiAsistan.Name = "bbiAsistan";
            this.bbiAsistan.ItemClick += new DevExpress.XtraBars.ItemClickEventHandler(this.bbiAsistan_ItemClick);
            //
            // skinGallery
            //
            this.skinGallery.Caption = "Tema";
            this.skinGallery.Id = 4;
            this.skinGallery.Name = "skinGallery";
            //
            // bsiKullanici
            //
            this.bsiKullanici.Caption = "Oturum";
            this.bsiKullanici.Id = 5;
            this.bsiKullanici.Name = "bsiKullanici";
            //
            // rpGiris
            //
            this.rpGiris.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
                this.rpgProje,
                this.rpgGorunum,
                this.rpgAi});
            this.rpGiris.Name = "rpGiris";
            this.rpGiris.Text = "Giriş";
            //
            // rpgProje
            //
            this.rpgProje.ItemLinks.Add(this.bbiYeniProje);
            this.rpgProje.Name = "rpgProje";
            this.rpgProje.Text = "Proje";
            //
            // rpgGorunum
            //
            this.rpgGorunum.ItemLinks.Add(this.bbiYenile);
            this.rpgGorunum.Name = "rpgGorunum";
            this.rpgGorunum.Text = "Görünüm";
            //
            // rpgAi
            //
            this.rpgAi.ItemLinks.Add(this.bbiAsistan);
            this.rpgAi.Name = "rpgAi";
            this.rpgAi.Text = "Yapay zeka";
            //
            // rpGorunum
            //
            this.rpGorunum.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
                this.rpgTema});
            this.rpGorunum.Name = "rpGorunum";
            this.rpGorunum.Text = "Görünüm";
            //
            // rpgTema
            //
            this.rpgTema.ItemLinks.Add(this.skinGallery);
            this.rpgTema.Name = "rpgTema";
            this.rpgTema.Text = "Tema";
            //
            // statusBar
            //
            this.statusBar.ItemLinks.Add(this.bsiKullanici);
            this.statusBar.Name = "statusBar";
            this.statusBar.Ribbon = this.ribbon;
            //
            // accordion
            //
            this.accordion.Dock = System.Windows.Forms.DockStyle.Left;
            this.accordion.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] {
                this.aceCalismaAlani,
                this.aceRaporlarGrup,
                this.aceYonetim});
            this.accordion.Name = "accordion";
            this.accordion.ShowFilterControl = DevExpress.XtraBars.Navigation.ShowFilterControl.Always;
            this.accordion.Size = new System.Drawing.Size(240, 600);
            this.accordion.ViewType = DevExpress.XtraBars.Navigation.AccordionControlViewType.HamburgerMenu;
            this.accordion.ElementClick += new DevExpress.XtraBars.Navigation.ElementClickEventHandler(this.accordion_ElementClick);
            //
            // aceCalismaAlani
            //
            this.aceCalismaAlani.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] {
                this.aceAnaSayfa,
                this.aceProjeler,
                this.aceGorevler,
                this.aceTakvim,
                this.aceZaman});
            this.aceCalismaAlani.Expanded = true;
            this.aceCalismaAlani.Name = "aceCalismaAlani";
            this.aceCalismaAlani.Text = "Çalışma alanı";
            //
            // aceAnaSayfa
            //
            this.aceAnaSayfa.Name = "aceAnaSayfa";
            this.aceAnaSayfa.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            this.aceAnaSayfa.Text = "Benim işlerim";
            //
            // aceProjeler
            //
            this.aceProjeler.Name = "aceProjeler";
            this.aceProjeler.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            this.aceProjeler.Text = "Projeler";
            //
            // aceGorevler
            //
            this.aceGorevler.Name = "aceGorevler";
            this.aceGorevler.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            this.aceGorevler.Text = "Görevler";
            //
            // aceTakvim
            //
            this.aceTakvim.Name = "aceTakvim";
            this.aceTakvim.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            this.aceTakvim.Text = "Takvim";
            //
            // aceZaman
            //
            this.aceZaman.Name = "aceZaman";
            this.aceZaman.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            this.aceZaman.Text = "Zaman çizelgesi";
            //
            // aceRaporlarGrup
            //
            this.aceRaporlarGrup.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] {
                this.aceRaporlar});
            this.aceRaporlarGrup.Name = "aceRaporlarGrup";
            this.aceRaporlarGrup.Text = "Raporlar";
            //
            // aceRaporlar
            //
            this.aceRaporlar.Name = "aceRaporlar";
            this.aceRaporlar.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            this.aceRaporlar.Text = "Hazır raporlar";
            //
            // aceYonetim
            //
            this.aceYonetim.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] {
                this.aceKullanicilar,
                this.aceAiAyarlari});
            this.aceYonetim.Name = "aceYonetim";
            this.aceYonetim.Text = "Yönetim";
            //
            // aceKullanicilar
            //
            this.aceKullanicilar.Name = "aceKullanicilar";
            this.aceKullanicilar.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            this.aceKullanicilar.Text = "Kullanıcılar ve roller";
            //
            // aceAiAyarlari
            //
            this.aceAiAyarlari.Name = "aceAiAyarlari";
            this.aceAiAyarlari.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            this.aceAiAyarlari.Text = "AI ayarları";
            //
            // documentManager
            //
            this.documentManager.MdiParent = this;
            this.documentManager.MenuManager = this.ribbon;
            this.documentManager.View = this.tabbedView;
            this.documentManager.ViewCollection.AddRange(new DevExpress.XtraBars.Docking2010.Views.BaseView[] {
                this.tabbedView});
            //
            // dockManager
            //
            this.dockManager.Form = this;
            this.dockManager.MenuManager = this.ribbon;
            this.dockManager.RootPanels.AddRange(new DevExpress.XtraBars.Docking.DockPanel[] {
                this.dpAsistan});
            this.dockManager.TopZIndexControls.AddRange(new string[] {
                "DevExpress.XtraBars.BarDockControl",
                "DevExpress.XtraBars.StandaloneBarDockControl",
                "System.Windows.Forms.MenuStrip",
                "System.Windows.Forms.StatusStrip",
                "System.Windows.Forms.StatusBar",
                "DevExpress.XtraBars.Ribbon.RibbonStatusBar",
                "DevExpress.XtraBars.Ribbon.RibbonControl",
                "DevExpress.XtraBars.Navigation.OfficeNavigationBar",
                "DevExpress.XtraBars.Navigation.TileNavPane",
                "DevExpress.XtraBars.TabFormControl",
                "DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormControl",
                "DevExpress.XtraBars.ToolbarForm.ToolbarFormControl"});
            //
            // dpAsistan
            //
            this.dpAsistan.Controls.Add(this.dpAsistanIcerik);
            this.dpAsistan.Dock = DevExpress.XtraBars.Docking.DockingStyle.Right;
            this.dpAsistan.ID = new System.Guid("6f1b6f3e-5a8e-4d1c-9a51-2a3c9d0e7b11");
            this.dpAsistan.Name = "dpAsistan";
            this.dpAsistan.OriginalSize = new System.Drawing.Size(380, 200);
            this.dpAsistan.Size = new System.Drawing.Size(380, 600);
            this.dpAsistan.Text = "Dümen Asistanı";
            //
            // dpAsistanIcerik
            //
            this.dpAsistanIcerik.Controls.Add(this.aiChat);
            this.dpAsistanIcerik.Name = "dpAsistanIcerik";
            this.dpAsistanIcerik.Size = new System.Drawing.Size(372, 570);
            //
            // aiChat
            //
            this.aiChat.Dock = System.Windows.Forms.DockStyle.Fill;
            this.aiChat.Name = "aiChat";
            this.aiChat.Size = new System.Drawing.Size(372, 570);
            //
            // AnaForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1400, 860);
            this.Controls.Add(this.accordion);
            this.Controls.Add(this.dpAsistan);
            this.Controls.Add(this.statusBar);
            this.Controls.Add(this.ribbon);
            this.IsMdiContainer = true;
            this.Name = "AnaForm";
            this.Ribbon = this.ribbon;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.StatusBar = this.statusBar;
            this.Text = "Dümen";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            ((System.ComponentModel.ISupportInitialize)(this.ribbon)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.accordion)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.documentManager)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dockManager)).EndInit();
            this.dpAsistan.ResumeLayout(false);
            this.dpAsistanIcerik.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private DevExpress.XtraBars.Ribbon.RibbonControl ribbon;
        private DevExpress.XtraBars.BarButtonItem bbiYeniProje;
        private DevExpress.XtraBars.BarButtonItem bbiYenile;
        private DevExpress.XtraBars.BarButtonItem bbiAsistan;
        private DevExpress.XtraBars.SkinRibbonGalleryBarItem skinGallery;
        private DevExpress.XtraBars.BarStaticItem bsiKullanici;
        private DevExpress.XtraBars.Ribbon.RibbonPage rpGiris;
        private DevExpress.XtraBars.Ribbon.RibbonPageGroup rpgProje;
        private DevExpress.XtraBars.Ribbon.RibbonPageGroup rpgGorunum;
        private DevExpress.XtraBars.Ribbon.RibbonPageGroup rpgAi;
        private DevExpress.XtraBars.Ribbon.RibbonPage rpGorunum;
        private DevExpress.XtraBars.Ribbon.RibbonPageGroup rpgTema;
        private DevExpress.XtraBars.Ribbon.RibbonStatusBar statusBar;
        private DevExpress.XtraBars.Navigation.AccordionControl accordion;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceCalismaAlani;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceAnaSayfa;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceProjeler;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceGorevler;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceTakvim;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceZaman;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceRaporlarGrup;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceRaporlar;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceYonetim;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceKullanicilar;
        private DevExpress.XtraBars.Navigation.AccordionControlElement aceAiAyarlari;
        private DevExpress.XtraBars.Docking2010.DocumentManager documentManager;
        private DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView tabbedView;
        private DevExpress.XtraBars.Docking.DockManager dockManager;
        private DevExpress.XtraBars.Docking.DockPanel dpAsistan;
        private DevExpress.XtraBars.Docking.ControlContainer dpAsistanIcerik;
        private DevExpress.AIIntegration.WinForms.Chat.AIChatControl aiChat;
    }
}
