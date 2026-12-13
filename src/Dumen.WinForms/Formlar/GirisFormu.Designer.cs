namespace Dumen.WinForms.Formlar
{
    partial class GirisFormu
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
            this.lblBaslik = new DevExpress.XtraEditors.LabelControl();
            this.lblAltBaslik = new DevExpress.XtraEditors.LabelControl();
            this.txtKullaniciAdi = new DevExpress.XtraEditors.TextEdit();
            this.txtSifre = new DevExpress.XtraEditors.TextEdit();
            this.btnGiris = new DevExpress.XtraEditors.SimpleButton();
            this.btnWindows = new DevExpress.XtraEditors.SimpleButton();
            this.lblHata = new DevExpress.XtraEditors.LabelControl();
            ((System.ComponentModel.ISupportInitialize)(this.txtKullaniciAdi.Properties)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtSifre.Properties)).BeginInit();
            this.SuspendLayout();
            //
            // lblBaslik
            //
            this.lblBaslik.Appearance.Font = new System.Drawing.Font("Segoe UI Semibold", 20F);
            this.lblBaslik.Appearance.Options.UseFont = true;
            this.lblBaslik.Location = new System.Drawing.Point(40, 30);
            this.lblBaslik.Name = "lblBaslik";
            this.lblBaslik.Text = "Dümen";
            //
            // lblAltBaslik
            //
            this.lblAltBaslik.Appearance.ForeColor = Dumen.WinForms.Marka.SoluMetin;
            this.lblAltBaslik.Appearance.Options.UseForeColor = true;
            this.lblAltBaslik.Location = new System.Drawing.Point(42, 72);
            this.lblAltBaslik.Name = "lblAltBaslik";
            this.lblAltBaslik.Text = "Proje yönetimi, yapay zeka desteğiyle";
            //
            // txtKullaniciAdi
            //
            this.txtKullaniciAdi.Location = new System.Drawing.Point(40, 110);
            this.txtKullaniciAdi.Name = "txtKullaniciAdi";
            this.txtKullaniciAdi.Properties.NullValuePrompt = "Kullanıcı adı";
            this.txtKullaniciAdi.Size = new System.Drawing.Size(300, 28);
            this.txtKullaniciAdi.TabIndex = 0;
            //
            // txtSifre
            //
            this.txtSifre.Location = new System.Drawing.Point(40, 148);
            this.txtSifre.Name = "txtSifre";
            this.txtSifre.Properties.NullValuePrompt = "Şifre";
            this.txtSifre.Properties.UseSystemPasswordChar = true;
            this.txtSifre.Size = new System.Drawing.Size(300, 28);
            this.txtSifre.TabIndex = 1;
            //
            // btnGiris
            //
            this.btnGiris.Appearance.Font = new System.Drawing.Font("Segoe UI Semibold", 9.75F);
            this.btnGiris.Appearance.Options.UseFont = true;
            this.btnGiris.Location = new System.Drawing.Point(40, 196);
            this.btnGiris.Name = "btnGiris";
            this.btnGiris.Size = new System.Drawing.Size(300, 34);
            this.btnGiris.TabIndex = 2;
            this.btnGiris.Text = "Giriş yap";
            this.btnGiris.Click += new System.EventHandler(this.btnGiris_Click);
            //
            // btnWindows
            //
            this.btnWindows.Location = new System.Drawing.Point(40, 238);
            this.btnWindows.Name = "btnWindows";
            this.btnWindows.Size = new System.Drawing.Size(300, 30);
            this.btnWindows.TabIndex = 3;
            this.btnWindows.Text = "Windows hesabımla giriş yap";
            this.btnWindows.Click += new System.EventHandler(this.btnWindows_Click);
            //
            // lblHata
            //
            this.lblHata.Appearance.ForeColor = Dumen.WinForms.Marka.Bordo;
            this.lblHata.Appearance.Options.UseForeColor = true;
            this.lblHata.Appearance.Options.UseTextOptions = true;
            this.lblHata.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            this.lblHata.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
            this.lblHata.Location = new System.Drawing.Point(40, 280);
            this.lblHata.Name = "lblHata";
            this.lblHata.Size = new System.Drawing.Size(300, 0);
            //
            // GirisFormu
            //
            this.AcceptButton = this.btnGiris;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(380, 330);
            this.Controls.Add(this.lblHata);
            this.Controls.Add(this.btnWindows);
            this.Controls.Add(this.btnGiris);
            this.Controls.Add(this.txtSifre);
            this.Controls.Add(this.txtKullaniciAdi);
            this.Controls.Add(this.lblAltBaslik);
            this.Controls.Add(this.lblBaslik);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "GirisFormu";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Dümen - Giriş";
            ((System.ComponentModel.ISupportInitialize)(this.txtKullaniciAdi.Properties)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtSifre.Properties)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private DevExpress.XtraEditors.LabelControl lblBaslik;
        private DevExpress.XtraEditors.LabelControl lblAltBaslik;
        private DevExpress.XtraEditors.TextEdit txtKullaniciAdi;
        private DevExpress.XtraEditors.TextEdit txtSifre;
        private DevExpress.XtraEditors.SimpleButton btnGiris;
        private DevExpress.XtraEditors.SimpleButton btnWindows;
        private DevExpress.XtraEditors.LabelControl lblHata;
    }
}
