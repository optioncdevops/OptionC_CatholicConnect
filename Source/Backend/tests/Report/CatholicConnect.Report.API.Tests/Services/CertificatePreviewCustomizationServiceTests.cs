namespace CatholicConnect.Report.API.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="CertificatePreviewCustomizationService"/>: a design bound to a certificate's data that meets the rules is previewed; a design that breaks a
    /// rule, or is not bound to one of the four certificates, is refused with its message before it is rendered; an accepted design is filled with its sample row. Both DevExpress entry points are covered, with a copy
    /// of a built-in layout as the designer sends it (the asynchronous entry once called itself through the base class until the stack overflowed).
    /// </summary>
    public class CertificatePreviewCustomizationServiceTests
    {
        private readonly CertificatePreviewCustomizationService _service = new();

        [Fact]
        public async Task CustomizeReportAsync_ValidCertificateDesign_IsAccepted()
        {
            using var report = LayoutFactory.CreateBlankReport(PrintCatalog.MatrimonyCertificate)!;

            var error = await Record.ExceptionAsync(() => _service.CustomizeReportAsync(report));

            Assert.Null(error);
        }

        [Fact]
        public async Task CustomizeReportAsync_CopyOfABuiltInLayout_IsAcceptedWithoutCallingItself()
        {
            using var report = RoundTrip("BaptismCertificate?template=Classic");

            var error = await Record.ExceptionAsync(() => _service.CustomizeReportAsync(report));

            Assert.Null(error);
        }

        [Fact]
        public void CustomizeReport_CopyOfABuiltInLayout_IsAccepted()
        {
            using var report = RoundTrip("MatrimonyCertificate?template=Modern");

            var error = Record.Exception(() => _service.CustomizeReport(report));

            Assert.Null(error);
        }

        [Fact]
        public void CustomizeReport_AcceptedDesign_IsFilledWithTheSampleRowOfItsDataType()
        {
            using var report = RoundTrip("BaptismCertificate?template=Classic");

            _service.CustomizeReport(report);

            var rows = Assert.IsType<List<BaptismCertificateReportResult>>(report.DataSource);
            var row = Assert.Single(rows);
            Assert.False(string.IsNullOrEmpty(row.FirstName));
        }

        [Fact]
        public void CustomizeReport_RefusedDesign_KeepsItsDataSource()
        {
            using var report = new XtraReport();

            Assert.Throws<FaultException>(() => _service.CustomizeReport(report));
            Assert.Null(report.DataSource);
        }

        [Fact]
        public void CustomizeReport_DesignBreakingARule_IsRefusedWithTheRuleMessage()
        {
            using var report = LayoutFactory.CreateBlankReport(PrintCatalog.ConfirmationCertificate)!;
            report.Bands[BandKind.Detail].Controls.Add(new XRLabel { Name = "lblMarkup", AllowMarkupText = true });

            var error = Assert.Throws<FaultException>(() => _service.CustomizeReport(report));

            Assert.Equal(ReportMessages.CertificateExternalContentNotAllowed, error.Message);
        }

        [Fact]
        public async Task CustomizeReportAsync_DesignBreakingARule_IsRefusedWithTheRuleMessage()
        {
            using var report = LayoutFactory.CreateBlankReport(PrintCatalog.BaptismCertificate)!;
            report.Bands[BandKind.Detail].Controls.Add(new XRPictureBox { Name = "picRemote", ImageUrl = "http://example.invalid/a.png" });

            var error = await Assert.ThrowsAsync<FaultException>(() => _service.CustomizeReportAsync(report));

            Assert.Equal(ReportMessages.CertificateExternalContentNotAllowed, error.Message);
        }

        [Fact]
        public async Task CustomizeReportAsync_NotBoundToACertificate_IsRefused()
        {
            using var report = new XtraReport();

            var error = await Assert.ThrowsAsync<FaultException>(() => _service.CustomizeReportAsync(report));

            Assert.Equal(ReportMessages.CertificateDataSourceInvalid, error.Message);
        }

        [Fact]
        public async Task CustomizeReportAsync_BoundToAnotherType_IsRefused()
        {
            using var report = new XtraReport { DataSource = new DevExpress.DataAccess.ObjectBinding.ObjectDataSource { DataSource = typeof(CertificateLayoutQueryDTO) } };

            var error = await Assert.ThrowsAsync<FaultException>(() => _service.CustomizeReportAsync(report));

            Assert.Equal(ReportMessages.CertificateDataSourceInvalid, error.Message);
        }

        /// <summary>Saves a built-in layout to XML and loads it again, the way a design copied from it reaches the Preview.</summary>
        /// <param name="url">The report URL of the built-in layout ("BaptismCertificate?template=Classic").</param>
        /// <returns>The loaded copy; the caller disposes it.</returns>
        private static XtraReport RoundTrip(string url)
        {
            TrustedDataTypeRegistry.Register();
            using var builtIn = LayoutFactory.GetReport(url)!;
            using var stream = new MemoryStream();
            builtIn.SaveLayoutToXml(stream);
            stream.Position = 0;
            return XtraReport.FromXmlStream(stream, true);
        }
    }
}
