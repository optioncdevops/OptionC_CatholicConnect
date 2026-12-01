namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Baptism
{
    /// <summary>
    /// The Modern template (template code "Modern") of the "Baptism Certificate" report (PrintCatalog.BaptismCertificate): one entry of the Parish baptism register
    /// as an A4 portrait certificate with a red frame and caption-over-line fields.
    /// Layout: BaptismModernCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// BaptismCertificateReportResult, offered by DesignerDataTypeProvider). Data: one BaptismCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class BaptismModernCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BaptismModernCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public BaptismModernCertificateReport()
        {
            InitializeComponent();
        }
    }
}
