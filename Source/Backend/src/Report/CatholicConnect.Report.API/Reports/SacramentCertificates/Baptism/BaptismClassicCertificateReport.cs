namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Baptism
{
    /// <summary>
    /// The Classic template (template code "Classic") of the "Baptism Certificate" report (PrintCatalog.BaptismCertificate): one entry of the Parish baptism register
    /// as a black and white A4 portrait certificate with an ornate frame and a fill-in sentence.
    /// Layout: BaptismClassicCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// BaptismCertificateReportResult, offered by DesignerDataTypeProvider). Data: one BaptismCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class BaptismClassicCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BaptismClassicCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public BaptismClassicCertificateReport()
        {
            InitializeComponent();
        }
    }
}
