namespace CatholicConnect.Report.API.Tests.Reports
{
    /// <summary>
    /// Tests for <see cref="LayoutFactory"/>: each certificate in each template (Standard, Classic, Modern) chosen by the "template" parameter of the report URL,
    /// the Standard layout for a missing or unknown template code, no report for an unknown report name, and a null URL refused; the sacrament and code a URL names,
    /// which codes are a parish's own template, the data type of each certificate and the blank page a blank template starts from.
    /// </summary>
    public class LayoutFactoryTests
    {
        [Theory]
        [InlineData("BaptismCertificate", "BaptismCertificateReport")]
        [InlineData("BaptismCertificate?id=7", "BaptismCertificateReport")]
        [InlineData("BaptismCertificate?id=7&template=Standard", "BaptismCertificateReport")]
        [InlineData("BaptismCertificate?id=7&template=Classic", "BaptismClassicCertificateReport")]
        [InlineData("BaptismCertificate?id=7&template=Modern", "BaptismModernCertificateReport")]
        [InlineData("HolyCommunionCertificate?id=7&template=Standard", "HolyCommunionCertificateReport")]
        [InlineData("HolyCommunionCertificate?id=7&template=Classic", "HolyCommunionClassicCertificateReport")]
        [InlineData("HolyCommunionCertificate?id=7&template=Modern", "HolyCommunionModernCertificateReport")]
        [InlineData("ConfirmationCertificate?id=7&template=Standard", "ConfirmationCertificateReport")]
        [InlineData("ConfirmationCertificate?id=7&template=Classic", "ConfirmationClassicCertificateReport")]
        [InlineData("ConfirmationCertificate?id=7&template=Modern", "ConfirmationModernCertificateReport")]
        [InlineData("MatrimonyCertificate?id=7&template=Standard", "MatrimonyCertificateReport")]
        [InlineData("MatrimonyCertificate?id=7&template=Classic", "MatrimonyClassicCertificateReport")]
        [InlineData("MatrimonyCertificate?id=7&template=Modern", "MatrimonyModernCertificateReport")]
        public void GetReport_NameAndTemplate_ReturnsTheLayoutOfTheTemplate(string url, string expectedReport)
        {
            using var report = LayoutFactory.GetReport(url);

            Assert.NotNull(report);
            Assert.Equal(expectedReport, report.GetType().Name);
        }

        [Theory]
        [InlineData("BaptismCertificate?id=7&template=Gold", "BaptismCertificateReport")]
        [InlineData("MatrimonyCertificate?id=7&template=", "MatrimonyCertificateReport")]
        [InlineData("ConfirmationCertificate?id=7&template=classic", "ConfirmationCertificateReport")]
        public void GetReport_UnknownTemplate_ReturnsTheStandardLayout(string url, string expectedReport)
        {
            using var report = LayoutFactory.GetReport(url);

            Assert.NotNull(report);
            Assert.Equal(expectedReport, report.GetType().Name);
        }

        [Theory]
        [InlineData("Unknown")]
        [InlineData("Unknown?template=Classic")]
        [InlineData("")]
        public void GetReport_UnknownReportName_ReturnsNull(string url)
        {
            Assert.Null(LayoutFactory.GetReport(url));
        }

        [Fact]
        public void GetReport_NullUrl_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => LayoutFactory.GetReport(null!));
        }

        [Theory]
        [InlineData("BaptismCertificate?template=Custom100001", 1, "Custom100001")]
        [InlineData("HolyCommunionCertificate?id=7&template=Classic", 2, "Classic")]
        [InlineData("ConfirmationCertificate?template=Custom5", 3, "Custom5")]
        [InlineData("MatrimonyCertificate", 4, "")]
        [InlineData("Unknown?template=Custom100001", 0, "Custom100001")]
        public void GetTemplateQuery_Url_ReturnsTheSacramentAndTheCode(string url, int sacramentType, string code)
        {
            var query = LayoutFactory.GetTemplateQuery(url);

            Assert.Equal(sacramentType, query.SacramentType);
            Assert.Equal(code, query.Code);
        }

        [Theory]
        [InlineData("BaptismCertificate?template=Custom100001", true)]
        [InlineData("MatrimonyCertificate?id=7&template=Custom1", true)]
        [InlineData("BaptismCertificate?template=Custom", false)]
        [InlineData("BaptismCertificate?template=custom100001", false)]
        [InlineData("BaptismCertificate?template=Classic", false)]
        [InlineData("BaptismCertificate", false)]
        [InlineData("Unknown?template=Custom100001", false)]
        public void IsCustomTemplate_Url_ReturnsWhetherItNamesAParishTemplate(string url, bool expected)
        {
            Assert.Equal(expected, LayoutFactory.IsCustomTemplate(url));
        }

        [Theory]
        [InlineData("BaptismCertificate?template=Custom1", typeof(BaptismCertificateReportResult))]
        [InlineData("HolyCommunionCertificate", typeof(HolyCommunionCertificateReportResult))]
        [InlineData("ConfirmationCertificate?id=7", typeof(ConfirmationCertificateReportResult))]
        [InlineData("MatrimonyCertificate?template=Modern", typeof(MatrimonyCertificateReportResult))]
        public void GetDataType_Certificate_ReturnsItsResultType(string url, Type expected)
        {
            Assert.Equal(expected, LayoutFactory.GetDataType(url));
        }

        [Fact]
        public void GetDataType_UnknownReport_ReturnsNull()
        {
            Assert.Null(LayoutFactory.GetDataType("Unknown"));
        }

        [Fact]
        public void CreateBlankReport_Certificate_ReturnsAnEmptyA4PageBoundToTheCertificate()
        {
            using var report = LayoutFactory.CreateBlankReport("ConfirmationCertificate?template=Custom1");

            Assert.NotNull(report);
            Assert.Equal(DevExpress.Drawing.Printing.DXPaperKind.A4, report.PaperKind);
            Assert.False(report.Landscape);
            var dataSource = Assert.IsType<DevExpress.DataAccess.ObjectBinding.ObjectDataSource>(report.DataSource);
            Assert.Equal(typeof(ConfirmationCertificateReportResult), dataSource.DataSource);
            Assert.Single(report.ComponentStorage);
            Assert.NotNull(report.Bands[BandKind.Detail]);
            Assert.Empty(report.AllControls<XRLabel>());
        }

        [Fact]
        public void CreateBlankReport_UnknownReport_ReturnsNull()
        {
            Assert.Null(LayoutFactory.CreateBlankReport("Unknown?template=Custom1"));
        }
    }
}
