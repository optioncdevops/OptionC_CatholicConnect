namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Confirmation
{
    /// <summary>
    /// The Modern template (template code "Modern") of the "Confirmation Certificate" report (PrintCatalog.ConfirmationCertificate): one entry of the Parish confirmation register as an A4 portrait certificate
    /// with the red frame, the dove with the flame of the Holy Spirit, the parish header, the spaced red title, captioned fields over rules, the red Notations banner and an empty red circle for the parish stamp.
    /// Layout: ConfirmationModernCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// ConfirmationCertificateReportResult, offered by DesignerDataTypeProvider). Data: one ConfirmationCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class ConfirmationModernCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ConfirmationModernCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public ConfirmationModernCertificateReport()
        {
            InitializeComponent();
        }
    }
}
