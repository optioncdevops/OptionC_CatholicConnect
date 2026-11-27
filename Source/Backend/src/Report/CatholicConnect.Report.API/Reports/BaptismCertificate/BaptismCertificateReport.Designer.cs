namespace CatholicConnect.Report.API.Reports.BaptismCertificate;

partial class BaptismCertificateReport {
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing) {
        if(disposing && (components != null)) {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent() {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(BaptismCertificateReport));
            this.topMarginBand1 = new DevExpress.XtraReports.UI.TopMarginBand();
            this.detailBand1 = new DevExpress.XtraReports.UI.DetailBand();
            this.lblFullName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblBaptismDate = new DevExpress.XtraReports.UI.XRLabel();
            this.lblChurch = new DevExpress.XtraReports.UI.XRLabel();
            this.lblOfficiant = new DevExpress.XtraReports.UI.XRLabel();
            this.lblDateOfBirth = new DevExpress.XtraReports.UI.XRLabel();
            this.lblFather = new DevExpress.XtraReports.UI.XRLabel();
            this.lblGodfather = new DevExpress.XtraReports.UI.XRLabel();
            this.lblPlaceOfBirth = new DevExpress.XtraReports.UI.XRLabel();
            this.lblMother = new DevExpress.XtraReports.UI.XRLabel();
            this.lblGodmother = new DevExpress.XtraReports.UI.XRLabel();
            this.lblOfficiantSignature = new DevExpress.XtraReports.UI.XRLabel();
            this.lblRepresentativeSignature = new DevExpress.XtraReports.UI.XRLabel();
            this.picSealParish = new DevExpress.XtraReports.UI.XRPictureBox();
            this.lblSealCity = new DevExpress.XtraReports.UI.XRLabel();
            this.bottomMarginBand1 = new DevExpress.XtraReports.UI.BottomMarginBand();
            this.objectDataSource1 = new DevExpress.DataAccess.ObjectBinding.ObjectDataSource(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.objectDataSource1)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this)).BeginInit();
            //
            // topMarginBand1
            //
            this.topMarginBand1.HeightF = 0F;
            this.topMarginBand1.Name = "topMarginBand1";
            //
            // detailBand1: one certificate per row, a page each; the artwork is the report watermark, the fields sit on its blank lines
            //
            this.detailBand1.Controls.AddRange(new DevExpress.XtraReports.UI.XRControl[] {
            this.lblFullName,
            this.lblBaptismDate,
            this.lblChurch,
            this.lblOfficiant,
            this.lblDateOfBirth,
            this.lblFather,
            this.lblGodfather,
            this.lblPlaceOfBirth,
            this.lblMother,
            this.lblGodmother,
            this.lblOfficiantSignature,
            this.lblRepresentativeSignature,
            this.picSealParish,
            this.lblSealCity});
            this.detailBand1.HeightF = 827F;
            this.detailBand1.Name = "detailBand1";
            this.detailBand1.PageBreak = DevExpress.XtraReports.UI.PageBreak.AfterBandExceptLastEntry;
            //
            // lblFullName: [FirstName] [MiddleName] [LastName], under "This Certifies That"
            //
            this.lblFullName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Trim(Concat([FirstName], Iif(IsNullOrEmpty([MiddleName]), \'\', Concat(\' \', [MiddleName])), Iif(IsNullOrEmpty([LastName]), \'\', Concat(\' \', [LastName]))))")});
            this.lblFullName.Font = new DevExpress.Drawing.DXFont("Georgia", 36F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblFullName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblFullName.LocationFloat = new DevExpress.Utils.PointFloat(304.43F, 290.73F);
            this.lblFullName.Name = "lblFullName";
            this.lblFullName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblFullName.SizeF = new System.Drawing.SizeF(560.15F, 66.97F);
            this.lblFullName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblFullName.WordWrap = false;
            //
            // lblBaptismDate: "18th September 2003" on the Date of Baptism line
            //
            this.lblBaptismDate.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Concat(ToStr(GetDay([BaptismDate])), Iif(GetDay([BaptismDate]) >= 11 And GetDay([BaptismDate]) <= 13, \'th\', GetDay([BaptismDate]) % 10 = 1, \'st\', GetDay([BaptismDate]) % 10 = 2, \'nd\', GetDay([BaptismDate]) % 10 = 3, \'rd\', \'th\'), \' \', FormatString(\'{0:MMMM yyyy}\', [BaptismDate]))")});
            this.lblBaptismDate.Font = new DevExpress.Drawing.DXFont("Georgia", 17.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblBaptismDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblBaptismDate.LocationFloat = new DevExpress.Utils.PointFloat(414.78F, 420.9F);
            this.lblBaptismDate.Name = "lblBaptismDate";
            this.lblBaptismDate.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblBaptismDate.SizeF = new System.Drawing.SizeF(372.92F, 28.92F);
            this.lblBaptismDate.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblBaptismDate.WordWrap = false;
            //
            // lblChurch: the place of baptism, else the parish, on the Church line
            //
            this.lblChurch.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Iif(IsNullOrEmpty([Place]), [ParishName], [Place])")});
            this.lblChurch.Font = new DevExpress.Drawing.DXFont("Georgia", 17.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblChurch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblChurch.LocationFloat = new DevExpress.Utils.PointFloat(414.78F, 452.1F);
            this.lblChurch.Name = "lblChurch";
            this.lblChurch.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblChurch.SizeF = new System.Drawing.SizeF(372.92F, 28.92F);
            this.lblChurch.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblChurch.WordWrap = false;
            //
            // lblOfficiant: [MinisterName] on the Officiant line
            //
            this.lblOfficiant.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MinisterName]")});
            this.lblOfficiant.Font = new DevExpress.Drawing.DXFont("Georgia", 17.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblOfficiant.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblOfficiant.LocationFloat = new DevExpress.Utils.PointFloat(414.78F, 481.8F);
            this.lblOfficiant.Name = "lblOfficiant";
            this.lblOfficiant.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblOfficiant.SizeF = new System.Drawing.SizeF(372.92F, 28.92F);
            this.lblOfficiant.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblOfficiant.WordWrap = false;
            //
            // Left column: Date of Birth, Father's Name, Godfather
            //
            this.lblDateOfBirth.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[DateOfBirth]")});
            this.lblDateOfBirth.Font = new DevExpress.Drawing.DXFont("Georgia", 15.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblDateOfBirth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblDateOfBirth.LocationFloat = new DevExpress.Utils.PointFloat(344F, 519.4F);
            this.lblDateOfBirth.Name = "lblDateOfBirth";
            this.lblDateOfBirth.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblDateOfBirth.SizeF = new System.Drawing.SizeF(203.97F, 25.88F);
            this.lblDateOfBirth.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblDateOfBirth.TextFormatString = "{0:d MMMM yyyy}";
            this.lblDateOfBirth.WordWrap = false;
            this.lblFather.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[FatherName]")});
            this.lblFather.Font = new DevExpress.Drawing.DXFont("Georgia", 15.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblFather.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblFather.LocationFloat = new DevExpress.Utils.PointFloat(344F, 546.8F);
            this.lblFather.Name = "lblFather";
            this.lblFather.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblFather.SizeF = new System.Drawing.SizeF(203.97F, 25.88F);
            this.lblFather.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblFather.WordWrap = false;
            this.lblGodfather.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[GodfatherName]")});
            this.lblGodfather.Font = new DevExpress.Drawing.DXFont("Georgia", 15.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblGodfather.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblGodfather.LocationFloat = new DevExpress.Utils.PointFloat(344F, 573.5F);
            this.lblGodfather.Name = "lblGodfather";
            this.lblGodfather.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblGodfather.SizeF = new System.Drawing.SizeF(203.97F, 25.88F);
            this.lblGodfather.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblGodfather.WordWrap = false;
            //
            // Right column: Place of Birth, Mother's Name, Godmother
            //
            this.lblPlaceOfBirth.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[PlaceOfBirth]")});
            this.lblPlaceOfBirth.Font = new DevExpress.Drawing.DXFont("Georgia", 15.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblPlaceOfBirth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblPlaceOfBirth.LocationFloat = new DevExpress.Utils.PointFloat(761.07F, 519.4F);
            this.lblPlaceOfBirth.Name = "lblPlaceOfBirth";
            this.lblPlaceOfBirth.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblPlaceOfBirth.SizeF = new System.Drawing.SizeF(213.1F, 25.88F);
            this.lblPlaceOfBirth.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblPlaceOfBirth.WordWrap = false;
            this.lblMother.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MotherName]")});
            this.lblMother.Font = new DevExpress.Drawing.DXFont("Georgia", 15.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblMother.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblMother.LocationFloat = new DevExpress.Utils.PointFloat(761.07F, 546.8F);
            this.lblMother.Name = "lblMother";
            this.lblMother.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblMother.SizeF = new System.Drawing.SizeF(213.1F, 25.88F);
            this.lblMother.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblMother.WordWrap = false;
            this.lblGodmother.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[GodmotherName]")});
            this.lblGodmother.Font = new DevExpress.Drawing.DXFont("Georgia", 15.5F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblGodmother.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblGodmother.LocationFloat = new DevExpress.Utils.PointFloat(761.07F, 573.5F);
            this.lblGodmother.Name = "lblGodmother";
            this.lblGodmother.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblGodmother.SizeF = new System.Drawing.SizeF(213.1F, 25.88F);
            this.lblGodmother.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblGodmother.WordWrap = false;
            //
            // lblOfficiantSignature: [MinisterName] in handwriting over "Officiant's Signature"
            //
            this.lblOfficiantSignature.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MinisterName]")});
            this.lblOfficiantSignature.Font = new DevExpress.Drawing.DXFont("Segoe Script", 15F);
            this.lblOfficiantSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(45)))), ((int)(((byte)(140)))));
            this.lblOfficiantSignature.LocationFloat = new DevExpress.Utils.PointFloat(171.24F, 646.91F);
            this.lblOfficiantSignature.Name = "lblOfficiantSignature";
            this.lblOfficiantSignature.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblOfficiantSignature.SizeF = new System.Drawing.SizeF(296.82F, 41.86F);
            this.lblOfficiantSignature.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblOfficiantSignature.WordWrap = false;
            //
            // lblRepresentativeSignature: [PastorName] in handwriting over "Church Representative's Signature"
            //
            this.lblRepresentativeSignature.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[PastorName]")});
            this.lblRepresentativeSignature.Font = new DevExpress.Drawing.DXFont("Segoe Script", 15F);
            this.lblRepresentativeSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(45)))), ((int)(((byte)(140)))));
            this.lblRepresentativeSignature.LocationFloat = new DevExpress.Utils.PointFloat(700.18F, 646.91F);
            this.lblRepresentativeSignature.Name = "lblRepresentativeSignature";
            this.lblRepresentativeSignature.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblRepresentativeSignature.SizeF = new System.Drawing.SizeF(300.62F, 41.86F);
            this.lblRepresentativeSignature.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblRepresentativeSignature.WordWrap = false;
            //
            // picSealParish: the parish name round the top of the seal (ArcTextFunction)
            //
            this.picSealParish.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "ImageSource", "ArcText(Upper([ParishName]), 254, 90, 480)")});
            this.picSealParish.LocationFloat = new DevExpress.Utils.PointFloat(519.05F, 637.77F);
            this.picSealParish.Name = "picSealParish";
            this.picSealParish.SizeF = new System.Drawing.SizeF(130.9F, 91.33F);
            this.picSealParish.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // lblSealCity: the city at the foot of the seal
            //
            this.lblSealCity.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Upper([City])")});
            this.lblSealCity.Font = new DevExpress.Drawing.DXFont("Georgia", 10F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblSealCity.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblSealCity.LocationFloat = new DevExpress.Utils.PointFloat(532.75F, 733.67F);
            this.lblSealCity.Name = "lblSealCity";
            this.lblSealCity.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblSealCity.SizeF = new System.Drawing.SizeF(103.5F, 18.27F);
            this.lblSealCity.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblSealCity.WordWrap = false;
            //
            // bottomMarginBand1
            //
            this.bottomMarginBand1.HeightF = 0F;
            this.bottomMarginBand1.Name = "bottomMarginBand1";
            //
            // objectDataSource1: the design-time data source (the field list); ViewerLayoutStore replaces it with the row
            //
            this.objectDataSource1.DataSource = typeof(global::CatholicConnect.Report.Infrastructure.Models.Output.Report.BaptismCertificateReportResult);
            this.objectDataSource1.Name = "objectDataSource1";
            //
            // BaptismCertificateReport: A4 landscape, no margins; the certificate artwork (frame, cross, lily, dove, font, seal) is the watermark,
            // zoomed to the page width and pinned to the top; the cream page colour fills the strip below it
            //
            this.Bands.AddRange(new DevExpress.XtraReports.UI.Band[] {
            this.topMarginBand1,
            this.detailBand1,
            this.bottomMarginBand1});
            this.ComponentStorage.AddRange(new System.ComponentModel.IComponent[] {
            this.objectDataSource1});
            this.DataSource = this.objectDataSource1;
            this.Landscape = true;
            this.Margins = new DevExpress.Drawing.DXMargins(0F, 0F, 0F, 0F);
            this.PageColor = System.Drawing.Color.FromArgb(((int)(((byte)(253)))), ((int)(((byte)(241)))), ((int)(((byte)(213)))));
            this.PageHeight = 827;
            this.PageWidth = 1169;
            this.PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
            this.Version = "26.1";
            this.Watermark.ImageAlign = System.Drawing.ContentAlignment.TopCenter;
            this.Watermark.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("$this.Watermark.ImageSource"));
            this.Watermark.ImageViewMode = DevExpress.XtraPrinting.Drawing.ImageViewMode.Zoom;
            this.Watermark.ShowBehind = true;
            ((System.ComponentModel.ISupportInitialize)(this.objectDataSource1)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this)).EndInit();

    }

    #endregion

    private TopMarginBand topMarginBand1;
    private DetailBand detailBand1;
    private BottomMarginBand bottomMarginBand1;
    private DevExpress.DataAccess.ObjectBinding.ObjectDataSource objectDataSource1;
    private XRLabel lblFullName;
    private XRLabel lblBaptismDate;
    private XRLabel lblChurch;
    private XRLabel lblOfficiant;
    private XRLabel lblDateOfBirth;
    private XRLabel lblFather;
    private XRLabel lblGodfather;
    private XRLabel lblPlaceOfBirth;
    private XRLabel lblMother;
    private XRLabel lblGodmother;
    private XRLabel lblOfficiantSignature;
    private XRLabel lblRepresentativeSignature;
    private XRPictureBox picSealParish;
    private XRLabel lblSealCity;
}
