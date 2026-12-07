namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Confirmation
{
    /// <summary>
    /// The Classic template (template code "Classic") of the "Confirmation Certificate" report (PrintCatalog.ConfirmationCertificate): one entry of the Parish confirmation register as an A4 portrait certificate
    /// with the black-and-white ornate frame with corner ornaments, the engraved dove with the flame of the Holy Spirit, CERTIFICATE OF and CONFIRMATION, the fill-in sentences, the Notations box and a round seal ornament.
    /// Layout: ConfirmationClassicCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// ConfirmationCertificateReportResult, offered by DesignerDataTypeProvider). Data: one ConfirmationCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class ConfirmationClassicCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ConfirmationClassicCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public ConfirmationClassicCertificateReport()
        {
            InitializeComponent();
        }
    }
}
