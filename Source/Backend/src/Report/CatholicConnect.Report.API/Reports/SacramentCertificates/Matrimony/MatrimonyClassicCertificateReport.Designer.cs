namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Matrimony;

partial class MatrimonyClassicCertificateReport {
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MatrimonyClassicCertificateReport));
            this.topMarginBand1 = new DevExpress.XtraReports.UI.TopMarginBand();
            this.detailBand1 = new DevExpress.XtraReports.UI.DetailBand();
            this.picPastorSignature = new DevExpress.XtraReports.UI.XRPictureBox();
            this.picParishLogo = new DevExpress.XtraReports.UI.XRPictureBox();
            this.picNotationsFrame = new DevExpress.XtraReports.UI.XRPictureBox();
            this.picTitleArt = new DevExpress.XtraReports.UI.XRPictureBox();
            this.linTitleLeft = new DevExpress.XtraReports.UI.XRLine();
            this.linTitleRight = new DevExpress.XtraReports.UI.XRLine();
            this.linGroomName = new DevExpress.XtraReports.UI.XRLine();
            this.linBrideName = new DevExpress.XtraReports.UI.XRLine();
            this.linMarriageDate = new DevExpress.XtraReports.UI.XRLine();
            this.linPlace = new DevExpress.XtraReports.UI.XRLine();
            this.linFirstWitness = new DevExpress.XtraReports.UI.XRLine();
            this.linSecondWitness = new DevExpress.XtraReports.UI.XRLine();
            this.linMinister = new DevExpress.XtraReports.UI.XRLine();
            this.linNotationsFirst = new DevExpress.XtraReports.UI.XRLine();
            this.linNotationsSecond = new DevExpress.XtraReports.UI.XRLine();
            this.linBookNumber = new DevExpress.XtraReports.UI.XRLine();
            this.linBookPage = new DevExpress.XtraReports.UI.XRLine();
            this.linEntryNumber = new DevExpress.XtraReports.UI.XRLine();
            this.linCertificateNumber = new DevExpress.XtraReports.UI.XRLine();
            this.linIssueDate = new DevExpress.XtraReports.UI.XRLine();
            this.linSignature = new DevExpress.XtraReports.UI.XRLine();
            this.linBookDivider = new DevExpress.XtraReports.UI.XRLine();
            this.linPageDivider = new DevExpress.XtraReports.UI.XRLine();
            this.linEntryDivider = new DevExpress.XtraReports.UI.XRLine();
            this.linCertificateDivider = new DevExpress.XtraReports.UI.XRLine();
            this.linSignatureDivider = new DevExpress.XtraReports.UI.XRLine();
            this.lblTextCertifyThat = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextAnd = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextUnitedIn = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextCatholicChurch = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextOn = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextAt = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextPresence = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionFirstWitness = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionSecondWitness = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextBy = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionNotations = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionBookNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionBookPage = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionEntryNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionCertificateNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionIssueDate = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionSignature = new DevExpress.XtraReports.UI.XRLabel();
            this.lblGroomName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblBrideName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblMarriageDate = new DevExpress.XtraReports.UI.XRLabel();
            this.lblPlace = new DevExpress.XtraReports.UI.XRLabel();
            this.lblFirstWitnessName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblSecondWitnessName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblMinisterName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblNotations = new DevExpress.XtraReports.UI.XRLabel();
            this.lblNotationsContinued = new DevExpress.XtraReports.UI.XRLabel();
            this.lblBookNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblBookPage = new DevExpress.XtraReports.UI.XRLabel();
            this.lblEntryNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCertificateNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblIssueDate = new DevExpress.XtraReports.UI.XRLabel();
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
            // detailBand1: one certificate per row, a page each. The watermark is only the artwork that cannot be drawn (the black ornate frame, the cross with the rings and lilies, the round seal ornament);
            // the title and the Notations frame are pictures, and every caption, sentence, rule and divider is a report control, so each can be moved or edited here.
            // The bound value labels (lbl...Name, lbl...Date, ...) sit on the rules; the signature line is left blank.
            //
            this.detailBand1.Controls.AddRange(new DevExpress.XtraReports.UI.XRControl[] {
            this.lblGroomName,
            this.lblBrideName,
            this.lblMarriageDate,
            this.lblPlace,
            this.lblFirstWitnessName,
            this.lblSecondWitnessName,
            this.lblMinisterName,
            this.lblNotations,
            this.lblNotationsContinued,
            this.lblBookNumber,
            this.lblBookPage,
            this.lblEntryNumber,
            this.lblCertificateNumber,
            this.lblIssueDate,
            this.lblCaptionSignature,
            this.lblCaptionIssueDate,
            this.lblCaptionCertificateNumber,
            this.lblCaptionEntryNumber,
            this.lblCaptionBookPage,
            this.lblCaptionBookNumber,
            this.lblCaptionNotations,
            this.lblTextBy,
            this.lblCaptionSecondWitness,
            this.lblCaptionFirstWitness,
            this.lblTextPresence,
            this.lblTextAt,
            this.lblTextOn,
            this.lblTextCatholicChurch,
            this.lblTextUnitedIn,
            this.lblTextAnd,
            this.lblTextCertifyThat,
            this.linSignatureDivider,
            this.linCertificateDivider,
            this.linEntryDivider,
            this.linPageDivider,
            this.linBookDivider,
            this.linSignature,
            this.linIssueDate,
            this.linCertificateNumber,
            this.linEntryNumber,
            this.linBookPage,
            this.linBookNumber,
            this.linNotationsSecond,
            this.linNotationsFirst,
            this.linMinister,
            this.linSecondWitness,
            this.linFirstWitness,
            this.linPlace,
            this.linMarriageDate,
            this.linBrideName,
            this.linGroomName,
            this.linTitleRight,
            this.linTitleLeft,
            this.picTitleArt,
            this.picNotationsFrame,
            this.picPastorSignature,
            this.picParishLogo});
            this.detailBand1.HeightF = 1169F;
            this.detailBand1.Name = "detailBand1";
            this.detailBand1.PageBreak = DevExpress.XtraReports.UI.PageBreak.AfterBandExceptLastEntry;
            //
            // picPastorSignature: the parish priest's signature, on the Signature Of Pastor line, under its caption (bound to PastorSignature; nothing is drawn when there is none)
            //
            this.picPastorSignature.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "ImageSource", "[PastorSignature]")});
            this.picPastorSignature.ImageAlignment = DevExpress.XtraPrinting.ImageAlignment.MiddleCenter;
            this.picPastorSignature.LocationFloat = new DevExpress.Utils.PointFloat(450F, 1016F);
            this.picPastorSignature.Name = "picPastorSignature";
            this.picPastorSignature.SizeF = new System.Drawing.SizeF(200F, 38F);
            this.picPastorSignature.Sizing = DevExpress.XtraPrinting.ImageSizeMode.ZoomImage;
            //
            // picParishLogo: the parish logo, top left, under the corner ornament (bound to ParishLogo; nothing is drawn when there is none)
            //
            this.picParishLogo.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "ImageSource", "[ParishLogo]")});
            this.picParishLogo.ImageAlignment = DevExpress.XtraPrinting.ImageAlignment.MiddleCenter;
            this.picParishLogo.LocationFloat = new DevExpress.Utils.PointFloat(48F, 172F);
            this.picParishLogo.Name = "picParishLogo";
            this.picParishLogo.SizeF = new System.Drawing.SizeF(72F, 72F);
            this.picParishLogo.Sizing = DevExpress.XtraPrinting.ImageSizeMode.ZoomImage;
            //
            // picNotationsFrame: the double-lined Notations frame with its banner and laurel sprigs (a picture; the caption and the two rules inside it are controls)
            //
            this.picNotationsFrame.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("picNotationsFrame.ImageSource"));
            this.picNotationsFrame.LocationFloat = new DevExpress.Utils.PointFloat(53.35F, 760.01F);
            this.picNotationsFrame.Name = "picNotationsFrame";
            this.picNotationsFrame.SizeF = new System.Drawing.SizeF(722.64F, 137.9F);
            this.picNotationsFrame.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // picTitleArt: the title CERTIFICATE OF MATRIMONY with the flourish under it (a picture: the spaced and engraved capitals cannot be drawn with a font; the side rules are controls)
            //
            this.picTitleArt.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("picTitleArt.ImageSource"));
            this.picTitleArt.LocationFloat = new DevExpress.Utils.PointFloat(139.66F, 205.28F);
            this.picTitleArt.Name = "picTitleArt";
            this.picTitleArt.SizeF = new System.Drawing.SizeF(546.89F, 137.11F);
            this.picTitleArt.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // linTitleLeft: the rule left of "CERTIFICATE OF"
            //
            this.linTitleLeft.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(36)))));
            this.linTitleLeft.LineWidth = 2.4F;
            this.linTitleLeft.LocationFloat = new DevExpress.Utils.PointFloat(127.89F, 218.34F);
            this.linTitleLeft.Name = "linTitleLeft";
            this.linTitleLeft.SizeF = new System.Drawing.SizeF(93.37F, 6F);
            //
            // linTitleRight: the rule right of "CERTIFICATE OF"
            //
            this.linTitleRight.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(36)))));
            this.linTitleRight.LineWidth = 2.4F;
            this.linTitleRight.LocationFloat = new DevExpress.Utils.PointFloat(604.95F, 218.34F);
            this.linTitleRight.Name = "linTitleRight";
            this.linTitleRight.SizeF = new System.Drawing.SizeF(93.37F, 6F);
            //
            // linGroomName: a printed rule
            //
            this.linGroomName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linGroomName.LineWidth = 1.88F;
            this.linGroomName.LocationFloat = new DevExpress.Utils.PointFloat(64.34F, 431.85F);
            this.linGroomName.Name = "linGroomName";
            this.linGroomName.SizeF = new System.Drawing.SizeF(306.01F, 6F);
            //
            // linBrideName: a printed rule
            //
            this.linBrideName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linBrideName.LineWidth = 1.88F;
            this.linBrideName.LocationFloat = new DevExpress.Utils.PointFloat(452.73F, 431.85F);
            this.linBrideName.Name = "linBrideName";
            this.linBrideName.SizeF = new System.Drawing.SizeF(309.93F, 6F);
            //
            // linMarriageDate: a printed rule
            //
            this.linMarriageDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linMarriageDate.LineWidth = 1.88F;
            this.linMarriageDate.LocationFloat = new DevExpress.Utils.PointFloat(172.62F, 546.24F);
            this.linMarriageDate.Name = "linMarriageDate";
            this.linMarriageDate.SizeF = new System.Drawing.SizeF(520.99F, 6F);
            //
            // linPlace: a printed rule
            //
            this.linPlace.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linPlace.LineWidth = 1.88F;
            this.linPlace.LocationFloat = new DevExpress.Utils.PointFloat(172.62F, 592.47F);
            this.linPlace.Name = "linPlace";
            this.linPlace.SizeF = new System.Drawing.SizeF(520.99F, 6F);
            //
            // linFirstWitness: a printed rule
            //
            this.linFirstWitness.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linFirstWitness.LineWidth = 1.88F;
            this.linFirstWitness.LocationFloat = new DevExpress.Utils.PointFloat(81.6F, 668.08F);
            this.linFirstWitness.Name = "linFirstWitness";
            this.linFirstWitness.SizeF = new System.Drawing.SizeF(301.3F, 6F);
            //
            // linSecondWitness: a printed rule
            //
            this.linSecondWitness.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linSecondWitness.LineWidth = 1.88F;
            this.linSecondWitness.LocationFloat = new DevExpress.Utils.PointFloat(444.89F, 668.08F);
            this.linSecondWitness.Name = "linSecondWitness";
            this.linSecondWitness.SizeF = new System.Drawing.SizeF(302.08F, 6F);
            //
            // linMinister: a printed rule
            //
            this.linMinister.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linMinister.LineWidth = 1.88F;
            this.linMinister.LocationFloat = new DevExpress.Utils.PointFloat(185.96F, 730.76F);
            this.linMinister.Name = "linMinister";
            this.linMinister.SizeF = new System.Drawing.SizeF(494.32F, 6F);
            //
            // linNotationsFirst: a printed rule
            //
            this.linNotationsFirst.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linNotationsFirst.LineWidth = 1.88F;
            this.linNotationsFirst.LocationFloat = new DevExpress.Utils.PointFloat(88.66F, 831.44F);
            this.linNotationsFirst.Name = "linNotationsFirst";
            this.linNotationsFirst.SizeF = new System.Drawing.SizeF(649.67F, 6F);
            //
            // linNotationsSecond: a printed rule
            //
            this.linNotationsSecond.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linNotationsSecond.LineWidth = 1.88F;
            this.linNotationsSecond.LocationFloat = new DevExpress.Utils.PointFloat(88.66F, 862.78F);
            this.linNotationsSecond.Name = "linNotationsSecond";
            this.linNotationsSecond.SizeF = new System.Drawing.SizeF(650.46F, 6F);
            //
            // linBookNumber: a printed rule
            //
            this.linBookNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linBookNumber.LineWidth = 1.88F;
            this.linBookNumber.LocationFloat = new DevExpress.Utils.PointFloat(67.48F, 942.7F);
            this.linBookNumber.Name = "linBookNumber";
            this.linBookNumber.SizeF = new System.Drawing.SizeF(99.65F, 6F);
            //
            // linBookPage: a printed rule
            //
            this.linBookPage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linBookPage.LineWidth = 1.88F;
            this.linBookPage.LocationFloat = new DevExpress.Utils.PointFloat(198.51F, 942.7F);
            this.linBookPage.Name = "linBookPage";
            this.linBookPage.SizeF = new System.Drawing.SizeF(103.57F, 6F);
            //
            // linEntryNumber: a printed rule
            //
            this.linEntryNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linEntryNumber.LineWidth = 1.88F;
            this.linEntryNumber.LocationFloat = new DevExpress.Utils.PointFloat(333.47F, 942.7F);
            this.linEntryNumber.Name = "linEntryNumber";
            this.linEntryNumber.SizeF = new System.Drawing.SizeF(102F, 6F);
            //
            // linCertificateNumber: a printed rule
            //
            this.linCertificateNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linCertificateNumber.LineWidth = 1.88F;
            this.linCertificateNumber.LocationFloat = new DevExpress.Utils.PointFloat(466.85F, 942.7F);
            this.linCertificateNumber.Name = "linCertificateNumber";
            this.linCertificateNumber.SizeF = new System.Drawing.SizeF(141.23F, 6F);
            //
            // linIssueDate: a printed rule
            //
            this.linIssueDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linIssueDate.LineWidth = 1.88F;
            this.linIssueDate.LocationFloat = new DevExpress.Utils.PointFloat(639.47F, 942.7F);
            this.linIssueDate.Name = "linIssueDate";
            this.linIssueDate.SizeF = new System.Drawing.SizeF(120.83F, 6F);
            //
            // linSignature: a printed rule
            //
            this.linSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(130)))), ((int)(((byte)(130)))));
            this.linSignature.LineWidth = 1.88F;
            this.linSignature.LocationFloat = new DevExpress.Utils.PointFloat(360.15F, 1044.56F);
            this.linSignature.Name = "linSignature";
            this.linSignature.SizeF = new System.Drawing.SizeF(382.11F, 6F);
            //
            // linBookDivider: a printed divider
            //
            this.linBookDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(36)))));
            this.linBookDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linBookDivider.LineWidth = 1.9F;
            this.linBookDivider.LocationFloat = new DevExpress.Utils.PointFloat(179.03F, 919.84F);
            this.linBookDivider.Name = "linBookDivider";
            this.linBookDivider.SizeF = new System.Drawing.SizeF(6F, 28.21F);
            //
            // linPageDivider: a printed divider
            //
            this.linPageDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(36)))));
            this.linPageDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linPageDivider.LineWidth = 1.9F;
            this.linPageDivider.LocationFloat = new DevExpress.Utils.PointFloat(314.38F, 919.84F);
            this.linPageDivider.Name = "linPageDivider";
            this.linPageDivider.SizeF = new System.Drawing.SizeF(6F, 28.21F);
            //
            // linEntryDivider: a printed divider
            //
            this.linEntryDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(36)))));
            this.linEntryDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linEntryDivider.LineWidth = 1.9F;
            this.linEntryDivider.LocationFloat = new DevExpress.Utils.PointFloat(447.38F, 919.84F);
            this.linEntryDivider.Name = "linEntryDivider";
            this.linEntryDivider.SizeF = new System.Drawing.SizeF(6F, 28.21F);
            //
            // linCertificateDivider: a printed divider
            //
            this.linCertificateDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(36)))));
            this.linCertificateDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linCertificateDivider.LineWidth = 1.9F;
            this.linCertificateDivider.LocationFloat = new DevExpress.Utils.PointFloat(620.39F, 919.84F);
            this.linCertificateDivider.Name = "linCertificateDivider";
            this.linCertificateDivider.SizeF = new System.Drawing.SizeF(6F, 28.21F);
            //
            // linSignatureDivider: the divider between the seal ornament and the signature
            //
            this.linSignatureDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(36)))));
            this.linSignatureDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linSignatureDivider.LineWidth = 2F;
            this.linSignatureDivider.LocationFloat = new DevExpress.Utils.PointFloat(328.9F, 975.47F);
            this.linSignatureDivider.Name = "linSignatureDivider";
            this.linSignatureDivider.SizeF = new System.Drawing.SizeF(6F, 141.82F);
            //
            // lblTextCertifyThat: the text "This is to certify that"
            //
            this.lblTextCertifyThat.CanGrow = false;
            this.lblTextCertifyThat.Font = new DevExpress.Drawing.DXFont("Sitka Text", 16.75F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextCertifyThat.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblTextCertifyThat.LocationFloat = new DevExpress.Utils.PointFloat(270.12F, 358.31F);
            this.lblTextCertifyThat.Name = "lblTextCertifyThat";
            this.lblTextCertifyThat.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextCertifyThat.SizeF = new System.Drawing.SizeF(287.54F, 31.08F);
            this.lblTextCertifyThat.Text = "This is to certify that";
            this.lblTextCertifyThat.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextCertifyThat.WordWrap = false;
            //
            // lblTextAnd: the word "and" between the two names
            //
            this.lblTextAnd.CanGrow = false;
            this.lblTextAnd.Font = new DevExpress.Drawing.DXFont("Sitka Text", 16.75F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextAnd.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblTextAnd.LocationFloat = new DevExpress.Utils.PointFloat(362.31F, 411.59F);
            this.lblTextAnd.Name = "lblTextAnd";
            this.lblTextAnd.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextAnd.SizeF = new System.Drawing.SizeF(99.23F, 31.08F);
            this.lblTextAnd.Text = "and";
            this.lblTextAnd.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextAnd.WordWrap = false;
            //
            // lblTextUnitedIn: the first line of the sentence "were united in Holy Matrimony according to the Rite of the"
            //
            this.lblTextUnitedIn.CanGrow = false;
            this.lblTextUnitedIn.Font = new DevExpress.Drawing.DXFont("Sitka Text", 15.5F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextUnitedIn.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblTextUnitedIn.LocationFloat = new DevExpress.Utils.PointFloat(93.97F, 461.05F);
            this.lblTextUnitedIn.Name = "lblTextUnitedIn";
            this.lblTextUnitedIn.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextUnitedIn.SizeF = new System.Drawing.SizeF(642.2F, 28.91F);
            this.lblTextUnitedIn.Text = "were united in Holy Matrimony according to the Rite of the";
            this.lblTextUnitedIn.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextUnitedIn.WordWrap = false;
            //
            // lblTextCatholicChurch: the second line of the sentence, "Roman Catholic Church"
            //
            this.lblTextCatholicChurch.CanGrow = false;
            this.lblTextCatholicChurch.Font = new DevExpress.Drawing.DXFont("Sitka Text", 15.5F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextCatholicChurch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblTextCatholicChurch.LocationFloat = new DevExpress.Utils.PointFloat(260.31F, 490.82F);
            this.lblTextCatholicChurch.Name = "lblTextCatholicChurch";
            this.lblTextCatholicChurch.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextCatholicChurch.SizeF = new System.Drawing.SizeF(310.3F, 28.91F);
            this.lblTextCatholicChurch.Text = "Roman Catholic Church";
            this.lblTextCatholicChurch.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextCatholicChurch.WordWrap = false;
            //
            // lblTextOn: the word "on" before the date line
            //
            this.lblTextOn.CanGrow = false;
            this.lblTextOn.Font = new DevExpress.Drawing.DXFont("Sitka Text", 15.5F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextOn.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblTextOn.LocationFloat = new DevExpress.Utils.PointFloat(135.53F, 532.35F);
            this.lblTextOn.Name = "lblTextOn";
            this.lblTextOn.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextOn.SizeF = new System.Drawing.SizeF(82.75F, 28.91F);
            this.lblTextOn.Text = "on";
            this.lblTextOn.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblTextOn.WordWrap = false;
            //
            // lblTextAt: the word "at" before the place line
            //
            this.lblTextAt.CanGrow = false;
            this.lblTextAt.Font = new DevExpress.Drawing.DXFont("Sitka Text", 15.5F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextAt.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblTextAt.LocationFloat = new DevExpress.Utils.PointFloat(134.74F, 578.57F);
            this.lblTextAt.Name = "lblTextAt";
            this.lblTextAt.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextAt.SizeF = new System.Drawing.SizeF(80.4F, 28.91F);
            this.lblTextAt.Text = "at";
            this.lblTextAt.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblTextAt.WordWrap = false;
            //
            // lblTextPresence: the text "in the presence of" above the witnesses
            //
            this.lblTextPresence.CanGrow = false;
            this.lblTextPresence.Font = new DevExpress.Drawing.DXFont("Sitka Text", 15.5F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextPresence.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblTextPresence.LocationFloat = new DevExpress.Utils.PointFloat(299.54F, 613.83F);
            this.lblTextPresence.Name = "lblTextPresence";
            this.lblTextPresence.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextPresence.SizeF = new System.Drawing.SizeF(232.62F, 28.91F);
            this.lblTextPresence.Text = "in the presence of";
            this.lblTextPresence.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextPresence.WordWrap = false;
            //
            // lblCaptionFirstWitness: the caption "WITNESS 1" under its line
            //
            this.lblCaptionFirstWitness.CanGrow = false;
            this.lblCaptionFirstWitness.Font = new DevExpress.Drawing.DXFont("Sitka Text", 10.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionFirstWitness.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionFirstWitness.LocationFloat = new DevExpress.Utils.PointFloat(161.45F, 679.26F);
            this.lblCaptionFirstWitness.Name = "lblCaptionFirstWitness";
            this.lblCaptionFirstWitness.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionFirstWitness.SizeF = new System.Drawing.SizeF(143.96F, 20.23F);
            this.lblCaptionFirstWitness.Text = "WITNESS 1";
            this.lblCaptionFirstWitness.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionFirstWitness.WordWrap = false;
            //
            // lblCaptionSecondWitness: the caption "WITNESS 2" under its line
            //
            this.lblCaptionSecondWitness.CanGrow = false;
            this.lblCaptionSecondWitness.Font = new DevExpress.Drawing.DXFont("Sitka Text", 10.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionSecondWitness.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionSecondWitness.LocationFloat = new DevExpress.Utils.PointFloat(525.91F, 679.26F);
            this.lblCaptionSecondWitness.Name = "lblCaptionSecondWitness";
            this.lblCaptionSecondWitness.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionSecondWitness.SizeF = new System.Drawing.SizeF(145.52F, 20.23F);
            this.lblCaptionSecondWitness.Text = "WITNESS 2";
            this.lblCaptionSecondWitness.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionSecondWitness.WordWrap = false;
            //
            // lblTextBy: the word "by" before the minister line
            //
            this.lblTextBy.CanGrow = false;
            this.lblTextBy.Font = new DevExpress.Drawing.DXFont("Sitka Text", 15.5F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextBy.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblTextBy.LocationFloat = new DevExpress.Utils.PointFloat(148.86F, 717.26F);
            this.lblTextBy.Name = "lblTextBy";
            this.lblTextBy.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextBy.SizeF = new System.Drawing.SizeF(83.54F, 28.91F);
            this.lblTextBy.Text = "by";
            this.lblTextBy.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopLeft;
            this.lblTextBy.WordWrap = false;
            //
            // lblCaptionNotations: the word NOTATIONS in the banner of the Notations frame (spaced like the engraved capitals)
            //
            this.lblCaptionNotations.CanGrow = false;
            this.lblCaptionNotations.Font = new DevExpress.Drawing.DXFont("Sitka Text", 13.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionNotations.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionNotations.LocationFloat = new DevExpress.Utils.PointFloat(306.61F, 773.83F);
            this.lblCaptionNotations.Name = "lblCaptionNotations";
            this.lblCaptionNotations.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionNotations.SizeF = new System.Drawing.SizeF(213F, 25.44F);
            this.lblCaptionNotations.Text = "N O T A T I O N S";
            this.lblCaptionNotations.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionNotations.WordWrap = false;
            //
            // lblCaptionBookNumber: the caption "BOOK NO."
            //
            this.lblCaptionBookNumber.CanGrow = false;
            this.lblCaptionBookNumber.Font = new DevExpress.Drawing.DXFont("Sitka Text", 10.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionBookNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionBookNumber.LocationFloat = new DevExpress.Utils.PointFloat(54.35F, 912.75F);
            this.lblCaptionBookNumber.Name = "lblCaptionBookNumber";
            this.lblCaptionBookNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionBookNumber.SizeF = new System.Drawing.SizeF(126.69F, 20.23F);
            this.lblCaptionBookNumber.Text = "BOOK NO.";
            this.lblCaptionBookNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionBookNumber.WordWrap = false;
            //
            // lblCaptionBookPage: the caption "PAGE NO."
            //
            this.lblCaptionBookPage.CanGrow = false;
            this.lblCaptionBookPage.Font = new DevExpress.Drawing.DXFont("Sitka Text", 10.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionBookPage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionBookPage.LocationFloat = new DevExpress.Utils.PointFloat(190.48F, 912.75F);
            this.lblCaptionBookPage.Name = "lblCaptionBookPage";
            this.lblCaptionBookPage.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionBookPage.SizeF = new System.Drawing.SizeF(121.99F, 20.23F);
            this.lblCaptionBookPage.Text = "PAGE NO.";
            this.lblCaptionBookPage.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionBookPage.WordWrap = false;
            //
            // lblCaptionEntryNumber: the caption "ENTRY NO."
            //
            this.lblCaptionEntryNumber.CanGrow = false;
            this.lblCaptionEntryNumber.Font = new DevExpress.Drawing.DXFont("Sitka Text", 10.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionEntryNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionEntryNumber.LocationFloat = new DevExpress.Utils.PointFloat(318.38F, 912.75F);
            this.lblCaptionEntryNumber.Name = "lblCaptionEntryNumber";
            this.lblCaptionEntryNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionEntryNumber.SizeF = new System.Drawing.SizeF(132.19F, 20.23F);
            this.lblCaptionEntryNumber.Text = "ENTRY NO.";
            this.lblCaptionEntryNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionEntryNumber.WordWrap = false;
            //
            // lblCaptionCertificateNumber: the caption "CERTIFICATE NO."
            //
            this.lblCaptionCertificateNumber.CanGrow = false;
            this.lblCaptionCertificateNumber.Font = new DevExpress.Drawing.DXFont("Sitka Text", 10.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionCertificateNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionCertificateNumber.LocationFloat = new DevExpress.Utils.PointFloat(448.62F, 912.75F);
            this.lblCaptionCertificateNumber.Name = "lblCaptionCertificateNumber";
            this.lblCaptionCertificateNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionCertificateNumber.SizeF = new System.Drawing.SizeF(176.91F, 20.23F);
            this.lblCaptionCertificateNumber.Text = "CERTIFICATE NO.";
            this.lblCaptionCertificateNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionCertificateNumber.WordWrap = false;
            //
            // lblCaptionIssueDate: the caption "DATE OF ISSUE"
            //
            this.lblCaptionIssueDate.CanGrow = false;
            this.lblCaptionIssueDate.Font = new DevExpress.Drawing.DXFont("Sitka Text", 10.5F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionIssueDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionIssueDate.LocationFloat = new DevExpress.Utils.PointFloat(621.24F, 912.75F);
            this.lblCaptionIssueDate.Name = "lblCaptionIssueDate";
            this.lblCaptionIssueDate.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionIssueDate.SizeF = new System.Drawing.SizeF(159.65F, 20.23F);
            this.lblCaptionIssueDate.Text = "DATE OF ISSUE";
            this.lblCaptionIssueDate.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionIssueDate.WordWrap = false;
            //
            // lblCaptionSignature: the caption "SIGNATURE OF PASTOR" (was "SIGNATURE OF OFFICIANT" until 2026-12-02, owner decision: the line carries the parish priest's signature, picPastorSignature)
            //
            this.lblCaptionSignature.CanGrow = false;
            this.lblCaptionSignature.Font = new DevExpress.Drawing.DXFont("Sitka Text", 11F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(28)))), ((int)(((byte)(28)))), ((int)(((byte)(30)))));
            this.lblCaptionSignature.LocationFloat = new DevExpress.Utils.PointFloat(412.53F, 995.76F);
            this.lblCaptionSignature.Name = "lblCaptionSignature";
            this.lblCaptionSignature.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionSignature.SizeF = new System.Drawing.SizeF(273.42F, 21.1F);
            this.lblCaptionSignature.Text = "SIGNATURE OF PASTOR";
            this.lblCaptionSignature.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionSignature.WordWrap = false;
            //
            // lblGroomName: the groom's full name on the first line after "This is to certify that"
            //
            this.lblGroomName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Trim(Concat([GroomFirstName], Iif(IsNullOrEmpty([GroomMiddleName]), \'\', Concat(\' \', [GroomMiddleName])), Iif(IsNullOrEmpty([GroomLastName]), \'\', Concat(\' \', [GroomLastName]))))")});
            this.lblGroomName.CanGrow = false;
            this.lblGroomName.Font = new DevExpress.Drawing.DXFont("Georgia", 14F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblGroomName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblGroomName.LocationFloat = new DevExpress.Utils.PointFloat(64.34F, 408.41F);
            this.lblGroomName.Name = "lblGroomName";
            this.lblGroomName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblGroomName.SizeF = new System.Drawing.SizeF(305.22F, 24.09F);
            this.lblGroomName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblGroomName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblGroomName.WordWrap = false;
            //
            // lblBrideName: the bride's full name on the line after "and"
            //
            this.lblBrideName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Trim(Concat([BrideFirstName], Iif(IsNullOrEmpty([BrideMiddleName]), \'\', Concat(\' \', [BrideMiddleName])), Iif(IsNullOrEmpty([BrideLastName]), \'\', Concat(\' \', [BrideLastName]))))")});
            this.lblBrideName.CanGrow = false;
            this.lblBrideName.Font = new DevExpress.Drawing.DXFont("Georgia", 14F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblBrideName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblBrideName.LocationFloat = new DevExpress.Utils.PointFloat(452.73F, 408.41F);
            this.lblBrideName.Name = "lblBrideName";
            this.lblBrideName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblBrideName.SizeF = new System.Drawing.SizeF(309.14F, 24.09F);
            this.lblBrideName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblBrideName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblBrideName.WordWrap = false;
            //
            // lblMarriageDate: "12th May 2019" on the "on" line
            //
            this.lblMarriageDate.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Concat(ToStr(GetDay([MarriageDate])), Iif(GetDay([MarriageDate]) >= 11 And GetDay([MarriageDate]) <= 13, \'th\', GetDay([MarriageDate]) % 10 = 1, \'st\', GetDay([MarriageDate]) % 10 = 2, \'nd\', GetDay([MarriageDate]) % 10 = 3, \'rd\', \'th\'), \' \', FormatString(\'{0:MMMM yyyy}\', [MarriageDate]))")});
            this.lblMarriageDate.CanGrow = false;
            this.lblMarriageDate.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblMarriageDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblMarriageDate.LocationFloat = new DevExpress.Utils.PointFloat(174.19F, 524.38F);
            this.lblMarriageDate.Name = "lblMarriageDate";
            this.lblMarriageDate.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblMarriageDate.SizeF = new System.Drawing.SizeF(517.07F, 22.51F);
            this.lblMarriageDate.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblMarriageDate.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblMarriageDate.WordWrap = false;
            //
            // lblPlace: the place of marriage, else the parish, on the "at" line
            //
            this.lblPlace.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Iif(IsNullOrEmpty([Place]), [ParishName], [Place])")});
            this.lblPlace.CanGrow = false;
            this.lblPlace.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblPlace.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblPlace.LocationFloat = new DevExpress.Utils.PointFloat(174.19F, 570.6F);
            this.lblPlace.Name = "lblPlace";
            this.lblPlace.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblPlace.SizeF = new System.Drawing.SizeF(517.07F, 22.51F);
            this.lblPlace.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblPlace.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblPlace.WordWrap = false;
            //
            // lblFirstWitnessName: [FirstWitnessName] on the Witness 1 line
            //
            this.lblFirstWitnessName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[FirstWitnessName]")});
            this.lblFirstWitnessName.CanGrow = false;
            this.lblFirstWitnessName.Font = new DevExpress.Drawing.DXFont("Georgia", 12F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblFirstWitnessName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblFirstWitnessName.LocationFloat = new DevExpress.Utils.PointFloat(81.6F, 647.4F);
            this.lblFirstWitnessName.Name = "lblFirstWitnessName";
            this.lblFirstWitnessName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblFirstWitnessName.SizeF = new System.Drawing.SizeF(300.51F, 20.94F);
            this.lblFirstWitnessName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblFirstWitnessName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblFirstWitnessName.WordWrap = false;
            //
            // lblSecondWitnessName: [SecondWitnessName] on the Witness 2 line
            //
            this.lblSecondWitnessName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[SecondWitnessName]")});
            this.lblSecondWitnessName.CanGrow = false;
            this.lblSecondWitnessName.Font = new DevExpress.Drawing.DXFont("Georgia", 12F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblSecondWitnessName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblSecondWitnessName.LocationFloat = new DevExpress.Utils.PointFloat(444.89F, 647.4F);
            this.lblSecondWitnessName.Name = "lblSecondWitnessName";
            this.lblSecondWitnessName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblSecondWitnessName.SizeF = new System.Drawing.SizeF(301.3F, 20.94F);
            this.lblSecondWitnessName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblSecondWitnessName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblSecondWitnessName.WordWrap = false;
            //
            // lblMinisterName: [MinisterName] on the "by" line
            //
            this.lblMinisterName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MinisterName]")});
            this.lblMinisterName.CanGrow = false;
            this.lblMinisterName.Font = new DevExpress.Drawing.DXFont("Georgia", 13F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblMinisterName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblMinisterName.LocationFloat = new DevExpress.Utils.PointFloat(187.53F, 708.5F);
            this.lblMinisterName.Name = "lblMinisterName";
            this.lblMinisterName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblMinisterName.SizeF = new System.Drawing.SizeF(490.39F, 22.51F);
            this.lblMinisterName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblMinisterName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblMinisterName.WordWrap = false;
            //
            // lblNotations: the start of [Notations] on the first line of the Notations box (split at a word from character 72 when longer than 86 characters)
            //
            this.lblNotations.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Iif(IsNullOrEmpty([Notations]) Or Len([Notations]) <= 86 Or CharIndex(\' \', [Notations], 72) < 0, [Notations], Substring([Notations], 0, CharIndex(\' \', [Notations], 72)))")});
            this.lblNotations.CanGrow = false;
            this.lblNotations.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblNotations.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblNotations.LocationFloat = new DevExpress.Utils.PointFloat(91.8F, 812.73F);
            this.lblNotations.Name = "lblNotations";
            this.lblNotations.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblNotations.SizeF = new System.Drawing.SizeF(642.61F, 19.36F);
            this.lblNotations.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomLeft;
            this.lblNotations.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblNotations.WordWrap = false;
            //
            // lblNotationsContinued: the rest of [Notations] on the second line of the Notations box
            //
            this.lblNotationsContinued.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Iif(IsNullOrEmpty([Notations]) Or Len([Notations]) <= 86 Or CharIndex(\' \', [Notations], 72) < 0, \'\', Trim(Substring([Notations], CharIndex(\' \', [Notations], 72) + 1)))")});
            this.lblNotationsContinued.CanGrow = false;
            this.lblNotationsContinued.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblNotationsContinued.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblNotationsContinued.LocationFloat = new DevExpress.Utils.PointFloat(91.8F, 844.07F);
            this.lblNotationsContinued.Name = "lblNotationsContinued";
            this.lblNotationsContinued.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblNotationsContinued.SizeF = new System.Drawing.SizeF(642.61F, 19.36F);
            this.lblNotationsContinued.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomLeft;
            this.lblNotationsContinued.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblNotationsContinued.WordWrap = false;
            //
            // lblBookNumber: [BookNumber] on the Book No. line
            //
            this.lblBookNumber.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[BookNumber]")});
            this.lblBookNumber.CanGrow = false;
            this.lblBookNumber.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblBookNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblBookNumber.LocationFloat = new DevExpress.Utils.PointFloat(67.48F, 923.99F);
            this.lblBookNumber.Name = "lblBookNumber";
            this.lblBookNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblBookNumber.SizeF = new System.Drawing.SizeF(98.86F, 19.36F);
            this.lblBookNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblBookNumber.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblBookNumber.WordWrap = false;
            //
            // lblBookPage: [BookPage] on the Page No. line
            //
            this.lblBookPage.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[BookPage]")});
            this.lblBookPage.CanGrow = false;
            this.lblBookPage.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblBookPage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblBookPage.LocationFloat = new DevExpress.Utils.PointFloat(198.51F, 923.99F);
            this.lblBookPage.Name = "lblBookPage";
            this.lblBookPage.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblBookPage.SizeF = new System.Drawing.SizeF(102.79F, 19.36F);
            this.lblBookPage.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblBookPage.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblBookPage.WordWrap = false;
            //
            // lblEntryNumber: [EntryNumber] on the Entry No. line
            //
            this.lblEntryNumber.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[EntryNumber]")});
            this.lblEntryNumber.CanGrow = false;
            this.lblEntryNumber.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblEntryNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblEntryNumber.LocationFloat = new DevExpress.Utils.PointFloat(333.47F, 923.99F);
            this.lblEntryNumber.Name = "lblEntryNumber";
            this.lblEntryNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblEntryNumber.SizeF = new System.Drawing.SizeF(101.22F, 19.36F);
            this.lblEntryNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblEntryNumber.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblEntryNumber.WordWrap = false;
            //
            // lblCertificateNumber: the register code [Code] on the Certificate No. line
            //
            this.lblCertificateNumber.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[Code]")});
            this.lblCertificateNumber.CanGrow = false;
            this.lblCertificateNumber.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblCertificateNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblCertificateNumber.LocationFloat = new DevExpress.Utils.PointFloat(466.85F, 923.99F);
            this.lblCertificateNumber.Name = "lblCertificateNumber";
            this.lblCertificateNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCertificateNumber.SizeF = new System.Drawing.SizeF(140.45F, 19.36F);
            this.lblCertificateNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblCertificateNumber.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblCertificateNumber.WordWrap = false;
            //
            // lblIssueDate: the day the certificate is printed on the Date Of Issue line
            //
            this.lblIssueDate.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "FormatString(\'{0:dd MMM yyyy}\', Today())")});
            this.lblIssueDate.CanGrow = false;
            this.lblIssueDate.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblIssueDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblIssueDate.LocationFloat = new DevExpress.Utils.PointFloat(639.47F, 923.99F);
            this.lblIssueDate.Name = "lblIssueDate";
            this.lblIssueDate.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblIssueDate.SizeF = new System.Drawing.SizeF(120.05F, 19.36F);
            this.lblIssueDate.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblIssueDate.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblIssueDate.WordWrap = false;
            //
            // bottomMarginBand1
            //
            this.bottomMarginBand1.HeightF = 0F;
            this.bottomMarginBand1.Name = "bottomMarginBand1";
            //
            // objectDataSource1: the design-time data source (the field list); ViewerLayoutStore replaces it with the row
            //
            this.objectDataSource1.DataSource = typeof(global::CatholicConnect.Report.Infrastructure.Models.Output.Report.MatrimonyCertificateReportResult);
            this.objectDataSource1.Name = "objectDataSource1";
            //
            // MatrimonyClassicCertificateReport: A4 portrait, no margins; the watermark is the frame artwork (1054 x 1492 px) stretched over the page
            // (position rule: report units = artwork pixels x 827 / 1054 across and x 1169 / 1492 down)
            //
            this.Bands.AddRange(new DevExpress.XtraReports.UI.Band[] {
            this.topMarginBand1,
            this.detailBand1,
            this.bottomMarginBand1});
            this.ComponentStorage.AddRange(new System.ComponentModel.IComponent[] {
            this.objectDataSource1});
            this.DataSource = this.objectDataSource1;
            this.DisplayName = "Holy Matrimony Certificate - Classic";
            this.Margins = new DevExpress.Drawing.DXMargins(0F, 0F, 0F, 0F);
            this.PageHeight = 1169;
            this.PageWidth = 827;
            this.PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
            this.Version = "26.1";
            this.Watermark.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("$this.Watermark.ImageSource"));
            this.Watermark.ImageViewMode = DevExpress.XtraPrinting.Drawing.ImageViewMode.Stretch;
            this.Watermark.ShowBehind = true;
            ((System.ComponentModel.ISupportInitialize)(this.objectDataSource1)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this)).EndInit();

    }

    #endregion

    private TopMarginBand topMarginBand1;
    private DetailBand detailBand1;
    private XRPictureBox picParishLogo;
    private XRPictureBox picPastorSignature;
    private BottomMarginBand bottomMarginBand1;
    private DevExpress.DataAccess.ObjectBinding.ObjectDataSource objectDataSource1;
    private XRLabel lblGroomName;
    private XRLabel lblBrideName;
    private XRLabel lblMarriageDate;
    private XRLabel lblPlace;
    private XRLabel lblFirstWitnessName;
    private XRLabel lblSecondWitnessName;
    private XRLabel lblMinisterName;
    private XRLabel lblNotations;
    private XRLabel lblNotationsContinued;
    private XRLabel lblBookNumber;
    private XRLabel lblBookPage;
    private XRLabel lblEntryNumber;
    private XRLabel lblCertificateNumber;
    private XRLabel lblIssueDate;
    private XRLabel lblCaptionSignature;
    private XRLabel lblCaptionIssueDate;
    private XRLabel lblCaptionCertificateNumber;
    private XRLabel lblCaptionEntryNumber;
    private XRLabel lblCaptionBookPage;
    private XRLabel lblCaptionBookNumber;
    private XRLabel lblCaptionNotations;
    private XRLabel lblTextBy;
    private XRLabel lblCaptionSecondWitness;
    private XRLabel lblCaptionFirstWitness;
    private XRLabel lblTextPresence;
    private XRLabel lblTextAt;
    private XRLabel lblTextOn;
    private XRLabel lblTextCatholicChurch;
    private XRLabel lblTextUnitedIn;
    private XRLabel lblTextAnd;
    private XRLabel lblTextCertifyThat;
    private XRLine linSignatureDivider;
    private XRLine linCertificateDivider;
    private XRLine linEntryDivider;
    private XRLine linPageDivider;
    private XRLine linBookDivider;
    private XRLine linSignature;
    private XRLine linIssueDate;
    private XRLine linCertificateNumber;
    private XRLine linEntryNumber;
    private XRLine linBookPage;
    private XRLine linBookNumber;
    private XRLine linNotationsSecond;
    private XRLine linNotationsFirst;
    private XRLine linMinister;
    private XRLine linSecondWitness;
    private XRLine linFirstWitness;
    private XRLine linPlace;
    private XRLine linMarriageDate;
    private XRLine linBrideName;
    private XRLine linGroomName;
    private XRLine linTitleRight;
    private XRLine linTitleLeft;
    private XRPictureBox picTitleArt;
    private XRPictureBox picNotationsFrame;
}
