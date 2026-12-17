namespace Dumen.WinForms.Moduller
{
    partial class AnaSayfaModulu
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
            this.gridControl = new DevExpress.XtraGrid.GridControl();
            this.gridView = new DevExpress.XtraGrid.Views.Grid.GridView();
            this.colBaslik = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colProjeAdi = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colDurumAdi = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colOncelik = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colBitisTarihi = new DevExpress.XtraGrid.Columns.GridColumn();
            this.colIlerlemeYuzde = new DevExpress.XtraGrid.Columns.GridColumn();
            ((System.ComponentModel.ISupportInitialize)(this.gridControl)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridView)).BeginInit();
            this.SuspendLayout();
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
                this.colBaslik,
                this.colProjeAdi,
                this.colDurumAdi,
                this.colOncelik,
                this.colBitisTarihi,
                this.colIlerlemeYuzde});
            this.gridView.GridControl = this.gridControl;
            this.gridView.Name = "gridView";
            this.gridView.OptionsBehavior.Editable = false;
            this.gridView.OptionsFind.AlwaysVisible = true;
            this.gridView.OptionsView.ShowGroupPanel = false;
            this.gridView.ViewCaption = "Bana atanan açık görevler";
            this.gridView.OptionsView.ShowViewCaption = true;
            //
            // kolonlar
            //
            this.colBaslik.Caption = "Görev";
            this.colBaslik.FieldName = "Baslik";
            this.colBaslik.Name = "colBaslik";
            this.colBaslik.Visible = true;
            this.colBaslik.VisibleIndex = 0;
            this.colProjeAdi.Caption = "Proje";
            this.colProjeAdi.FieldName = "ProjeAdi";
            this.colProjeAdi.Name = "colProjeAdi";
            this.colProjeAdi.Visible = true;
            this.colProjeAdi.VisibleIndex = 1;
            this.colDurumAdi.Caption = "Durum";
            this.colDurumAdi.FieldName = "DurumAdi";
            this.colDurumAdi.Name = "colDurumAdi";
            this.colDurumAdi.Visible = true;
            this.colDurumAdi.VisibleIndex = 2;
            this.colOncelik.Caption = "Öncelik";
            this.colOncelik.FieldName = "Oncelik";
            this.colOncelik.Name = "colOncelik";
            this.colOncelik.Visible = true;
            this.colOncelik.VisibleIndex = 3;
            this.colBitisTarihi.Caption = "Bitiş";
            this.colBitisTarihi.FieldName = "BitisTarihi";
            this.colBitisTarihi.Name = "colBitisTarihi";
            this.colBitisTarihi.Visible = true;
            this.colBitisTarihi.VisibleIndex = 4;
            this.colIlerlemeYuzde.Caption = "İlerleme %";
            this.colIlerlemeYuzde.FieldName = "IlerlemeYuzde";
            this.colIlerlemeYuzde.Name = "colIlerlemeYuzde";
            this.colIlerlemeYuzde.Visible = true;
            this.colIlerlemeYuzde.VisibleIndex = 5;
            //
            // AnaSayfaModulu
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.gridControl);
            this.Name = "AnaSayfaModulu";
            this.Size = new System.Drawing.Size(900, 600);
            ((System.ComponentModel.ISupportInitialize)(this.gridControl)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridView)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private DevExpress.XtraGrid.GridControl gridControl;
        private DevExpress.XtraGrid.Views.Grid.GridView gridView;
        private DevExpress.XtraGrid.Columns.GridColumn colBaslik;
        private DevExpress.XtraGrid.Columns.GridColumn colProjeAdi;
        private DevExpress.XtraGrid.Columns.GridColumn colDurumAdi;
        private DevExpress.XtraGrid.Columns.GridColumn colOncelik;
        private DevExpress.XtraGrid.Columns.GridColumn colBitisTarihi;
        private DevExpress.XtraGrid.Columns.GridColumn colIlerlemeYuzde;
    }
}
