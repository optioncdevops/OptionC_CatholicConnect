namespace CatholicConnect.Report.API.Reports.SacramentCertificates.Matrimony
{
    /// <summary>
    /// The Classic template (template code "Classic") of the "Holy Matrimony Certificate" report (PrintCatalog.MatrimonyCertificate): one entry of the Parish matrimony register
    /// as a black-and-white A4 portrait certificate with an ornate frame. Layout: MatrimonyClassicCertificateReport.Designer.cs, edited in the Visual Studio report designer (its field list
    /// comes from the ObjectDataSource of type MatrimonyCertificateReportResult, offered by DesignerDataTypeProvider). Data: one MatrimonyCertificateReportResult row, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class MatrimonyClassicCertificateReport: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MatrimonyClassicCertificateReport"/> class with the layout of the designer.
        /// </summary>
        public MatrimonyClassicCertificateReport()
        {
            InitializeComponent();
        }
    }
}
