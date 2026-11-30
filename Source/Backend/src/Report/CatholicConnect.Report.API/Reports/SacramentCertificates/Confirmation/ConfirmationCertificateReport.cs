namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Confirmation
{
    /// <summary>
    /// The "Confirmation Certificate" report (PrintCatalog.ConfirmationCertificate): one entry of the Parish confirmation register as a decorated A4 portrait certificate.
    /// Layout: ConfirmationCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// ConfirmationCertificateReportResult, offered by DesignerDataTypeProvider). Data: one ConfirmationCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class ConfirmationCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ConfirmationCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public ConfirmationCertificateReport()
        {
            InitializeComponent();
        }
    }
}
