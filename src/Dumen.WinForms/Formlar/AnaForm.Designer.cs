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
            components = new System.ComponentModel.Container();
            pnlUst = new DevExpress.XtraEditors.PanelControl();
            lblBaslik = new DevExpress.XtraEditors.LabelControl();
            lblKullanici = new DevExpress.XtraEditors.LabelControl();
            btnAsistan = new DevExpress.XtraEditors.SimpleButton();
            btnAyarlar = new DevExpress.XtraEditors.SimpleButton();
            accordion = new DevExpress.XtraBars.Navigation.AccordionControl();
            aceCalismaAlani = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceAnaSayfa = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceProjeler = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceGorevler = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceTakvim = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceZaman = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceRaporlarGrup = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceRaporlar = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceYonetim = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceKullanicilar = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            aceAiAyarlari = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            documentManager = new DevExpress.XtraBars.Docking2010.DocumentManager(components);
            tabbedView = new DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView(components);
            dockManager = new DevExpress.XtraBars.Docking.DockManager(components);
            dpAsistan = new DevExpress.XtraBars.Docking.DockPanel();
            dpAsistanIcerik = new DevExpress.XtraBars.Docking.ControlContainer();
            aiChat = new DevExpress.AIIntegration.WinForms.Chat.AIChatControl();
            ((System.ComponentModel.ISupportInitialize)pnlUst).BeginInit();
            pnlUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)accordion).BeginInit();
            ((System.ComponentModel.ISupportInitialize)documentManager).BeginInit();
            ((System.ComponentModel.ISupportInitialize)tabbedView).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dockManager).BeginInit();
            dpAsistan.SuspendLayout();
            dpAsistanIcerik.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)aiChat).BeginInit();
            SuspendLayout();
            // 
            // pnlUst
            // 
            pnlUst.Controls.Add(lblBaslik);
            pnlUst.Controls.Add(lblKullanici);
            pnlUst.Controls.Add(btnAsistan);
            pnlUst.Controls.Add(btnAyarlar);
            pnlUst.Dock = DockStyle.Top;
            pnlUst.Location = new Point(0, 0);
            pnlUst.Name = "pnlUst";
            pnlUst.Size = new Size(1400, 44);
            pnlUst.TabIndex = 0;
            // 
            // lblBaslik
            // 
            lblBaslik.Appearance.Font = new Font("Segoe UI Semibold", 13F);
            lblBaslik.Appearance.Options.UseFont = true;
            lblBaslik.Location = new Point(14, 9);
            lblBaslik.Name = "lblBaslik";
            lblBaslik.Size = new Size(56, 23);
            lblBaslik.TabIndex = 0;
            lblBaslik.Text = "Dümen";
            // 
            // lblKullanici
            // 
            lblKullanici.Appearance.Options.UseForeColor = true;
            lblKullanici.Location = new Point(92, 15);
            lblKullanici.Name = "lblKullanici";
            lblKullanici.Size = new Size(37, 13);
            lblKullanici.TabIndex = 1;
            lblKullanici.Text = "Kullanıcı";
            // 
            // btnAsistan
            // 
            btnAsistan.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAsistan.Location = new Point(1250, 7);
            btnAsistan.Name = "btnAsistan";
            btnAsistan.Size = new Size(96, 30);
            btnAsistan.TabIndex = 1;
            btnAsistan.Text = "Asistan";
            btnAsistan.ToolTip = "Yapay zeka asistanını aç/kapat (Ctrl+K)";
            btnAsistan.Click += btnAsistan_Click;
            // 
            // btnAyarlar
            // 
            btnAyarlar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAyarlar.Appearance.Font = new Font("Segoe UI Symbol", 13F);
            btnAyarlar.Appearance.Options.UseFont = true;
            btnAyarlar.Location = new Point(1354, 7);
            btnAyarlar.Name = "btnAyarlar";
            btnAyarlar.Size = new Size(36, 30);
            btnAyarlar.TabIndex = 2;
            btnAyarlar.Text = "⚙";
            btnAyarlar.ToolTip = "Ayarlar";
            btnAyarlar.Click += btnAyarlar_Click;
            // 
            // accordion
            // 
            accordion.Dock = DockStyle.Left;
            accordion.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] { aceCalismaAlani, aceRaporlarGrup, aceYonetim });
            accordion.Location = new Point(0, 44);
            accordion.Name = "accordion";
            accordion.ShowFilterControl = DevExpress.XtraBars.Navigation.ShowFilterControl.Always;
            accordion.Size = new Size(240, 816);
            accordion.TabIndex = 1;
            accordion.ViewType = DevExpress.XtraBars.Navigation.AccordionControlViewType.HamburgerMenu;
            accordion.ElementClick += accordion_ElementClick;
            // 
            // aceCalismaAlani
            // 
            aceCalismaAlani.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] { aceAnaSayfa, aceProjeler, aceGorevler, aceTakvim, aceZaman });
            aceCalismaAlani.Expanded = true;
            aceCalismaAlani.Name = "aceCalismaAlani";
            aceCalismaAlani.Text = "Çalışma alanı";
            // 
            // aceAnaSayfa
            // 
            aceAnaSayfa.Name = "aceAnaSayfa";
            aceAnaSayfa.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            aceAnaSayfa.Text = "Ana panel";
            // 
            // aceProjeler
            // 
            aceProjeler.Name = "aceProjeler";
            aceProjeler.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            aceProjeler.Text = "Projeler";
            // 
            // aceGorevler
            // 
            aceGorevler.Name = "aceGorevler";
            aceGorevler.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            aceGorevler.Text = "Görevlerim";
            // 
            // aceTakvim
            // 
            aceTakvim.Name = "aceTakvim";
            aceTakvim.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            aceTakvim.Text = "Takvim";
            // 
            // aceZaman
            // 
            aceZaman.Name = "aceZaman";
            aceZaman.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            aceZaman.Text = "Zaman çizelgesi";
            // 
            // aceRaporlarGrup
            // 
            aceRaporlarGrup.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] { aceRaporlar });
            aceRaporlarGrup.Name = "aceRaporlarGrup";
            aceRaporlarGrup.Text = "Raporlar";
            // 
            // aceRaporlar
            // 
            aceRaporlar.Name = "aceRaporlar";
            aceRaporlar.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            aceRaporlar.Text = "Hazır raporlar";
            // 
            // aceYonetim
            // 
            aceYonetim.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] { aceKullanicilar, aceAiAyarlari });
            aceYonetim.Name = "aceYonetim";
            aceYonetim.Text = "Yönetim";
            // 
            // aceKullanicilar
            // 
            aceKullanicilar.Name = "aceKullanicilar";
            aceKullanicilar.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            aceKullanicilar.Text = "Kullanıcılar ve roller";
            // 
            // aceAiAyarlari
            // 
            aceAiAyarlari.Name = "aceAiAyarlari";
            aceAiAyarlari.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            aceAiAyarlari.Text = "AI ayarları";
            // 
            // documentManager
            // 
            documentManager.MdiParent = this;
            documentManager.View = tabbedView;
            documentManager.ViewCollection.AddRange(new DevExpress.XtraBars.Docking2010.Views.BaseView[] { tabbedView });
            // 
            // dockManager
            // 
            dockManager.Form = this;
            dockManager.RootPanels.AddRange(new DevExpress.XtraBars.Docking.DockPanel[] { dpAsistan });
            dockManager.TopZIndexControls.AddRange(new string[] { "DevExpress.XtraBars.BarDockControl", "DevExpress.XtraBars.StandaloneBarDockControl", "System.Windows.Forms.MenuStrip", "System.Windows.Forms.StatusStrip", "System.Windows.Forms.StatusBar", "DevExpress.XtraBars.Ribbon.RibbonStatusBar", "DevExpress.XtraBars.Ribbon.RibbonControl", "DevExpress.XtraBars.Navigation.OfficeNavigationBar", "DevExpress.XtraBars.Navigation.TileNavPane", "DevExpress.XtraBars.TabFormControl", "DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormControl", "DevExpress.XtraBars.ToolbarForm.ToolbarFormControl", "DevExpress.XtraEditors.PanelControl" });
            // 
            // dpAsistan
            // 
            dpAsistan.Controls.Add(dpAsistanIcerik);
            dpAsistan.Dock = DevExpress.XtraBars.Docking.DockingStyle.Right;
            dpAsistan.ID = new Guid("6f1b6f3e-5a8e-4d1c-9a51-2a3c9d0e7b11");
            dpAsistan.Location = new Point(1020, 0);
            dpAsistan.Name = "dpAsistan";
            dpAsistan.OriginalSize = new Size(380, 200);
            dpAsistan.Size = new Size(380, 860);
            dpAsistan.Text = "Dümen Asistanı";
            // 
            // dpAsistanIcerik
            // 
            dpAsistanIcerik.Controls.Add(aiChat);
            dpAsistanIcerik.Location = new Point(4, 26);
            dpAsistanIcerik.Name = "dpAsistanIcerik";
            dpAsistanIcerik.Size = new Size(373, 831);
            dpAsistanIcerik.TabIndex = 0;
            // 
            // aiChat
            // 
            aiChat.Appearance.BackColor = Color.FromArgb(240, 240, 240);
            aiChat.Appearance.Options.UseBackColor = true;
            aiChat.Dock = DockStyle.Fill;
            aiChat.Location = new Point(0, 0);
            aiChat.Name = "aiChat";
            aiChat.Size = new Size(373, 831);
            aiChat.TabIndex = 0;
            // 
            // AnaForm
            // 
            Appearance.Options.UseFont = true;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1400, 860);
            Controls.Add(accordion);
            Controls.Add(dpAsistan);
            Controls.Add(pnlUst);
            IsMdiContainer = true;
            Name = "AnaForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Dümen";
            WindowState = FormWindowState.Maximized;
            ((System.ComponentModel.ISupportInitialize)pnlUst).EndInit();
            pnlUst.ResumeLayout(false);
            pnlUst.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)accordion).EndInit();
            ((System.ComponentModel.ISupportInitialize)documentManager).EndInit();
            ((System.ComponentModel.ISupportInitialize)tabbedView).EndInit();
            ((System.ComponentModel.ISupportInitialize)dockManager).EndInit();
            dpAsistan.ResumeLayout(false);
            dpAsistanIcerik.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)aiChat).EndInit();
            ResumeLayout(false);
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
