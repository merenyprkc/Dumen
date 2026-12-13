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
            this.pnlUst = new DevExpress.XtraEditors.PanelControl();
            this.lblBaslik = new DevExpress.XtraEditors.LabelControl();
            this.lblKullanici = new DevExpress.XtraEditors.LabelControl();
            this.btnAsistan = new DevExpress.XtraEditors.SimpleButton();
            this.btnAyarlar = new DevExpress.XtraEditors.SimpleButton();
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
            ((System.ComponentModel.ISupportInitialize)(this.pnlUst)).BeginInit();
            this.pnlUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.accordion)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.documentManager)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dockManager)).BeginInit();
            this.dpAsistan.SuspendLayout();
            this.dpAsistanIcerik.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlUst
            //
            this.pnlUst.Controls.Add(this.lblBaslik);
            this.pnlUst.Controls.Add(this.lblKullanici);
            this.pnlUst.Controls.Add(this.btnAsistan);
            this.pnlUst.Controls.Add(this.btnAyarlar);
            this.pnlUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlUst.Location = new System.Drawing.Point(0, 0);
            this.pnlUst.Name = "pnlUst";
            this.pnlUst.Size = new System.Drawing.Size(1400, 44);
            this.pnlUst.TabIndex = 0;
            //
            // lblBaslik
            //
            this.lblBaslik.Appearance.Font = new System.Drawing.Font("Segoe UI Semibold", 13F);
            this.lblBaslik.Appearance.Options.UseFont = true;
            this.lblBaslik.Location = new System.Drawing.Point(14, 9);
            this.lblBaslik.Name = "lblBaslik";
            this.lblBaslik.Text = "Dümen";
            //
            // lblKullanici
            //
            this.lblKullanici.Appearance.ForeColor = System.Drawing.Color.Gray;
            this.lblKullanici.Appearance.Options.UseForeColor = true;
            this.lblKullanici.Location = new System.Drawing.Point(92, 15);
            this.lblKullanici.Name = "lblKullanici";
            this.lblKullanici.Text = "Kullanıcı";
            //
            // btnAsistan
            //
            this.btnAsistan.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAsistan.Location = new System.Drawing.Point(1250, 7);
            this.btnAsistan.Name = "btnAsistan";
            this.btnAsistan.Size = new System.Drawing.Size(96, 30);
            this.btnAsistan.TabIndex = 1;
            this.btnAsistan.Text = "Asistan";
            this.btnAsistan.ToolTip = "Yapay zeka asistanını aç/kapat (Ctrl+K)";
            this.btnAsistan.Click += new System.EventHandler(this.btnAsistan_Click);
            //
            // btnAyarlar
            //
            this.btnAyarlar.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAyarlar.Appearance.Font = new System.Drawing.Font("Segoe UI Symbol", 13F);
            this.btnAyarlar.Appearance.Options.UseFont = true;
            this.btnAyarlar.Location = new System.Drawing.Point(1354, 7);
            this.btnAyarlar.Name = "btnAyarlar";
            this.btnAyarlar.Size = new System.Drawing.Size(36, 30);
            this.btnAyarlar.TabIndex = 2;
            this.btnAyarlar.Text = "⚙";
            this.btnAyarlar.ToolTip = "Ayarlar";
            this.btnAyarlar.Click += new System.EventHandler(this.btnAyarlar_Click);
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
            this.aceAnaSayfa.Text = "Ana panel";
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
            this.aceGorevler.Text = "Görevlerim";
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
            this.documentManager.View = this.tabbedView;
            this.documentManager.ViewCollection.AddRange(new DevExpress.XtraBars.Docking2010.Views.BaseView[] {
                this.tabbedView});
            //
            // dockManager
            //
            this.dockManager.Form = this;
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
            this.Controls.Add(this.pnlUst);
            this.IsMdiContainer = true;
            this.Name = "AnaForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Dümen";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            ((System.ComponentModel.ISupportInitialize)(this.pnlUst)).EndInit();
            this.pnlUst.ResumeLayout(false);
            this.pnlUst.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.accordion)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.documentManager)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dockManager)).EndInit();
            this.dpAsistan.ResumeLayout(false);
            this.dpAsistanIcerik.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private DevExpress.XtraEditors.PanelControl pnlUst;
        private DevExpress.XtraEditors.LabelControl lblBaslik;
        private DevExpress.XtraEditors.LabelControl lblKullanici;
        private DevExpress.XtraEditors.SimpleButton btnAsistan;
        private DevExpress.XtraEditors.SimpleButton btnAyarlar;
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
