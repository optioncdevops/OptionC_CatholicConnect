namespace CatholicConnect.Report.API.Reports.EucharistCertificate
{
    /// <summary>
    /// The "First Holy Communion Certificate" report (PrintCatalog.EucharistCertificate): one entry of the Parish first holy communion register as a decorated A4 portrait certificate.
    /// Layout: EucharistCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// EucharistCertificateReportResult, offered by DesignerDataTypeProvider). Data: one EucharistCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class EucharistCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EucharistCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public EucharistCertificateReport()
        {
            InitializeComponent();
        }
    }
}
