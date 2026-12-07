namespace CatholicConnect.Report.API.Reports.SacramentCertificates.HolyCommunion
{
    /// <summary>
    /// The Modern template (template code "Modern") of the "First Holy Communion Certificate" report (PrintCatalog.HolyCommunionCertificate): one entry of the Parish first holy communion
    /// register as a red-framed A4 portrait certificate with captions over the lines. Layout: HolyCommunionModernCertificateReport.Designer.cs, edited in the Visual Studio report designer
    /// (its field list comes from the ObjectDataSource of type HolyCommunionCertificateReportResult, offered by DesignerDataTypeProvider). Data: one HolyCommunionCertificateReportResult row,
    /// set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class HolyCommunionModernCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="HolyCommunionModernCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public HolyCommunionModernCertificateReport()
        {
            InitializeComponent();
        }
    }
}
