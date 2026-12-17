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

        /// <summary>
        /// Tasarımcıda yalnızca asistan paneli durur. Üst çubuk, sol menü ve içerik alanı
        /// AnaForm.cs içinde kodla kurulur.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            dockManager = new DevExpress.XtraBars.Docking.DockManager(components);
            dpAsistan = new DevExpress.XtraBars.Docking.DockPanel();
            dpAsistanIcerik = new DevExpress.XtraBars.Docking.ControlContainer();
            aiChat = new DevExpress.AIIntegration.WinForms.Chat.AIChatControl();
            ((System.ComponentModel.ISupportInitialize)dockManager).BeginInit();
            dpAsistan.SuspendLayout();
            dpAsistanIcerik.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)aiChat).BeginInit();
            SuspendLayout();
            // 
            // dockManager
            // 
            dockManager.Form = this;
            dockManager.RootPanels.AddRange(new DevExpress.XtraBars.Docking.DockPanel[] { dpAsistan });
            dockManager.TopZIndexControls.AddRange(new string[] { "DevExpress.XtraBars.BarDockControl", "DevExpress.XtraBars.StandaloneBarDockControl", "System.Windows.Forms.MenuStrip", "System.Windows.Forms.StatusStrip", "System.Windows.Forms.StatusBar", "DevExpress.XtraBars.Ribbon.RibbonStatusBar", "DevExpress.XtraBars.Ribbon.RibbonControl", "DevExpress.XtraBars.Navigation.OfficeNavigationBar", "DevExpress.XtraBars.Navigation.TileNavPane", "DevExpress.XtraBars.TabFormControl", "DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormControl", "DevExpress.XtraBars.ToolbarForm.ToolbarFormControl", "Dumen.WinForms.Arayuz.UstCubuk" });
            // 
            // dpAsistan
            // 
            dpAsistan.Controls.Add(dpAsistanIcerik);
            dpAsistan.Dock = DevExpress.XtraBars.Docking.DockingStyle.Right;
            dpAsistan.ID = new System.Guid("6f1b6f3e-5a8e-4d1c-9a51-2a3c9d0e7b11");
            dpAsistan.Name = "dpAsistan";
            dpAsistan.Options.ShowAutoHideButton = false;
            dpAsistan.Options.ShowMaximizeButton = false;
            dpAsistan.OriginalSize = new Size(360, 200);
            dpAsistan.Size = new Size(360, 860);
            dpAsistan.Text = "Asistan";
            // 
            // dpAsistanIcerik
            // 
            dpAsistanIcerik.Controls.Add(aiChat);
            dpAsistanIcerik.Name = "dpAsistanIcerik";
            dpAsistanIcerik.Size = new Size(352, 830);
            // 
            // aiChat
            // 
            aiChat.Dock = DockStyle.Fill;
            aiChat.Name = "aiChat";
            aiChat.Size = new Size(352, 830);
            aiChat.TabIndex = 0;
            // 
            // AnaForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1400, 860);
            Controls.Add(dpAsistan);
            Name = "AnaForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Dümen";
            WindowState = FormWindowState.Maximized;
            ((System.ComponentModel.ISupportInitialize)dockManager).EndInit();
            dpAsistan.ResumeLayout(false);
            dpAsistanIcerik.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)aiChat).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private DevExpress.XtraBars.Docking.DockManager dockManager;
        private DevExpress.XtraBars.Docking.DockPanel dpAsistan;
        private DevExpress.XtraBars.Docking.ControlContainer dpAsistanIcerik;
        private DevExpress.AIIntegration.WinForms.Chat.AIChatControl aiChat;
    }
}
