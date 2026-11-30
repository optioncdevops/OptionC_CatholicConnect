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
            this.picTitleArt = new DevExpress.XtraReports.UI.XRPictureBox();
            this.picNameScrollLeft = new DevExpress.XtraReports.UI.XRPictureBox();
            this.picNameScrollRight = new DevExpress.XtraReports.UI.XRPictureBox();
            this.picSignatureOrnament = new DevExpress.XtraReports.UI.XRPictureBox();
            this.linFullName = new DevExpress.XtraReports.UI.XRLine();
            this.linMatthewLeft = new DevExpress.XtraReports.UI.XRLine();
            this.linMatthewRight = new DevExpress.XtraReports.UI.XRLine();
            this.linBaptismDate = new DevExpress.XtraReports.UI.XRLine();
            this.linChurch = new DevExpress.XtraReports.UI.XRLine();
            this.linOfficiant = new DevExpress.XtraReports.UI.XRLine();
            this.linColumnDivider = new DevExpress.XtraReports.UI.XRLine();
            this.linDateOfBirth = new DevExpress.XtraReports.UI.XRLine();
            this.linPlaceOfBirth = new DevExpress.XtraReports.UI.XRLine();
            this.linFather = new DevExpress.XtraReports.UI.XRLine();
            this.linMother = new DevExpress.XtraReports.UI.XRLine();
            this.linGodfather = new DevExpress.XtraReports.UI.XRLine();
            this.linGodmother = new DevExpress.XtraReports.UI.XRLine();
            this.linOfficiantSignature = new DevExpress.XtraReports.UI.XRLine();
            this.linRepresentativeSignature = new DevExpress.XtraReports.UI.XRLine();
            this.lblTextCertifiesThat = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextBaptizedIn = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextMatthew = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionDateOfBaptism = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionChurch = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionOfficiant = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionDateOfBirth = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionFatherName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionGodfather = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionPlaceOfBirth = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionMotherName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionGodmother = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextOfficiantSignature = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextRepresentativeSignature = new DevExpress.XtraReports.UI.XRLabel();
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
            // detailBand1: one certificate per row, a page each. The watermark is only the artwork that cannot be drawn (the blue and gold frame, the cross with laurels, the dove, the lily, the font, the seal);
            // the title, the scrolls of the name line and the ornament above the signatures are pictures, and every caption, sentence, rule and divider is a report control, so each can be moved or edited here.
            // The bound value labels (lbl...) sit on the rules; the parish name round the seal is drawn by ArcText.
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
            this.lblSealCity,
            this.lblTextRepresentativeSignature,
            this.lblTextOfficiantSignature,
            this.lblCaptionGodmother,
            this.lblCaptionMotherName,
            this.lblCaptionPlaceOfBirth,
            this.lblCaptionGodfather,
            this.lblCaptionFatherName,
            this.lblCaptionDateOfBirth,
            this.lblCaptionOfficiant,
            this.lblCaptionChurch,
            this.lblCaptionDateOfBaptism,
            this.lblTextMatthew,
            this.lblTextBaptizedIn,
            this.lblTextCertifiesThat,
            this.linRepresentativeSignature,
            this.linOfficiantSignature,
            this.linGodmother,
            this.linGodfather,
            this.linMother,
            this.linFather,
            this.linPlaceOfBirth,
            this.linDateOfBirth,
            this.linColumnDivider,
            this.linOfficiant,
            this.linChurch,
            this.linBaptismDate,
            this.linMatthewRight,
            this.linMatthewLeft,
            this.linFullName,
            this.picSignatureOrnament,
            this.picNameScrollRight,
            this.picNameScrollLeft,
            this.picTitleArt});
            this.detailBand1.HeightF = 827F;
            this.detailBand1.Name = "detailBand1";
            this.detailBand1.PageBreak = DevExpress.XtraReports.UI.PageBreak.AfterBandExceptLastEntry;
            //
            // picTitleArt: the title Baptism Certificate with the ornament under it (a picture: the script lettering cannot be drawn with a font)
            //
            this.picTitleArt.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("picTitleArt.ImageSource"));
            this.picTitleArt.LocationFloat = new DevExpress.Utils.PointFloat(199.4F, 141.56F);
            this.picTitleArt.Name = "picTitleArt";
            this.picTitleArt.SizeF = new System.Drawing.SizeF(748.89F, 127.1F);
            this.picTitleArt.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // picNameScrollLeft: the gold scroll at the left end of the name line
            //
            this.picNameScrollLeft.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("picNameScrollLeft.ImageSource"));
            this.picNameScrollLeft.LocationFloat = new DevExpress.Utils.PointFloat(262.57F, 344F);
            this.picNameScrollLeft.Name = "picNameScrollLeft";
            this.picNameScrollLeft.SizeF = new System.Drawing.SizeF(61.65F, 28.16F);
            this.picNameScrollLeft.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // picNameScrollRight: the gold scroll at the right end of the name line
            //
            this.picNameScrollRight.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("picNameScrollRight.ImageSource"));
            this.picNameScrollRight.LocationFloat = new DevExpress.Utils.PointFloat(844.02F, 344F);
            this.picNameScrollRight.Name = "picNameScrollRight";
            this.picNameScrollRight.SizeF = new System.Drawing.SizeF(62.41F, 28.16F);
            this.picNameScrollRight.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // picSignatureOrnament: the gold rule with its centre ornament above the signatures
            //
            this.picSignatureOrnament.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("picSignatureOrnament.ImageSource"));
            this.picSignatureOrnament.LocationFloat = new DevExpress.Utils.PointFloat(372.92F, 605.05F);
            this.picSignatureOrnament.Name = "picSignatureOrnament";
            this.picSignatureOrnament.SizeF = new System.Drawing.SizeF(428.48F, 35.01F);
            this.picSignatureOrnament.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // linFullName: the gold name line
            //
            this.linFullName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(174)))), ((int)(((byte)(113)))), ((int)(((byte)(25)))));
            this.linFullName.LineWidth = 1.72F;
            this.linFullName.LocationFloat = new DevExpress.Utils.PointFloat(325.62F, 355.11F);
            this.linFullName.Name = "linFullName";
            this.linFullName.SizeF = new System.Drawing.SizeF(516.76F, 6.09F);
            //
            // linMatthewLeft: the gold rule left of Matthew 28:19
            //
            this.linMatthewLeft.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(175)))), ((int)(((byte)(118)))), ((int)(((byte)(29)))));
            this.linMatthewLeft.LineWidth = 1.13F;
            this.linMatthewLeft.LocationFloat = new DevExpress.Utils.PointFloat(404.61F, 408.84F);
            this.linMatthewLeft.Name = "linMatthewLeft";
            this.linMatthewLeft.SizeF = new System.Drawing.SizeF(105.03F, 6.09F);
            //
            // linMatthewRight: the gold rule right of Matthew 28:19
            //
            this.linMatthewRight.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(171)))), ((int)(((byte)(120)))), ((int)(((byte)(39)))));
            this.linMatthewRight.LineWidth = 1.3F;
            this.linMatthewRight.LocationFloat = new DevExpress.Utils.PointFloat(659.89F, 409.69F);
            this.linMatthewRight.Name = "linMatthewRight";
            this.linMatthewRight.SizeF = new System.Drawing.SizeF(108.83F, 6.09F);
            //
            // linBaptismDate: a printed rule
            //
            this.linBaptismDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(134)))), ((int)(((byte)(133)))), ((int)(((byte)(139)))));
            this.linBaptismDate.LineWidth = 0.58F;
            this.linBaptismDate.LocationFloat = new DevExpress.Utils.PointFloat(410.92F, 450.54F);
            this.linBaptismDate.Name = "linBaptismDate";
            this.linBaptismDate.SizeF = new System.Drawing.SizeF(499.26F, 6.09F);
            //
            // linChurch: a printed rule
            //
            this.linChurch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(128)))), ((int)(((byte)(128)))), ((int)(((byte)(138)))));
            this.linChurch.LineWidth = 0.57F;
            this.linChurch.LocationFloat = new DevExpress.Utils.PointFloat(353.72F, 480.3F);
            this.linChurch.Name = "linChurch";
            this.linChurch.SizeF = new System.Drawing.SizeF(556.34F, 6.09F);
            //
            // linOfficiant: a printed rule
            //
            this.linOfficiant.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(133)))), ((int)(((byte)(132)))), ((int)(((byte)(142)))));
            this.linOfficiant.LineWidth = 0.53F;
            this.linOfficiant.LocationFloat = new DevExpress.Utils.PointFloat(353.72F, 507.75F);
            this.linOfficiant.Name = "linOfficiant";
            this.linOfficiant.SizeF = new System.Drawing.SizeF(556.34F, 6.09F);
            //
            // linColumnDivider: a printed divider
            //
            this.linColumnDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(179)))), ((int)(((byte)(123)))), ((int)(((byte)(45)))));
            this.linColumnDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linColumnDivider.LineWidth = 1.43F;
            this.linColumnDivider.LocationFloat = new DevExpress.Utils.PointFloat(574.69F, 530.25F);
            this.linColumnDivider.Name = "linColumnDivider";
            this.linColumnDivider.SizeF = new System.Drawing.SizeF(6.09F, 66.97F);
            //
            // linDateOfBirth: a printed rule
            //
            this.linDateOfBirth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(158)))), ((int)(((byte)(121)))), ((int)(((byte)(53)))));
            this.linDateOfBirth.LineWidth = 0.89F;
            this.linDateOfBirth.LocationFloat = new DevExpress.Utils.PointFloat(303.46F, 543.44F);
            this.linDateOfBirth.Name = "linDateOfBirth";
            this.linDateOfBirth.SizeF = new System.Drawing.SizeF(244.3F, 6.09F);
            //
            // linPlaceOfBirth: a printed rule
            //
            this.linPlaceOfBirth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(158)))), ((int)(((byte)(118)))), ((int)(((byte)(53)))));
            this.linPlaceOfBirth.LineWidth = 0.88F;
            this.linPlaceOfBirth.LocationFloat = new DevExpress.Utils.PointFloat(727.66F, 543.44F);
            this.linPlaceOfBirth.Name = "linPlaceOfBirth";
            this.linPlaceOfBirth.SizeF = new System.Drawing.SizeF(245.82F, 6.09F);
            //
            // linFather: a printed rule
            //
            this.linFather.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(178)))), ((int)(((byte)(126)))), ((int)(((byte)(39)))));
            this.linFather.LineWidth = 1.14F;
            this.linFather.LocationFloat = new DevExpress.Utils.PointFloat(314.02F, 570.05F);
            this.linFather.Name = "linFather";
            this.linFather.SizeF = new System.Drawing.SizeF(232.89F, 6.09F);
            //
            // linMother: a printed rule
            //
            this.linMother.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(166)))), ((int)(((byte)(115)))), ((int)(((byte)(34)))));
            this.linMother.LineWidth = 0.62F;
            this.linMother.LocationFloat = new DevExpress.Utils.PointFloat(736.94F, 570.37F);
            this.linMother.Name = "linMother";
            this.linMother.SizeF = new System.Drawing.SizeF(236.69F, 6.09F);
            //
            // linGodfather: a printed rule
            //
            this.linGodfather.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(199)))), ((int)(((byte)(174)))), ((int)(((byte)(134)))));
            this.linGodfather.LineWidth = 0.49F;
            this.linGodfather.LocationFloat = new DevExpress.Utils.PointFloat(288.25F, 597.18F);
            this.linGodfather.Name = "linGodfather";
            this.linGodfather.SizeF = new System.Drawing.SizeF(259.52F, 6.09F);
            //
            // linGodmother: a printed rule
            //
            this.linGodmother.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(110)))), ((int)(((byte)(46)))));
            this.linGodmother.LineWidth = 0.77F;
            this.linGodmother.LocationFloat = new DevExpress.Utils.PointFloat(715.42F, 596.86F);
            this.linGodmother.Name = "linGodmother";
            this.linGodmother.SizeF = new System.Drawing.SizeF(258F, 6.09F);
            //
            // linOfficiantSignature: a printed rule
            //
            this.linOfficiantSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(128)))), ((int)(((byte)(131)))));
            this.linOfficiantSignature.LineWidth = 0.83F;
            this.linOfficiantSignature.LocationFloat = new DevExpress.Utils.PointFloat(170.22F, 690.41F);
            this.linOfficiantSignature.Name = "linOfficiantSignature";
            this.linOfficiantSignature.SizeF = new System.Drawing.SizeF(298.34F, 6.09F);
            //
            // linRepresentativeSignature: a printed rule
            //
            this.linRepresentativeSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(128)))), ((int)(((byte)(134)))));
            this.linRepresentativeSignature.LineWidth = 0.65F;
            this.linRepresentativeSignature.LocationFloat = new DevExpress.Utils.PointFloat(701.25F, 690.21F);
            this.linRepresentativeSignature.Name = "linRepresentativeSignature";
            this.linRepresentativeSignature.SizeF = new System.Drawing.SizeF(299.86F, 6.09F);
            //
            // lblTextCertifiesThat: the text "This Certifies That"
            //
            this.lblTextCertifiesThat.CanGrow = false;
            this.lblTextCertifiesThat.Font = new DevExpress.Drawing.DXFont("Constantia", 21.5F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextCertifiesThat.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblTextCertifiesThat.LocationFloat = new DevExpress.Utils.PointFloat(424.82F, 263.84F);
            this.lblTextCertifiesThat.Name = "lblTextCertifiesThat";
            this.lblTextCertifiesThat.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextCertifiesThat.SizeF = new System.Drawing.SizeF(310.29F, 47.19F);
            this.lblTextCertifiesThat.Text = "This Certifies That";
            this.lblTextCertifiesThat.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextCertifiesThat.WordWrap = false;
            //
            // lblTextBaptizedIn: the text "was Baptized in the Name of the Father, and of the Son, and of the Holy Spirit."
            //
            this.lblTextBaptizedIn.CanGrow = false;
            this.lblTextBaptizedIn.Font = new DevExpress.Drawing.DXFont("Constantia", 15.75F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextBaptizedIn.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblTextBaptizedIn.LocationFloat = new DevExpress.Utils.PointFloat(98.47F, 369.83F);
            this.lblTextBaptizedIn.Name = "lblTextBaptizedIn";
            this.lblTextBaptizedIn.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextBaptizedIn.SizeF = new System.Drawing.SizeF(974.01F, 35.01F);
            this.lblTextBaptizedIn.Text = "was Baptized in the Name of the Father, and of the Son, and of the Holy Spirit.";
            this.lblTextBaptizedIn.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextBaptizedIn.WordWrap = false;
            //
            // lblTextMatthew: the verse reference Matthew 28:19
            //
            this.lblTextMatthew.CanGrow = false;
            this.lblTextMatthew.Font = new DevExpress.Drawing.DXFont("Palatino Linotype", 14F);
            this.lblTextMatthew.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(31)))), ((int)(((byte)(27)))));
            this.lblTextMatthew.LocationFloat = new DevExpress.Utils.PointFloat(500.12F, 396.52F);
            this.lblTextMatthew.Name = "lblTextMatthew";
            this.lblTextMatthew.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextMatthew.SizeF = new System.Drawing.SizeF(169.53F, 35.01F);
            this.lblTextMatthew.Text = "Matthew 28:19";
            this.lblTextMatthew.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextMatthew.WordWrap = false;
            //
            // lblCaptionDateOfBaptism: the caption "Date of Baptism:"
            //
            this.lblCaptionDateOfBaptism.CanGrow = false;
            this.lblCaptionDateOfBaptism.Font = new DevExpress.Drawing.DXFont("Constantia", 16F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionDateOfBaptism.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionDateOfBaptism.LocationFloat = new DevExpress.Utils.PointFloat(229.34F, 428.04F);
            this.lblCaptionDateOfBaptism.Name = "lblCaptionDateOfBaptism";
            this.lblCaptionDateOfBaptism.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionDateOfBaptism.SizeF = new System.Drawing.SizeF(233.23F, 35.77F);
            this.lblCaptionDateOfBaptism.Text = "Date of Baptism:";
            this.lblCaptionDateOfBaptism.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionDateOfBaptism.WordWrap = false;
            //
            // lblCaptionChurch: the caption "Church:"
            //
            this.lblCaptionChurch.CanGrow = false;
            this.lblCaptionChurch.Font = new DevExpress.Drawing.DXFont("Constantia", 16.25F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionChurch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionChurch.LocationFloat = new DevExpress.Utils.PointFloat(228.83F, 456.9F);
            this.lblCaptionChurch.Name = "lblCaptionChurch";
            this.lblCaptionChurch.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionChurch.SizeF = new System.Drawing.SizeF(113.4F, 36.53F);
            this.lblCaptionChurch.Text = "Church:";
            this.lblCaptionChurch.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionChurch.WordWrap = false;
            //
            // lblCaptionOfficiant: the caption "Officiant:"
            //
            this.lblCaptionOfficiant.CanGrow = false;
            this.lblCaptionOfficiant.Font = new DevExpress.Drawing.DXFont("Constantia", 16.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionOfficiant.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionOfficiant.LocationFloat = new DevExpress.Utils.PointFloat(229.1F, 487.03F);
            this.lblCaptionOfficiant.Name = "lblCaptionOfficiant";
            this.lblCaptionOfficiant.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionOfficiant.SizeF = new System.Drawing.SizeF(137.68F, 36.53F);
            this.lblCaptionOfficiant.Text = "Officiant:";
            this.lblCaptionOfficiant.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionOfficiant.WordWrap = false;
            //
            // lblCaptionDateOfBirth: the caption "Date of Birth:"
            //
            this.lblCaptionDateOfBirth.CanGrow = false;
            this.lblCaptionDateOfBirth.Font = new DevExpress.Drawing.DXFont("Constantia", 14F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionDateOfBirth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionDateOfBirth.LocationFloat = new DevExpress.Utils.PointFloat(172.08F, 523.64F);
            this.lblCaptionDateOfBirth.Name = "lblCaptionDateOfBirth";
            this.lblCaptionDateOfBirth.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionDateOfBirth.SizeF = new System.Drawing.SizeF(167.47F, 31.2F);
            this.lblCaptionDateOfBirth.Text = "Date of Birth:";
            this.lblCaptionDateOfBirth.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionDateOfBirth.WordWrap = false;
            //
            // lblCaptionFatherName: the caption "Father’s Name:"
            //
            this.lblCaptionFatherName.CanGrow = false;
            this.lblCaptionFatherName.Font = new DevExpress.Drawing.DXFont("Constantia", 14F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionFatherName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionFatherName.LocationFloat = new DevExpress.Utils.PointFloat(172.11F, 550.05F);
            this.lblCaptionFatherName.Name = "lblCaptionFatherName";
            this.lblCaptionFatherName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionFatherName.SizeF = new System.Drawing.SizeF(184.94F, 31.2F);
            this.lblCaptionFatherName.Text = "Father\u2019s Name:";
            this.lblCaptionFatherName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionFatherName.WordWrap = false;
            //
            // lblCaptionGodfather: the caption "Godfather:"
            //
            this.lblCaptionGodfather.CanGrow = false;
            this.lblCaptionGodfather.Font = new DevExpress.Drawing.DXFont("Constantia", 14.75F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionGodfather.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionGodfather.LocationFloat = new DevExpress.Utils.PointFloat(172.03F, 575.59F);
            this.lblCaptionGodfather.Name = "lblCaptionGodfather";
            this.lblCaptionGodfather.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionGodfather.SizeF = new System.Drawing.SizeF(139.73F, 33.49F);
            this.lblCaptionGodfather.Text = "Godfather:";
            this.lblCaptionGodfather.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionGodfather.WordWrap = false;
            //
            // lblCaptionPlaceOfBirth: the caption "Place of Birth:"
            //
            this.lblCaptionPlaceOfBirth.CanGrow = false;
            this.lblCaptionPlaceOfBirth.Font = new DevExpress.Drawing.DXFont("Constantia", 14.25F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionPlaceOfBirth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionPlaceOfBirth.LocationFloat = new DevExpress.Utils.PointFloat(584.32F, 523.27F);
            this.lblCaptionPlaceOfBirth.Name = "lblCaptionPlaceOfBirth";
            this.lblCaptionPlaceOfBirth.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionPlaceOfBirth.SizeF = new System.Drawing.SizeF(177.75F, 31.96F);
            this.lblCaptionPlaceOfBirth.Text = "Place of Birth:";
            this.lblCaptionPlaceOfBirth.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionPlaceOfBirth.WordWrap = false;
            //
            // lblCaptionMotherName: the caption "Mother’s Name:"
            //
            this.lblCaptionMotherName.CanGrow = false;
            this.lblCaptionMotherName.Font = new DevExpress.Drawing.DXFont("Constantia", 14.25F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionMotherName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionMotherName.LocationFloat = new DevExpress.Utils.PointFloat(584.55F, 550.08F);
            this.lblCaptionMotherName.Name = "lblCaptionMotherName";
            this.lblCaptionMotherName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionMotherName.SizeF = new System.Drawing.SizeF(198.3F, 31.96F);
            this.lblCaptionMotherName.Text = "Mother\u2019s Name:";
            this.lblCaptionMotherName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionMotherName.WordWrap = false;
            //
            // lblCaptionGodmother: the caption "Godmother:"
            //
            this.lblCaptionGodmother.CanGrow = false;
            this.lblCaptionGodmother.Font = new DevExpress.Drawing.DXFont("Constantia", 14.25F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionGodmother.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(32)))), ((int)(((byte)(99)))));
            this.lblCaptionGodmother.LocationFloat = new DevExpress.Utils.PointFloat(584.32F, 576.69F);
            this.lblCaptionGodmother.Name = "lblCaptionGodmother";
            this.lblCaptionGodmother.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionGodmother.SizeF = new System.Drawing.SizeF(152.06F, 31.96F);
            this.lblCaptionGodmother.Text = "Godmother:";
            this.lblCaptionGodmother.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblCaptionGodmother.WordWrap = false;
            //
            // lblTextOfficiantSignature: the text "Officiant’s Signature"
            //
            this.lblTextOfficiantSignature.CanGrow = false;
            this.lblTextOfficiantSignature.Font = new DevExpress.Drawing.DXFont("Constantia", 12F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextOfficiantSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(36)))), ((int)(((byte)(32)))));
            this.lblTextOfficiantSignature.LocationFloat = new DevExpress.Utils.PointFloat(223.51F, 695.78F);
            this.lblTextOfficiantSignature.Name = "lblTextOfficiantSignature";
            this.lblTextOfficiantSignature.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextOfficiantSignature.SizeF = new System.Drawing.SizeF(195.21F, 27.4F);
            this.lblTextOfficiantSignature.Text = "Officiant\u2019s Signature";
            this.lblTextOfficiantSignature.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextOfficiantSignature.WordWrap = false;
            //
            // lblTextRepresentativeSignature: the text "Church Representative’s Signature"
            //
            this.lblTextRepresentativeSignature.CanGrow = false;
            this.lblTextRepresentativeSignature.Font = new DevExpress.Drawing.DXFont("Constantia", 11.75F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextRepresentativeSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(41)))), ((int)(((byte)(40)))), ((int)(((byte)(35)))));
            this.lblTextRepresentativeSignature.LocationFloat = new DevExpress.Utils.PointFloat(691.72F, 695.79F);
            this.lblTextRepresentativeSignature.Name = "lblTextRepresentativeSignature";
            this.lblTextRepresentativeSignature.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextRepresentativeSignature.SizeF = new System.Drawing.SizeF(318.51F, 26.64F);
            this.lblTextRepresentativeSignature.Text = "Church Representative\u2019s Signature";
            this.lblTextRepresentativeSignature.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextRepresentativeSignature.WordWrap = false;
            //
            // lblFullName: [FirstName] [MiddleName] [LastName], under "This Certifies That"
            //
            this.lblFullName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Trim(Concat([FirstName], Iif(IsNullOrEmpty([MiddleName]), \'\', Concat(\' \', [MiddleName])), Iif(IsNullOrEmpty([LastName]), \'\', Concat(\' \', [LastName]))))")});
            this.lblFullName.CanGrow = false;
            this.lblFullName.Font = new DevExpress.Drawing.DXFont("Georgia", 30.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblFullName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblFullName.LocationFloat = new DevExpress.Utils.PointFloat(304.43F, 290.73F);
            this.lblFullName.Name = "lblFullName";
            this.lblFullName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblFullName.SizeF = new System.Drawing.SizeF(560.15F, 66.97F);
            this.lblFullName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblFullName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblFullName.WordWrap = false;
            //
            // lblBaptismDate: "18th September 2003" on the Date of Baptism line
            //
            this.lblBaptismDate.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Concat(ToStr(GetDay([BaptismDate])), Iif(GetDay([BaptismDate]) >= 11 And GetDay([BaptismDate]) <= 13, \'th\', GetDay([BaptismDate]) % 10 = 1, \'st\', GetDay([BaptismDate]) % 10 = 2, \'nd\', GetDay([BaptismDate]) % 10 = 3, \'rd\', \'th\'), \' \', FormatString(\'{0:MMMM yyyy}\', [BaptismDate]))")});
            this.lblBaptismDate.CanGrow = false;
            this.lblBaptismDate.Font = new DevExpress.Drawing.DXFont("Georgia", 15F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblBaptismDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblBaptismDate.LocationFloat = new DevExpress.Utils.PointFloat(414.78F, 420.9F);
            this.lblBaptismDate.Name = "lblBaptismDate";
            this.lblBaptismDate.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblBaptismDate.SizeF = new System.Drawing.SizeF(372.92F, 28.92F);
            this.lblBaptismDate.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblBaptismDate.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblBaptismDate.WordWrap = false;
            //
            // lblChurch: the place of baptism, else the parish, on the Church line
            //
            this.lblChurch.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Iif(IsNullOrEmpty([Place]), [ParishName], [Place])")});
            this.lblChurch.CanGrow = false;
            this.lblChurch.Font = new DevExpress.Drawing.DXFont("Georgia", 15F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblChurch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblChurch.LocationFloat = new DevExpress.Utils.PointFloat(414.78F, 452.1F);
            this.lblChurch.Name = "lblChurch";
            this.lblChurch.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblChurch.SizeF = new System.Drawing.SizeF(372.92F, 28.92F);
            this.lblChurch.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblChurch.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblChurch.WordWrap = false;
            //
            // lblOfficiant: [MinisterName] on the Officiant line
            //
            this.lblOfficiant.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MinisterName]")});
            this.lblOfficiant.CanGrow = false;
            this.lblOfficiant.Font = new DevExpress.Drawing.DXFont("Georgia", 15F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblOfficiant.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblOfficiant.LocationFloat = new DevExpress.Utils.PointFloat(414.78F, 481.8F);
            this.lblOfficiant.Name = "lblOfficiant";
            this.lblOfficiant.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblOfficiant.SizeF = new System.Drawing.SizeF(372.92F, 28.92F);
            this.lblOfficiant.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblOfficiant.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblOfficiant.WordWrap = false;
            //
            // Left column: Date of Birth, Father's Name, Godfather
            //
            this.lblDateOfBirth.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[DateOfBirth]")});
            this.lblDateOfBirth.CanGrow = false;
            this.lblDateOfBirth.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblDateOfBirth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblDateOfBirth.LocationFloat = new DevExpress.Utils.PointFloat(344F, 519.4F);
            this.lblDateOfBirth.Name = "lblDateOfBirth";
            this.lblDateOfBirth.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblDateOfBirth.SizeF = new System.Drawing.SizeF(203.97F, 25.88F);
            this.lblDateOfBirth.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblDateOfBirth.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblDateOfBirth.TextFormatString = "{0:d MMMM yyyy}";
            this.lblDateOfBirth.WordWrap = false;
            this.lblFather.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[FatherName]")});
            this.lblFather.CanGrow = false;
            this.lblFather.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblFather.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblFather.LocationFloat = new DevExpress.Utils.PointFloat(344F, 546.8F);
            this.lblFather.Name = "lblFather";
            this.lblFather.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblFather.SizeF = new System.Drawing.SizeF(203.97F, 25.88F);
            this.lblFather.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblFather.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblFather.WordWrap = false;
            this.lblGodfather.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[GodfatherName]")});
            this.lblGodfather.CanGrow = false;
            this.lblGodfather.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblGodfather.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblGodfather.LocationFloat = new DevExpress.Utils.PointFloat(344F, 573.5F);
            this.lblGodfather.Name = "lblGodfather";
            this.lblGodfather.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblGodfather.SizeF = new System.Drawing.SizeF(203.97F, 25.88F);
            this.lblGodfather.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblGodfather.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblGodfather.WordWrap = false;
            //
            // Right column: Place of Birth, Mother's Name, Godmother
            //
            this.lblPlaceOfBirth.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[PlaceOfBirth]")});
            this.lblPlaceOfBirth.CanGrow = false;
            this.lblPlaceOfBirth.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblPlaceOfBirth.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblPlaceOfBirth.LocationFloat = new DevExpress.Utils.PointFloat(761.07F, 519.4F);
            this.lblPlaceOfBirth.Name = "lblPlaceOfBirth";
            this.lblPlaceOfBirth.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblPlaceOfBirth.SizeF = new System.Drawing.SizeF(213.1F, 25.88F);
            this.lblPlaceOfBirth.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblPlaceOfBirth.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblPlaceOfBirth.WordWrap = false;
            this.lblMother.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MotherName]")});
            this.lblMother.CanGrow = false;
            this.lblMother.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblMother.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblMother.LocationFloat = new DevExpress.Utils.PointFloat(761.07F, 546.8F);
            this.lblMother.Name = "lblMother";
            this.lblMother.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblMother.SizeF = new System.Drawing.SizeF(213.1F, 25.88F);
            this.lblMother.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblMother.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblMother.WordWrap = false;
            this.lblGodmother.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[GodmotherName]")});
            this.lblGodmother.CanGrow = false;
            this.lblGodmother.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblGodmother.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblGodmother.LocationFloat = new DevExpress.Utils.PointFloat(761.07F, 573.5F);
            this.lblGodmother.Name = "lblGodmother";
            this.lblGodmother.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblGodmother.SizeF = new System.Drawing.SizeF(213.1F, 25.88F);
            this.lblGodmother.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleLeft;
            this.lblGodmother.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblGodmother.WordWrap = false;
            //
            // lblOfficiantSignature: [MinisterName] in handwriting over "Officiant's Signature"
            //
            this.lblOfficiantSignature.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MinisterName]")});
            this.lblOfficiantSignature.CanGrow = false;
            this.lblOfficiantSignature.Font = new DevExpress.Drawing.DXFont("Segoe Script", 13F);
            this.lblOfficiantSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(45)))), ((int)(((byte)(140)))));
            this.lblOfficiantSignature.LocationFloat = new DevExpress.Utils.PointFloat(171.24F, 646.91F);
            this.lblOfficiantSignature.Name = "lblOfficiantSignature";
            this.lblOfficiantSignature.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblOfficiantSignature.SizeF = new System.Drawing.SizeF(296.82F, 41.86F);
            this.lblOfficiantSignature.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblOfficiantSignature.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblOfficiantSignature.WordWrap = false;
            //
            // lblRepresentativeSignature: [PastorName] in handwriting over "Church Representative's Signature"
            //
            this.lblRepresentativeSignature.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[PastorName]")});
            this.lblRepresentativeSignature.CanGrow = false;
            this.lblRepresentativeSignature.Font = new DevExpress.Drawing.DXFont("Segoe Script", 13F);
            this.lblRepresentativeSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(45)))), ((int)(((byte)(140)))));
            this.lblRepresentativeSignature.LocationFloat = new DevExpress.Utils.PointFloat(700.18F, 646.91F);
            this.lblRepresentativeSignature.Name = "lblRepresentativeSignature";
            this.lblRepresentativeSignature.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblRepresentativeSignature.SizeF = new System.Drawing.SizeF(300.62F, 41.86F);
            this.lblRepresentativeSignature.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblRepresentativeSignature.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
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
            this.lblSealCity.CanGrow = false;
            this.lblSealCity.Font = new DevExpress.Drawing.DXFont("Georgia", 10F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblSealCity.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblSealCity.LocationFloat = new DevExpress.Utils.PointFloat(532.75F, 733.67F);
            this.lblSealCity.Name = "lblSealCity";
            this.lblSealCity.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblSealCity.SizeF = new System.Drawing.SizeF(103.5F, 18.27F);
            this.lblSealCity.TextAlignment = DevExpress.XtraPrinting.TextAlignment.MiddleCenter;
            this.lblSealCity.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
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
            // BaptismCertificateReport: A4 landscape, no margins; the watermark is the frame artwork (the parchment, the blue and gold frame, the cross with laurels, the dove, the lily, the baptismal font, the seal with the church),
            // zoomed to the page width and pinned to the top; the cream page colour fills the strip below it (position rule: report units = artwork pixels x 0.761)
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
    private XRPictureBox picTitleArt;
    private XRPictureBox picNameScrollLeft;
    private XRPictureBox picNameScrollRight;
    private XRPictureBox picSignatureOrnament;
    private XRLine linFullName;
    private XRLine linMatthewLeft;
    private XRLine linMatthewRight;
    private XRLine linBaptismDate;
    private XRLine linChurch;
    private XRLine linOfficiant;
    private XRLine linColumnDivider;
    private XRLine linDateOfBirth;
    private XRLine linPlaceOfBirth;
    private XRLine linFather;
    private XRLine linMother;
    private XRLine linGodfather;
    private XRLine linGodmother;
    private XRLine linOfficiantSignature;
    private XRLine linRepresentativeSignature;
    private XRLabel lblTextCertifiesThat;
    private XRLabel lblTextBaptizedIn;
    private XRLabel lblTextMatthew;
    private XRLabel lblCaptionDateOfBaptism;
    private XRLabel lblCaptionChurch;
    private XRLabel lblCaptionOfficiant;
    private XRLabel lblCaptionDateOfBirth;
    private XRLabel lblCaptionFatherName;
    private XRLabel lblCaptionGodfather;
    private XRLabel lblCaptionPlaceOfBirth;
    private XRLabel lblCaptionMotherName;
    private XRLabel lblCaptionGodmother;
    private XRLabel lblTextOfficiantSignature;
    private XRLabel lblTextRepresentativeSignature;
}
