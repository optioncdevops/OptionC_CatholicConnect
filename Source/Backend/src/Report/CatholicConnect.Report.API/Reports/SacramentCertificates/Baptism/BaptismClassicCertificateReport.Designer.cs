namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Baptism;

partial class BaptismClassicCertificateReport {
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(BaptismClassicCertificateReport));
            this.topMarginBand1 = new DevExpress.XtraReports.UI.TopMarginBand();
            this.detailBand1 = new DevExpress.XtraReports.UI.DetailBand();
            this.picPastorSignature = new DevExpress.XtraReports.UI.XRPictureBox();
            this.picParishLogo = new DevExpress.XtraReports.UI.XRPictureBox();
            this.lblCaptionSignature = new DevExpress.XtraReports.UI.XRLabel();
            this.linSignature = new DevExpress.XtraReports.UI.XRLine();
            this.picTitleArt = new DevExpress.XtraReports.UI.XRPictureBox();
            this.picNotationsFrame = new DevExpress.XtraReports.UI.XRPictureBox();
            this.linTitleLeft = new DevExpress.XtraReports.UI.XRLine();
            this.linTitleRight = new DevExpress.XtraReports.UI.XRLine();
            this.linTitleBottomLeft = new DevExpress.XtraReports.UI.XRLine();
            this.linTitleBottomRight = new DevExpress.XtraReports.UI.XRLine();
            this.linFullName = new DevExpress.XtraReports.UI.XRLine();
            this.linFatherName = new DevExpress.XtraReports.UI.XRLine();
            this.linMotherName = new DevExpress.XtraReports.UI.XRLine();
            this.linBaptismDate = new DevExpress.XtraReports.UI.XRLine();
            this.linMinister = new DevExpress.XtraReports.UI.XRLine();
            this.linNotationsFirst = new DevExpress.XtraReports.UI.XRLine();
            this.linNotationsSecond = new DevExpress.XtraReports.UI.XRLine();
            this.linBookDivider = new DevExpress.XtraReports.UI.XRLine();
            this.linPageDivider = new DevExpress.XtraReports.UI.XRLine();
            this.linEntryDivider = new DevExpress.XtraReports.UI.XRLine();
            this.linBookNumber = new DevExpress.XtraReports.UI.XRLine();
            this.linBookPage = new DevExpress.XtraReports.UI.XRLine();
            this.linEntryNumber = new DevExpress.XtraReports.UI.XRLine();
            this.linCertificateNumber = new DevExpress.XtraReports.UI.XRLine();
            this.lblTextCertifyThat = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextChildOf = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextAnd = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextBaptized = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextOn = new DevExpress.XtraReports.UI.XRLabel();
            this.lblTextBy = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionNotations = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionBookNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionBookPage = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionEntryNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCaptionCertificateNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblFullName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblFatherName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblMotherName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblBaptismDate = new DevExpress.XtraReports.UI.XRLabel();
            this.lblMinisterName = new DevExpress.XtraReports.UI.XRLabel();
            this.lblNotations = new DevExpress.XtraReports.UI.XRLabel();
            this.lblNotationsContinued = new DevExpress.XtraReports.UI.XRLabel();
            this.lblBookNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblBookPage = new DevExpress.XtraReports.UI.XRLabel();
            this.lblEntryNumber = new DevExpress.XtraReports.UI.XRLabel();
            this.lblCertificateNumber = new DevExpress.XtraReports.UI.XRLabel();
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
            // detailBand1: one certificate per row, a page each. The watermark is only the artwork that cannot be drawn (the black and white ornate frame, the shell emblem,
            // the font with the candles and the lilies); the title and the Notations frame are pictures, and every sentence, caption, rule and divider is a report control, so each can be moved or edited here.
            // The bound value labels (lbl...Name, lblBaptismDate, ...) sit on the rules. The picture has no parish name, date of issue or signature, so neither has this layout.
            //
            this.detailBand1.Controls.AddRange(new DevExpress.XtraReports.UI.XRControl[] {
            this.lblFullName,
            this.lblFatherName,
            this.lblMotherName,
            this.lblBaptismDate,
            this.lblMinisterName,
            this.lblNotations,
            this.lblNotationsContinued,
            this.lblBookNumber,
            this.lblBookPage,
            this.lblEntryNumber,
            this.lblCertificateNumber,
            this.lblCaptionCertificateNumber,
            this.lblCaptionEntryNumber,
            this.lblCaptionBookPage,
            this.lblCaptionBookNumber,
            this.lblCaptionNotations,
            this.lblTextBy,
            this.lblTextOn,
            this.lblTextBaptized,
            this.lblTextAnd,
            this.lblTextChildOf,
            this.lblTextCertifyThat,
            this.linCertificateNumber,
            this.linEntryNumber,
            this.linBookPage,
            this.linBookNumber,
            this.linEntryDivider,
            this.linPageDivider,
            this.linBookDivider,
            this.linNotationsSecond,
            this.linNotationsFirst,
            this.linMinister,
            this.linBaptismDate,
            this.linMotherName,
            this.linFatherName,
            this.linFullName,
            this.linTitleBottomRight,
            this.linTitleBottomLeft,
            this.linTitleRight,
            this.linTitleLeft,
            this.picNotationsFrame,
            this.picTitleArt,
            this.lblCaptionSignature,
            this.linSignature,
            this.picPastorSignature,
            this.picParishLogo});
            this.detailBand1.HeightF = 1169F;
            this.detailBand1.Name = "detailBand1";
            this.detailBand1.PageBreak = DevExpress.XtraReports.UI.PageBreak.AfterBandExceptLastEntry;
            //
            // lblCaptionSignature: the caption "SIGNATURE OF PASTOR" under the signature line, bottom right, between the candle and the lilies (owner decision 2026-12-02)
            //
            this.lblCaptionSignature.CanGrow = false;
            this.lblCaptionSignature.Font = new DevExpress.Drawing.DXFont("Sitka Text", 8F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblCaptionSignature.LocationFloat = new DevExpress.Utils.PointFloat(536F, 1017F);
            this.lblCaptionSignature.Name = "lblCaptionSignature";
            this.lblCaptionSignature.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionSignature.SizeF = new System.Drawing.SizeF(144F, 16F);
            this.lblCaptionSignature.Text = "SIGNATURE OF PASTOR";
            this.lblCaptionSignature.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionSignature.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblCaptionSignature.WordWrap = false;
            //
            // linSignature: the signature line, bottom right, between the candle and the lilies; the parish priest's signature (picPastorSignature) sits on it (owner decision 2026-12-02)
            //
            this.linSignature.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.linSignature.LineWidth = 1.8F;
            this.linSignature.LocationFloat = new DevExpress.Utils.PointFloat(548F, 1009F);
            this.linSignature.Name = "linSignature";
            this.linSignature.SizeF = new System.Drawing.SizeF(120F, 6.27F);
            //
            // picPastorSignature: the parish priest's signature, on the signature line bottom right, between the candle and the lilies (bound to PastorSignature; nothing is drawn when there is none)
            //
            this.picPastorSignature.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "ImageSource", "[PastorSignature]")});
            this.picPastorSignature.ImageAlignment = DevExpress.XtraPrinting.ImageAlignment.BottomCenter;
            this.picPastorSignature.LocationFloat = new DevExpress.Utils.PointFloat(548F, 970F);
            this.picPastorSignature.Name = "picPastorSignature";
            this.picPastorSignature.SizeF = new System.Drawing.SizeF(120F, 44F);
            this.picPastorSignature.Sizing = DevExpress.XtraPrinting.ImageSizeMode.ZoomImage;
            //
            // picParishLogo: the parish logo, bottom left, between the lilies and the candle (the layout has no header place) (bound to ParishLogo; nothing is drawn when there is none)
            //
            this.picParishLogo.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "ImageSource", "[ParishLogo]")});
            this.picParishLogo.ImageAlignment = DevExpress.XtraPrinting.ImageAlignment.MiddleCenter;
            this.picParishLogo.LocationFloat = new DevExpress.Utils.PointFloat(220F, 985F);
            this.picParishLogo.Name = "picParishLogo";
            this.picParishLogo.SizeF = new System.Drawing.SizeF(65F, 65F);
            this.picParishLogo.Sizing = DevExpress.XtraPrinting.ImageSizeMode.ZoomImage;
            //
            // picTitleArt: the title "Certificate of Baptism" with the scroll ornament under it (a picture: the engraved spaced lettering cannot be drawn with a font; the rules beside it are controls)
            //
            this.picTitleArt.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("picTitleArt.ImageSource"));
            this.picTitleArt.LocationFloat = new DevExpress.Utils.PointFloat(153.64F, 256.33F);
            this.picTitleArt.Name = "picTitleArt";
            this.picTitleArt.SizeF = new System.Drawing.SizeF(521.28F, 157.56F);
            this.picTitleArt.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // picNotationsFrame: the Notations frame with its banner and leaves (a picture; the caption and the two rules inside it are controls)
            //
            this.picNotationsFrame.ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource("img", resources.GetString("picNotationsFrame.ImageSource"));
            this.picNotationsFrame.LocationFloat = new DevExpress.Utils.PointFloat(70.55F, 757.23F);
            this.picNotationsFrame.Name = "picNotationsFrame";
            this.picNotationsFrame.SizeF = new System.Drawing.SizeF(685.9F, 146.59F);
            this.picNotationsFrame.Sizing = DevExpress.XtraPrinting.ImageSizeMode.StretchImage;
            //
            // linTitleLeft: a printed rule (left of "Certificate of")
            //
            this.linTitleLeft.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(38)))), ((int)(((byte)(38)))));
            this.linTitleLeft.LineWidth = 2.04F;
            this.linTitleLeft.LocationFloat = new DevExpress.Utils.PointFloat(108.18F, 270.75F);
            this.linTitleLeft.Name = "linTitleLeft";
            this.linTitleLeft.SizeF = new System.Drawing.SizeF(128.56F, 6.27F);
            //
            // linTitleRight: a printed rule (right of "Certificate of")
            //
            this.linTitleRight.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(38)))), ((int)(((byte)(38)))));
            this.linTitleRight.LineWidth = 2.04F;
            this.linTitleRight.LocationFloat = new DevExpress.Utils.PointFloat(587.91F, 270.75F);
            this.linTitleRight.Name = "linTitleRight";
            this.linTitleRight.SizeF = new System.Drawing.SizeF(130.13F, 6.27F);
            //
            // linTitleBottomLeft: a printed rule (left of the scroll ornament under the title)
            //
            this.linTitleBottomLeft.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(34)))));
            this.linTitleBottomLeft.LineWidth = 1.96F;
            this.linTitleBottomLeft.LocationFloat = new DevExpress.Utils.PointFloat(106.61F, 388.49F);
            this.linTitleBottomLeft.Name = "linTitleBottomLeft";
            this.linTitleBottomLeft.SizeF = new System.Drawing.SizeF(126.21F, 6.27F);
            //
            // linTitleBottomRight: a printed rule (right of the scroll ornament under the title)
            //
            this.linTitleBottomRight.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(34)))), ((int)(((byte)(34)))));
            this.linTitleBottomRight.LineWidth = 1.96F;
            this.linTitleBottomRight.LocationFloat = new DevExpress.Utils.PointFloat(594.19F, 388.49F);
            this.linTitleBottomRight.Name = "linTitleBottomRight";
            this.linTitleBottomRight.SizeF = new System.Drawing.SizeF(126.21F, 6.27F);
            //
            // linFullName: a printed rule
            //
            this.linFullName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(50)))), ((int)(((byte)(50)))));
            this.linFullName.LineWidth = 2.04F;
            this.linFullName.LocationFloat = new DevExpress.Utils.PointFloat(94.07F, 500.32F);
            this.linFullName.Name = "linFullName";
            this.linFullName.SizeF = new System.Drawing.SizeF(635.73F, 6.27F);
            //
            // linFatherName: a printed rule
            //
            this.linFatherName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(50)))), ((int)(((byte)(50)))));
            this.linFatherName.LineWidth = 1.88F;
            this.linFatherName.LocationFloat = new DevExpress.Utils.PointFloat(78.39F, 591.13F);
            this.linFatherName.Name = "linFatherName";
            this.linFatherName.SizeF = new System.Drawing.SizeF(308.07F, 6.27F);
            //
            // linMotherName: a printed rule
            //
            this.linMotherName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(50)))), ((int)(((byte)(50)))));
            this.linMotherName.LineWidth = 1.88F;
            this.linMotherName.LocationFloat = new DevExpress.Utils.PointFloat(446.03F, 591.13F);
            this.linMotherName.Name = "linMotherName";
            this.linMotherName.SizeF = new System.Drawing.SizeF(302.58F, 6.27F);
            //
            // linBaptismDate: a printed rule
            //
            this.linBaptismDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(50)))), ((int)(((byte)(50)))));
            this.linBaptismDate.LineWidth = 2.04F;
            this.linBaptismDate.LocationFloat = new DevExpress.Utils.PointFloat(214F, 680.88F);
            this.linBaptismDate.Name = "linBaptismDate";
            this.linBaptismDate.SizeF = new System.Drawing.SizeF(439.76F, 6.27F);
            //
            // linMinister: a printed rule
            //
            this.linMinister.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(50)))), ((int)(((byte)(50)))));
            this.linMinister.LineWidth = 2.04F;
            this.linMinister.LocationFloat = new DevExpress.Utils.PointFloat(181.86F, 729.25F);
            this.linMinister.Name = "linMinister";
            this.linMinister.SizeF = new System.Drawing.SizeF(498.55F, 6.27F);
            //
            // linNotationsFirst: a printed rule
            //
            this.linNotationsFirst.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(62)))), ((int)(((byte)(62)))), ((int)(((byte)(62)))));
            this.linNotationsFirst.LineWidth = 1.8F;
            this.linNotationsFirst.LocationFloat = new DevExpress.Utils.PointFloat(105.04F, 827.71F);
            this.linNotationsFirst.Name = "linNotationsFirst";
            this.linNotationsFirst.SizeF = new System.Drawing.SizeF(616.92F, 6.27F);
            //
            // linNotationsSecond: a printed rule
            //
            this.linNotationsSecond.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(62)))), ((int)(((byte)(62)))), ((int)(((byte)(62)))));
            this.linNotationsSecond.LineWidth = 1.8F;
            this.linNotationsSecond.LocationFloat = new DevExpress.Utils.PointFloat(105.04F, 865.57F);
            this.linNotationsSecond.Name = "linNotationsSecond";
            this.linNotationsSecond.SizeF = new System.Drawing.SizeF(616.92F, 6.27F);
            //
            // linBookDivider: a printed divider
            //
            this.linBookDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(30)))), ((int)(((byte)(30)))));
            this.linBookDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linBookDivider.LineWidth = 1.72F;
            this.linBookDivider.LocationFloat = new DevExpress.Utils.PointFloat(226.15F, 928.12F);
            this.linBookDivider.Name = "linBookDivider";
            this.linBookDivider.SizeF = new System.Drawing.SizeF(6.27F, 36.06F);
            //
            // linPageDivider: a printed divider
            //
            this.linPageDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(30)))), ((int)(((byte)(30)))));
            this.linPageDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linPageDivider.LineWidth = 1.72F;
            this.linPageDivider.LocationFloat = new DevExpress.Utils.PointFloat(391.16F, 928.12F);
            this.linPageDivider.Name = "linPageDivider";
            this.linPageDivider.SizeF = new System.Drawing.SizeF(6.27F, 36.06F);
            //
            // linEntryDivider: a printed divider
            //
            this.linEntryDivider.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(30)))), ((int)(((byte)(30)))));
            this.linEntryDivider.LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical;
            this.linEntryDivider.LineWidth = 1.72F;
            this.linEntryDivider.LocationFloat = new DevExpress.Utils.PointFloat(560.09F, 928.12F);
            this.linEntryDivider.Name = "linEntryDivider";
            this.linEntryDivider.SizeF = new System.Drawing.SizeF(6.27F, 36.06F);
            //
            // linBookNumber: a printed rule
            //
            this.linBookNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.linBookNumber.LineWidth = 1.8F;
            this.linBookNumber.LocationFloat = new DevExpress.Utils.PointFloat(92.5F, 960.89F);
            this.linBookNumber.Name = "linBookNumber";
            this.linBookNumber.SizeF = new System.Drawing.SizeF(116.8F, 6.27F);
            //
            // linBookPage: a printed rule
            //
            this.linBookPage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.linBookPage.LineWidth = 1.8F;
            this.linBookPage.LocationFloat = new DevExpress.Utils.PointFloat(257.11F, 960.89F);
            this.linBookPage.Name = "linBookPage";
            this.linBookPage.SizeF = new System.Drawing.SizeF(116.8F, 6.27F);
            //
            // linEntryNumber: a printed rule
            //
            this.linEntryNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.linEntryNumber.LineWidth = 1.8F;
            this.linEntryNumber.LocationFloat = new DevExpress.Utils.PointFloat(424.08F, 960.89F);
            this.linEntryNumber.Name = "linEntryNumber";
            this.linEntryNumber.SizeF = new System.Drawing.SizeF(118.37F, 6.27F);
            //
            // linCertificateNumber: a printed rule
            //
            this.linCertificateNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.linCertificateNumber.LineWidth = 1.8F;
            this.linCertificateNumber.LocationFloat = new DevExpress.Utils.PointFloat(591.05F, 960.89F);
            this.linCertificateNumber.Name = "linCertificateNumber";
            this.linCertificateNumber.SizeF = new System.Drawing.SizeF(145.02F, 6.27F);
            //
            // lblTextCertifyThat: the text "This is to certify that"
            //
            this.lblTextCertifyThat.CanGrow = false;
            this.lblTextCertifyThat.Font = new DevExpress.Drawing.DXFont("Constantia", 20.5F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextCertifyThat.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblTextCertifyThat.LocationFloat = new DevExpress.Utils.PointFloat(274.49F, 423.59F);
            this.lblTextCertifyThat.Name = "lblTextCertifyThat";
            this.lblTextCertifyThat.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextCertifyThat.SizeF = new System.Drawing.SizeF(283.52F, 37.89F);
            this.lblTextCertifyThat.Text = "This is to certify that";
            this.lblTextCertifyThat.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextCertifyThat.WordWrap = false;
            //
            // lblTextChildOf: the text "child of"
            //
            this.lblTextChildOf.CanGrow = false;
            this.lblTextChildOf.Font = new DevExpress.Drawing.DXFont("Constantia", 19F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextChildOf.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblTextChildOf.LocationFloat = new DevExpress.Utils.PointFloat(354.15F, 518.09F);
            this.lblTextChildOf.Name = "lblTextChildOf";
            this.lblTextChildOf.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextChildOf.SizeF = new System.Drawing.SizeF(117.91F, 35.35F);
            this.lblTextChildOf.Text = "child of";
            this.lblTextChildOf.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextChildOf.WordWrap = false;
            //
            // lblTextAnd: the text "and" between the father's and the mother's line
            //
            this.lblTextAnd.CanGrow = false;
            this.lblTextAnd.Font = new DevExpress.Drawing.DXFont("Constantia", 19F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextAnd.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblTextAnd.LocationFloat = new DevExpress.Utils.PointFloat(378.81F, 565.13F);
            this.lblTextAnd.Name = "lblTextAnd";
            this.lblTextAnd.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextAnd.SizeF = new System.Drawing.SizeF(73.31F, 35.35F);
            this.lblTextAnd.Text = "and";
            this.lblTextAnd.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextAnd.WordWrap = false;
            //
            // lblTextBaptized: the text "was baptized according to the Rite of the Roman Catholic Church"
            //
            this.lblTextBaptized.CanGrow = false;
            this.lblTextBaptized.Font = new DevExpress.Drawing.DXFont("Constantia", 16.75F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextBaptized.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblTextBaptized.LocationFloat = new DevExpress.Utils.PointFloat(76.01F, 615.17F);
            this.lblTextBaptized.Name = "lblTextBaptized";
            this.lblTextBaptized.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextBaptized.SizeF = new System.Drawing.SizeF(676.55F, 31.54F);
            this.lblTextBaptized.Text = "was baptized according to the Rite of the Roman Catholic Church";
            this.lblTextBaptized.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextBaptized.WordWrap = false;
            //
            // lblTextOn: the text "on" before the date line
            //
            this.lblTextOn.CanGrow = false;
            this.lblTextOn.Font = new DevExpress.Drawing.DXFont("Constantia", 19F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextOn.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblTextOn.LocationFloat = new DevExpress.Utils.PointFloat(156.23F, 658.07F);
            this.lblTextOn.Name = "lblTextOn";
            this.lblTextOn.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextOn.SizeF = new System.Drawing.SizeF(59.88F, 35.35F);
            this.lblTextOn.Text = "on";
            this.lblTextOn.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextOn.WordWrap = false;
            //
            // lblTextBy: the text "by" before the minister line
            //
            this.lblTextBy.CanGrow = false;
            this.lblTextBy.Font = new DevExpress.Drawing.DXFont("Constantia", 19F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblTextBy.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblTextBy.LocationFloat = new DevExpress.Utils.PointFloat(129.94F, 705.44F);
            this.lblTextBy.Name = "lblTextBy";
            this.lblTextBy.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblTextBy.SizeF = new System.Drawing.SizeF(57.59F, 35.35F);
            this.lblTextBy.Text = "by";
            this.lblTextBy.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblTextBy.WordWrap = false;
            //
            // lblCaptionNotations: the caption NOTATIONS on the banner of the Notations frame
            //
            this.lblCaptionNotations.CanGrow = false;
            this.lblCaptionNotations.Font = new DevExpress.Drawing.DXFont("Sitka Text", 16F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionNotations.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblCaptionNotations.LocationFloat = new DevExpress.Utils.PointFloat(336.1F, 767.33F);
            this.lblCaptionNotations.Name = "lblCaptionNotations";
            this.lblCaptionNotations.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionNotations.SizeF = new System.Drawing.SizeF(164.99F, 30.92F);
            this.lblCaptionNotations.Text = "NOTATIONS";
            this.lblCaptionNotations.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionNotations.WordWrap = false;
            //
            // lblCaptionBookNumber: the caption "BOOK NO."
            //
            this.lblCaptionBookNumber.CanGrow = false;
            this.lblCaptionBookNumber.Font = new DevExpress.Drawing.DXFont("Sitka Text", 11.25F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionBookNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblCaptionBookNumber.LocationFloat = new DevExpress.Utils.PointFloat(95.3F, 920.92F);
            this.lblCaptionBookNumber.Name = "lblCaptionBookNumber";
            this.lblCaptionBookNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionBookNumber.SizeF = new System.Drawing.SizeF(108.85F, 22.67F);
            this.lblCaptionBookNumber.Text = "BOOK NO.";
            this.lblCaptionBookNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionBookNumber.WordWrap = false;
            //
            // lblCaptionBookPage: the caption "PAGE NO."
            //
            this.lblCaptionBookPage.CanGrow = false;
            this.lblCaptionBookPage.Font = new DevExpress.Drawing.DXFont("Sitka Text", 11.25F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionBookPage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblCaptionBookPage.LocationFloat = new DevExpress.Utils.PointFloat(259.84F, 920.92F);
            this.lblCaptionBookPage.Name = "lblCaptionBookPage";
            this.lblCaptionBookPage.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionBookPage.SizeF = new System.Drawing.SizeF(106.65F, 22.67F);
            this.lblCaptionBookPage.Text = "PAGE NO.";
            this.lblCaptionBookPage.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionBookPage.WordWrap = false;
            //
            // lblCaptionEntryNumber: the caption "ENTRY NO."
            //
            this.lblCaptionEntryNumber.CanGrow = false;
            this.lblCaptionEntryNumber.Font = new DevExpress.Drawing.DXFont("Sitka Text", 11.25F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionEntryNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblCaptionEntryNumber.LocationFloat = new DevExpress.Utils.PointFloat(421.99F, 920.92F);
            this.lblCaptionEntryNumber.Name = "lblCaptionEntryNumber";
            this.lblCaptionEntryNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionEntryNumber.SizeF = new System.Drawing.SizeF(118.63F, 22.67F);
            this.lblCaptionEntryNumber.Text = "ENTRY NO.";
            this.lblCaptionEntryNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionEntryNumber.WordWrap = false;
            //
            // lblCaptionCertificateNumber: the caption "CERTIFICATE NO."
            //
            this.lblCaptionCertificateNumber.CanGrow = false;
            this.lblCaptionCertificateNumber.Font = new DevExpress.Drawing.DXFont("Sitka Text", 11.25F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblCaptionCertificateNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblCaptionCertificateNumber.LocationFloat = new DevExpress.Utils.PointFloat(584.92F, 920.92F);
            this.lblCaptionCertificateNumber.Name = "lblCaptionCertificateNumber";
            this.lblCaptionCertificateNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCaptionCertificateNumber.SizeF = new System.Drawing.SizeF(169.83F, 22.67F);
            this.lblCaptionCertificateNumber.Text = "CERTIFICATE NO.";
            this.lblCaptionCertificateNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.TopCenter;
            this.lblCaptionCertificateNumber.WordWrap = false;
            //
            // lblFullName: [FirstName] [MiddleName] [LastName] on the line under "This is to certify that"
            //
            this.lblFullName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Trim(Concat([FirstName], Iif(IsNullOrEmpty([MiddleName]), \'\', Concat(\' \', [MiddleName])), Iif(IsNullOrEmpty([LastName]), \'\', Concat(\' \', [LastName]))))")});
            this.lblFullName.CanGrow = false;
            this.lblFullName.Font = new DevExpress.Drawing.DXFont("Georgia", 20F, DevExpress.Drawing.DXFontStyle.Bold);
            this.lblFullName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblFullName.LocationFloat = new DevExpress.Utils.PointFloat(97.2F, 468.17F);
            this.lblFullName.Name = "lblFullName";
            this.lblFullName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblFullName.SizeF = new System.Drawing.SizeF(628.68F, 33.91F);
            this.lblFullName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblFullName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblFullName.WordWrap = false;
            //
            // lblFatherName: [FatherName] on the line after "child of"
            //
            this.lblFatherName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[FatherName]")});
            this.lblFatherName.CanGrow = false;
            this.lblFatherName.Font = new DevExpress.Drawing.DXFont("Georgia", 15F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblFatherName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblFatherName.LocationFloat = new DevExpress.Utils.PointFloat(81.52F, 566.98F);
            this.lblFatherName.Name = "lblFatherName";
            this.lblFatherName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblFatherName.SizeF = new System.Drawing.SizeF(301.01F, 26.03F);
            this.lblFatherName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblFatherName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblFatherName.WordWrap = false;
            //
            // lblMotherName: [MotherName] on the line after "and"
            //
            this.lblMotherName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MotherName]")});
            this.lblMotherName.CanGrow = false;
            this.lblMotherName.Font = new DevExpress.Drawing.DXFont("Georgia", 15F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblMotherName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblMotherName.LocationFloat = new DevExpress.Utils.PointFloat(449.17F, 566.98F);
            this.lblMotherName.Name = "lblMotherName";
            this.lblMotherName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblMotherName.SizeF = new System.Drawing.SizeF(295.53F, 26.03F);
            this.lblMotherName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblMotherName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblMotherName.WordWrap = false;
            //
            // lblBaptismDate: "12th May 2019" on the line after "on"
            //
            this.lblBaptismDate.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Concat(ToStr(GetDay([BaptismDate])), Iif(GetDay([BaptismDate]) >= 11 And GetDay([BaptismDate]) <= 13, \'th\', GetDay([BaptismDate]) % 10 = 1, \'st\', GetDay([BaptismDate]) % 10 = 2, \'nd\', GetDay([BaptismDate]) % 10 = 3, \'rd\', \'th\'), \' \', FormatString(\'{0:MMMM yyyy}\', [BaptismDate]))")});
            this.lblBaptismDate.CanGrow = false;
            this.lblBaptismDate.Font = new DevExpress.Drawing.DXFont("Georgia", 15F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblBaptismDate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblBaptismDate.LocationFloat = new DevExpress.Utils.PointFloat(217.14F, 656.74F);
            this.lblBaptismDate.Name = "lblBaptismDate";
            this.lblBaptismDate.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblBaptismDate.SizeF = new System.Drawing.SizeF(432.71F, 26.03F);
            this.lblBaptismDate.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblBaptismDate.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblBaptismDate.WordWrap = false;
            //
            // lblMinisterName: [MinisterName] on the line after "by"
            //
            this.lblMinisterName.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[MinisterName]")});
            this.lblMinisterName.CanGrow = false;
            this.lblMinisterName.Font = new DevExpress.Drawing.DXFont("Georgia", 15F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblMinisterName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblMinisterName.LocationFloat = new DevExpress.Utils.PointFloat(185F, 705.11F);
            this.lblMinisterName.Name = "lblMinisterName";
            this.lblMinisterName.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblMinisterName.SizeF = new System.Drawing.SizeF(491.5F, 26.03F);
            this.lblMinisterName.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblMinisterName.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblMinisterName.WordWrap = false;
            //
            // lblNotations: the start of [Notations] on the first line of the Notations frame (split at a word from character 72 when longer than 86 characters)
            //
            this.lblNotations.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Iif(IsNullOrEmpty([Notations]) Or Len([Notations]) <= 86 Or CharIndex(\' \', [Notations], 72) < 0, [Notations], Substring([Notations], 0, CharIndex(\' \', [Notations], 72)))")});
            this.lblNotations.CanGrow = false;
            this.lblNotations.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblNotations.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblNotations.LocationFloat = new DevExpress.Utils.PointFloat(108.18F, 810.04F);
            this.lblNotations.Name = "lblNotations";
            this.lblNotations.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblNotations.SizeF = new System.Drawing.SizeF(609.86F, 19.71F);
            this.lblNotations.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomLeft;
            this.lblNotations.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblNotations.WordWrap = false;
            //
            // lblNotationsContinued: the rest of [Notations] on the second line of the Notations frame
            //
            this.lblNotationsContinued.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "Iif(IsNullOrEmpty([Notations]) Or Len([Notations]) <= 86 Or CharIndex(\' \', [Notations], 72) < 0, \'\', Trim(Substring([Notations], CharIndex(\' \', [Notations], 72) + 1)))")});
            this.lblNotationsContinued.CanGrow = false;
            this.lblNotationsContinued.Font = new DevExpress.Drawing.DXFont("Georgia", 11F, DevExpress.Drawing.DXFontStyle.Italic);
            this.lblNotationsContinued.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblNotationsContinued.LocationFloat = new DevExpress.Utils.PointFloat(108.18F, 847.9F);
            this.lblNotationsContinued.Name = "lblNotationsContinued";
            this.lblNotationsContinued.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblNotationsContinued.SizeF = new System.Drawing.SizeF(609.86F, 19.71F);
            this.lblNotationsContinued.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomLeft;
            this.lblNotationsContinued.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblNotationsContinued.WordWrap = false;
            //
            // lblBookNumber: [BookNumber] on the Book No. line
            //
            this.lblBookNumber.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[BookNumber]")});
            this.lblBookNumber.CanGrow = false;
            this.lblBookNumber.Font = new DevExpress.Drawing.DXFont("Georgia", 12F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblBookNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblBookNumber.LocationFloat = new DevExpress.Utils.PointFloat(94.07F, 941.71F);
            this.lblBookNumber.Name = "lblBookNumber";
            this.lblBookNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblBookNumber.SizeF = new System.Drawing.SizeF(112.88F, 21.29F);
            this.lblBookNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblBookNumber.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblBookNumber.WordWrap = false;
            //
            // lblBookPage: [BookPage] on the Page No. line
            //
            this.lblBookPage.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[BookPage]")});
            this.lblBookPage.CanGrow = false;
            this.lblBookPage.Font = new DevExpress.Drawing.DXFont("Georgia", 12F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblBookPage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblBookPage.LocationFloat = new DevExpress.Utils.PointFloat(258.68F, 941.71F);
            this.lblBookPage.Name = "lblBookPage";
            this.lblBookPage.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblBookPage.SizeF = new System.Drawing.SizeF(112.88F, 21.29F);
            this.lblBookPage.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblBookPage.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblBookPage.WordWrap = false;
            //
            // lblEntryNumber: [EntryNumber] on the Entry No. line
            //
            this.lblEntryNumber.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[EntryNumber]")});
            this.lblEntryNumber.CanGrow = false;
            this.lblEntryNumber.Font = new DevExpress.Drawing.DXFont("Georgia", 12F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblEntryNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblEntryNumber.LocationFloat = new DevExpress.Utils.PointFloat(425.65F, 941.71F);
            this.lblEntryNumber.Name = "lblEntryNumber";
            this.lblEntryNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblEntryNumber.SizeF = new System.Drawing.SizeF(114.45F, 21.29F);
            this.lblEntryNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblEntryNumber.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblEntryNumber.WordWrap = false;
            //
            // lblCertificateNumber: the register code [Code] on the Certificate No. line
            //
            this.lblCertificateNumber.ExpressionBindings.AddRange(new DevExpress.XtraReports.UI.ExpressionBinding[] {
            new DevExpress.XtraReports.UI.ExpressionBinding("BeforePrint", "Text", "[Code]")});
            this.lblCertificateNumber.CanGrow = false;
            this.lblCertificateNumber.Font = new DevExpress.Drawing.DXFont("Georgia", 12F, DevExpress.Drawing.DXFontStyle.Bold | DevExpress.Drawing.DXFontStyle.Italic);
            this.lblCertificateNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(26)))), ((int)(((byte)(72)))));
            this.lblCertificateNumber.LocationFloat = new DevExpress.Utils.PointFloat(592.62F, 941.71F);
            this.lblCertificateNumber.Name = "lblCertificateNumber";
            this.lblCertificateNumber.Padding = new DevExpress.XtraPrinting.PaddingInfo(0F, 0F, 0F, 0F, 100F);
            this.lblCertificateNumber.SizeF = new System.Drawing.SizeF(141.1F, 21.29F);
            this.lblCertificateNumber.TextAlignment = DevExpress.XtraPrinting.TextAlignment.BottomCenter;
            this.lblCertificateNumber.TextFitMode = DevExpress.XtraReports.UI.TextFitMode.ShrinkOnly;
            this.lblCertificateNumber.WordWrap = false;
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
            // BaptismClassicCertificateReport: A4 portrait, no margins; the watermark is the frame artwork (the ornate black and white frame with its corner scrolls and lilies, the shell emblem, the font with the candles),
            // 1055 x 1491 px, the A4 ratio, so zoomed to the page width it fills the page (position rule: report units = artwork pixels x 0.7839)
            //
            this.Bands.AddRange(new DevExpress.XtraReports.UI.Band[] {
            this.topMarginBand1,
            this.detailBand1,
            this.bottomMarginBand1});
            this.ComponentStorage.AddRange(new System.ComponentModel.IComponent[] {
            this.objectDataSource1});
            this.DataSource = this.objectDataSource1;
            this.DisplayName = "Baptism Certificate - Classic";
            this.Margins = new DevExpress.Drawing.DXMargins(0F, 0F, 0F, 0F);
            this.PageHeight = 1169;
            this.PageWidth = 827;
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
    private XRPictureBox picParishLogo;
    private XRPictureBox picPastorSignature;
    private XRLabel lblCaptionSignature;
    private XRLine linSignature;
    private BottomMarginBand bottomMarginBand1;
    private DevExpress.DataAccess.ObjectBinding.ObjectDataSource objectDataSource1;
    private XRLabel lblFullName;
    private XRLabel lblFatherName;
    private XRLabel lblMotherName;
    private XRLabel lblBaptismDate;
    private XRLabel lblMinisterName;
    private XRLabel lblNotations;
    private XRLabel lblNotationsContinued;
    private XRLabel lblBookNumber;
    private XRLabel lblBookPage;
    private XRLabel lblEntryNumber;
    private XRLabel lblCertificateNumber;
    private XRPictureBox picTitleArt;
    private XRPictureBox picNotationsFrame;
    private XRLine linTitleLeft;
    private XRLine linTitleRight;
    private XRLine linTitleBottomLeft;
    private XRLine linTitleBottomRight;
    private XRLine linFullName;
    private XRLine linFatherName;
    private XRLine linMotherName;
    private XRLine linBaptismDate;
    private XRLine linMinister;
    private XRLine linNotationsFirst;
    private XRLine linNotationsSecond;
    private XRLine linBookDivider;
    private XRLine linPageDivider;
    private XRLine linEntryDivider;
    private XRLine linBookNumber;
    private XRLine linBookPage;
    private XRLine linEntryNumber;
    private XRLine linCertificateNumber;
    private XRLabel lblTextCertifyThat;
    private XRLabel lblTextChildOf;
    private XRLabel lblTextAnd;
    private XRLabel lblTextBaptized;
    private XRLabel lblTextOn;
    private XRLabel lblTextBy;
    private XRLabel lblCaptionNotations;
    private XRLabel lblCaptionBookNumber;
    private XRLabel lblCaptionBookPage;
    private XRLabel lblCaptionEntryNumber;
    private XRLabel lblCaptionCertificateNumber;
}
