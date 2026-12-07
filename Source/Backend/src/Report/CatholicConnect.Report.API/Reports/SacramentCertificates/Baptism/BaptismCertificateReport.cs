namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Baptism
{
    /// <summary>
    /// The "Baptism Certificate" report (PrintCatalog.BaptismCertificate): one entry of the Parish baptism register as a decorated A4 landscape certificate.
    /// Layout: BaptismCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// BaptismCertificateReportResult, offered by DesignerDataTypeProvider). Data: one BaptismCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class BaptismCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BaptismCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public BaptismCertificateReport()
        {
            InitializeComponent();
        }
    }
}
