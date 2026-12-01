namespace CatholicConnect.Report.API.Tests.Reports
{
    /// <summary>
    /// Tests for <see cref="LayoutFactory"/>: each certificate in each template (Standard, Classic, Modern) chosen by the "template" parameter of the report URL,
    /// the Standard layout for a missing or unknown template code, no report for an unknown report name, and a null URL refused.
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
    }
}
