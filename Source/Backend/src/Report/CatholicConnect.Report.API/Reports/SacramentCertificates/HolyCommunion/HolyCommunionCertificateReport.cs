namespace CatholicConnect.Report.API.Reports.SacramentCertificates.HolyCommunion
{
    /// <summary>
    /// The "First Holy Communion Certificate" report (PrintCatalog.HolyCommunionCertificate): one entry of the Parish first holy communion register as a decorated A4 portrait certificate.
    /// Layout: HolyCommunionCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// HolyCommunionCertificateReportResult, offered by DesignerDataTypeProvider). Data: one HolyCommunionCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class HolyCommunionCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="HolyCommunionCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public HolyCommunionCertificateReport()
        {
            InitializeComponent();
        }
    }
}
