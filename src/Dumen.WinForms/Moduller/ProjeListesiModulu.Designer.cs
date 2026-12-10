namespace Dumen.WinForms.Moduller
{
    partial class ProjeListesiModulu
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.panelUst = new DevExpress.XtraEditors.PanelControl();
            this.chkArsiv = new DevExpress.XtraEditors.CheckEdit();
            this.gridControl = new DevExpress.XtraGrid.GridControl();
            this.gridView = new DevExpress.XtraGrid.Views.Grid.GridView();
            this.colKod = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colAd = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colPortfoyAdi = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colSahibiAdi = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colDurum = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colOncelik = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colBaslangicTarihi = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colBitisTarihi = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colTamamlanmaYuzde = new DevExpress.XtraGrid.Columns.GridColumn();
            ((System.ComponentModel.ISupportInitialize)(this.panelUst)).BeginInit();
            this.panelUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.chkArsiv.Properties)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridControl)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridView)).BeginInit();
            this.SuspendLayout();
            //
            // panelUst
            //
            this.panelUst.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            this.panelUst.Controls.Add(this.chkArsiv);
            this.panelUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelUst.Name = "panelUst";
            this.panelUst.Size = new System.Drawing.Size(900, 36);
            //
            // chkArsiv
            //
            this.chkArsiv.Location = new System.Drawing.Point(8, 8);
            this.chkArsiv.Name = "chkArsiv";
            this.chkArsiv.Properties.Caption = "Arşivdekileri de göster";
            this.chkArsiv.Size = new System.Drawing.Size(200, 20);
            this.chkArsiv.CheckedChanged += new System.EventHandler(this.chkArsiv_CheckedChanged);
            //
            // gridControl
            //
            this.gridControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridControl.MainView = this.gridView;
            this.gridControl.Name = "gridControl";
            this.gridControl.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] {
                this.gridView});
            //
            // gridView
            //
            this.gridView.Columns.AddRange(new DevExpress.XtraGrid.Columns.GridColumn[] {
                this.colKod,
                this.colAd,
                this.colPortfoyAdi,
                this.colSahibiAdi,
                this.colDurum,
                this.colOncelik,
                this.colBaslangicTarihi,
                this.colBitisTarihi,
                this.colTamamlanmaYuzde});
            this.gridView.GridControl = this.gridControl;
            this.gridView.Name = "gridView";
            this.gridView.OptionsBehavior.Editable = false;
            this.gridView.OptionsFind.AlwaysVisible = true;
            //
            // kolonlar
            //
            this.colKod.Caption = "Kod";
            this.colKod.FieldName = "Kod";
            this.colKod.Name = "colKod";
            this.colKod.Visible = true;
            this.colKod.VisibleIndex = 0;
            this.colAd.Caption = "Proje";
            this.colAd.FieldName = "Ad";
            this.colAd.Name = "colAd";
            this.colAd.Visible = true;
            this.colAd.VisibleIndex = 1;
            this.colPortfoyAdi.Caption = "Portföy";
            this.colPortfoyAdi.FieldName = "PortfoyAdi";
            this.colPortfoyAdi.Name = "colPortfoyAdi";
            this.colPortfoyAdi.Visible = true;
            this.colPortfoyAdi.VisibleIndex = 2;
            this.colSahibiAdi.Caption = "Sahibi";
            this.colSahibiAdi.FieldName = "SahibiAdi";
            this.colSahibiAdi.Name = "colSahibiAdi";
            this.colSahibiAdi.Visible = true;
            this.colSahibiAdi.VisibleIndex = 3;
            this.colDurum.Caption = "Durum";
            this.colDurum.FieldName = "Durum";
            this.colDurum.Name = "colDurum";
            this.colDurum.Visible = true;
            this.colDurum.VisibleIndex = 4;
            this.colOncelik.Caption = "Öncelik";
            this.colOncelik.FieldName = "Oncelik";
            this.colOncelik.Name = "colOncelik";
            this.colOncelik.Visible = true;
            this.colOncelik.VisibleIndex = 5;
            this.colBaslangicTarihi.Caption = "Başlangıç";
            this.colBaslangicTarihi.FieldName = "BaslangicTarihi";
            this.colBaslangicTarihi.Name = "colBaslangicTarihi";
            this.colBaslangicTarihi.Visible = true;
            this.colBaslangicTarihi.VisibleIndex = 6;
            this.colBitisTarihi.Caption = "Bitiş";
            this.colBitisTarihi.FieldName = "BitisTarihi";
            this.colBitisTarihi.Name = "colBitisTarihi";
            this.colBitisTarihi.Visible = true;
            this.colBitisTarihi.VisibleIndex = 7;
            this.colTamamlanmaYuzde.Caption = "Tamamlanma %";
            this.colTamamlanmaYuzde.FieldName = "TamamlanmaYuzde";
            this.colTamamlanmaYuzde.Name = "colTamamlanmaYuzde";
            this.colTamamlanmaYuzde.Visible = true;
            this.colTamamlanmaYuzde.VisibleIndex = 8;
            //
            // ProjeListesiModulu
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.gridControl);
            this.Controls.Add(this.panelUst);
            this.Name = "ProjeListesiModulu";
            this.Size = new System.Drawing.Size(900, 600);
            ((System.ComponentModel.ISupportInitialize)(this.panelUst)).EndInit();
            this.panelUst.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.chkArsiv.Properties)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridControl)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridView)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private DevExpress.XtraEditors.PanelControl panelUst;
        private DevExpress.XtraEditors.CheckEdit chkArsiv;
        private DevExpress.XtraGrid.GridControl gridControl;
        private DevExpress.XtraGrid.Views.Grid.GridView gridView;
        private DevExpress.XtraGrid.Columns.GridColumn colKod;
        private DevExpress.XtraGrid.Columns.GridColumn colAd;
        private DevExpress.XtraGrid.Columns.GridColumn colPortfoyAdi;
        private DevExpress.XtraGrid.Columns.GridColumn colSahibiAdi;
        private DevExpress.XtraGrid.Columns.GridColumn colDurum;
        private DevExpress.XtraGrid.Columns.GridColumn colOncelik;
        private DevExpress.XtraGrid.Columns.GridColumn colBaslangicTarihi;
        private DevExpress.XtraGrid.Columns.GridColumn colBitisTarihi;
        private DevExpress.XtraGrid.Columns.GridColumn colTamamlanmaYuzde;
    }
}
