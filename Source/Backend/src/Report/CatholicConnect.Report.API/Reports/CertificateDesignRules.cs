namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// What a parish certificate design may contain (the controls and bands the certificate designer offers and CertificateLayoutDraftValidator accepts) and the
    /// shape of a blank template. The parish app's designer toolbox shows the same controls (CERTIFICATE_DESIGNER_CONTROLS in reportSettingUtils.ts); the server list
    /// is authoritative.
    /// </summary>
    public static class CertificateDesignRules
    {
        /// <summary>The name of the ObjectDataSource a blank template is bound through.</summary>
        public const string DataSourceName = "certificateData";

        /// <summary>The top, bottom, left and right margin of a blank template (hundredths of an inch).</summary>
        public const int BlankMargin = 50;

        /// <summary>The height of the detail band of a blank template (hundredths of an inch): the A4 page height (1169) less the two margins, rounded down.</summary>
        public const int BlankDetailHeight = 1060;

        /// <summary>
        /// The controls and bands a design may contain: text (label, check box, page info, bar code), pictures embedded in the layout, lines, shapes, panels and tables,
        /// on the margin, detail, report and page header and footer bands. Anything else (subreports, charts, rich text, PDF content, cross tabs, detail report bands
        /// and group bands) is refused, so a design cannot load another report, a document or data of its own.
        /// </summary>
        public static readonly FrozenSet<Type> AllowedControlTypes = FrozenSet.ToFrozenSet(
        [
            typeof(XRLabel), typeof(XRCheckBox), typeof(XRPageInfo), typeof(XRBarCode), typeof(XRPictureBox), typeof(XRLine), typeof(XRShape), typeof(XRPanel),
            typeof(XRTable), typeof(XRTableRow), typeof(XRTableCell),
            typeof(TopMarginBand), typeof(BottomMarginBand), typeof(DetailBand), typeof(ReportHeaderBand), typeof(ReportFooterBand), typeof(PageHeaderBand), typeof(PageFooterBand),
        ]);

        /// <summary>The control properties an expression may not set: they would load a picture or open a link from an address.</summary>
        public static readonly FrozenSet<string> ForbiddenBindingProperties = FrozenSet.ToFrozenSet([nameof(XRPictureBox.ImageUrl), nameof(XRControl.NavigateUrl)], StringComparer.OrdinalIgnoreCase);
    }
}
