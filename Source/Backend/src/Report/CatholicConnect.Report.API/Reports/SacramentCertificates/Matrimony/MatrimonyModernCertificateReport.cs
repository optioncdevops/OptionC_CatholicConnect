namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Matrimony
{
    /// <summary>
    /// The Modern template (template code "Modern") of the "Holy Matrimony Certificate" report (PrintCatalog.MatrimonyCertificate): one entry of the Parish matrimony register
    /// as an A4 portrait certificate with a red frame, red banners and Groom and Bride columns. Layout: MatrimonyModernCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list
    /// comes from the ObjectDataSource of type MatrimonyCertificateReportResult, offered by DesignerDataTypeProvider). Data: one MatrimonyCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class MatrimonyModernCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MatrimonyModernCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public MatrimonyModernCertificateReport()
        {
            InitializeComponent();
        }
    }
}
