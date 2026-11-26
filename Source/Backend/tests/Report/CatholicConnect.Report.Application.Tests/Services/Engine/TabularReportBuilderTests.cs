namespace CatholicConnect.Report.Application.Tests.Services.Engine
{
    /// <summary>
    /// Tests for <see cref="TabularReportBuilder"/>: the bands, the title and "Printed By" line, the columns with their share of the width and their
    /// bindings, and the A4 orientation.
    /// </summary>
    public sealed class TabularReportBuilderTests
    {
        private static TabularReportLayout Layout(bool landscape = false)
        {
            return new TabularReportLayout { Title = "Test Parish Report", Landscape = landscape, Columns = [new TabularColumn { Caption = "Name", FieldName = nameof(TestRow.Name), Width = 3f }, new TabularColumn { Caption = "Amount", FieldName = nameof(TestRow.Amount), TextFormat = "{0:N2}" }] };
        }

        private static ReportRequestContext Context()
        {
            return new ReportRequestContext { PrintedBy = "John Doe", PrintedAtUtc = new DateTime(2026, 11, 26, 9, 30, 0, DateTimeKind.Utc) };
        }

        [Fact]
        public void Build_Layout_HasTheFourBandsAndTheTitleLines()
        {
            using var report = TabularReportBuilder.Build(Layout(), Context(), new List<TestRow>());

            Assert.NotNull(report.Bands[BandKind.ReportHeader]);
            Assert.NotNull(report.Bands[BandKind.PageHeader]);
            Assert.NotNull(report.Bands[BandKind.Detail]);
            Assert.NotNull(report.Bands[BandKind.PageFooter]);
            string[] texts = [.. report.Bands[BandKind.ReportHeader].Controls.Cast<XRControl>().Select(control => control.Text)];
            Assert.Equal("Test Parish Report", texts[0]);
            Assert.StartsWith("Printed By John Doe On ", texts[1], StringComparison.Ordinal);
        }

        [Fact]
        public void Build_Columns_ShareTheWidthAndBindTheirFields()
        {
            using var report = TabularReportBuilder.Build(Layout(), Context(), new List<TestRow>());

            var header = (XRTable)report.Bands[BandKind.PageHeader].Controls[0];
            var detail = (XRTable)report.Bands[BandKind.Detail].Controls[0];
            Assert.Equal(["Name", "Amount"], header.Rows[0].Cells.Cast<XRTableCell>().Select(cell => cell.Text));
            Assert.Equal(0.75d, detail.Rows[0].Cells[0].Weight, 3);
            Assert.Equal("[Amount]", detail.Rows[0].Cells[1].ExpressionBindings[0].Expression);
            Assert.Equal("{0:N2}", detail.Rows[0].Cells[1].TextFormatString);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Build_Orientation_IsTheLayoutsOnA4(bool landscape)
        {
            using var report = TabularReportBuilder.Build(Layout(landscape), Context(), new List<TestRow>());

            Assert.Equal(landscape, report.Landscape);
            Assert.Equal(DevExpress.Drawing.Printing.DXPaperKind.A4, report.PaperKind);
        }

        [Fact]
        public void Build_NullLayout_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TabularReportBuilder.Build(null!, Context(), new List<TestRow>()));
        }
    }
}
