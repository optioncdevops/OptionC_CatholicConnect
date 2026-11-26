namespace CatholicConnect.Report.Application.Tests.Services.Engine
{
    /// <summary>
    /// Tests for <see cref="DevExpressReportRenderer"/> together with <see cref="TabularReportBuilder"/>: a real tabular report is built in memory and
    /// exported to every format (one class per class under test: the builder has its own TabularReportBuilderTests), with the right media type, extension and content.
    /// </summary>
    public sealed class DevExpressReportRendererTests
    {
        private static XtraReport BuildReport()
        {
            var context = new ReportRequestContext { PrintedBy = "John Doe", PrintedAtUtc = new DateTime(2026, 11, 26, 9, 30, 0, DateTimeKind.Utc), MaxRows = 100 };
            var layout = new TabularReportLayout { Title = "Test Parish Report", Columns = [new TabularColumn { Caption = "Name", FieldName = nameof(TestRow.Name) }, new TabularColumn { Caption = "Amount", FieldName = nameof(TestRow.Amount), TextFormat = "{0:N2}" }] };
            return TabularReportBuilder.Build(layout, context, new List<TestRow> { new() { Name = "St. Mary", Amount = 1234.5m } });
        }

        [Theory]
        [InlineData(ReportFormat.Pdf, "application/pdf", ".pdf")]
        [InlineData(ReportFormat.Xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xlsx")]
        [InlineData(ReportFormat.Csv, "text/csv", ".csv")]
        [InlineData(ReportFormat.Docx, "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".docx")]
        public async Task RenderAsync_EachFormat_ReturnsTheFileWithItsTypeAndExtension(ReportFormat format, string contentType, string extension)
        {
            var renderer = new DevExpressReportRenderer();
            using var report = BuildReport();

            var file = await renderer.RenderAsync(new ReportRenderRequest { Report = report, Format = format, FileName = "Test" }, CancellationToken.None);

            Assert.NotEmpty(file.Content);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal("Test" + extension, file.FileName);
        }

        [Fact]
        public async Task RenderAsync_Csv_ContainsTheHeaderAndTheFormattedRow()
        {
            var renderer = new DevExpressReportRenderer();
            using var report = BuildReport();

            var file = await renderer.RenderAsync(new ReportRenderRequest { Report = report, Format = ReportFormat.Csv, FileName = "Test" }, CancellationToken.None);
            string text = Encoding.UTF8.GetString(file.Content);

            Assert.Contains("Test Parish Report", text, StringComparison.Ordinal);
            Assert.Contains("Printed By John Doe", text, StringComparison.Ordinal);
            Assert.Contains("St. Mary", text, StringComparison.Ordinal);
            Assert.Contains("1,234.50", text, StringComparison.Ordinal);
        }

        [Fact]
        public async Task RenderAsync_Pdf_StartsWithThePdfSignature()
        {
            var renderer = new DevExpressReportRenderer();
            using var report = BuildReport();

            var file = await renderer.RenderAsync(new ReportRenderRequest { Report = report, Format = ReportFormat.Pdf }, CancellationToken.None);

            Assert.Equal("%PDF", Encoding.ASCII.GetString(file.Content, 0, 4));
            Assert.Equal(string.Empty, file.FileName);
        }

        [Fact]
        public async Task RenderAsync_TokenAlreadyCancelled_DoesNotExport()
        {
            var renderer = new DevExpressReportRenderer();
            using var report = BuildReport();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => renderer.RenderAsync(new ReportRenderRequest { Report = report }, new CancellationToken(true)));
        }
    }
}
