namespace CatholicConnect.Report.API.Reports.SacramentCertificates.HolyCommunion
{
    /// <summary>
    /// The Classic template (template code "Classic") of the "First Holy Communion Certificate" report (PrintCatalog.HolyCommunionCertificate): one entry of the Parish first holy communion
    /// register as a black-and-white engraved A4 portrait certificate with a fill-in sentence. Layout: HolyCommunionClassicCertificateReport.Designer.cs, edited in the Visual Studio report
    /// designer (its field list comes from the ObjectDataSource of type HolyCommunionCertificateReportResult, offered by DesignerDataTypeProvider). Data: one HolyCommunionCertificateReportResult row,
    /// set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class HolyCommunionClassicCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="HolyCommunionClassicCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public HolyCommunionClassicCertificateReport()
        {
            InitializeComponent();
        }
    }
}
