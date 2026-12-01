namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Matrimony
{
    /// <summary>
    /// The "Holy Matrimony Certificate" report (PrintCatalog.MatrimonyCertificate): one entry of the Parish matrimony register as a decorated A4 portrait certificate.
    /// Layout: MatrimonyCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// MatrimonyCertificateReportResult, offered by DesignerDataTypeProvider). Data: one MatrimonyCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class MatrimonyCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MatrimonyCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public MatrimonyCertificateReport()
        {
            InitializeComponent();
        }
    }
}
