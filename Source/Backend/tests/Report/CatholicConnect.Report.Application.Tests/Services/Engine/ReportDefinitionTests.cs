namespace CatholicConnect.Report.Application.Tests.Services.Engine
{
    /// <summary>
    /// Tests for <see cref="ReportDefinition{TRow}"/>: the query carries the report's database, procedure and scope with the token's value, only the
    /// declared parameters and a cap of MaxRows + 1, and the row limit is applied before anything is laid out.
    /// </summary>
    public sealed class ReportDefinitionTests
    {
        private static ReportRequestContext Context(int maxRows = 100)
        {
            return new ReportRequestContext { ScopeId = 4, Parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["FromDate"] = new DateTime(2026, 1, 31), ["Search"] = "Mary", ["Extra"] = "ignored" }, PrintedBy = "John Doe", PrintedAtUtc = DateTime.UtcNow, MaxRows = maxRows };
        }

        [Theory]
        [InlineData(ReportScope.Diocese)]
        [InlineData(ReportScope.Parish)]
        [InlineData(ReportScope.Organization)]
        public async Task BuildAsync_AnyScope_AsksForTheRowsInTheTokenScope(ReportScope scope)
        {
            var repository = new FakeReportRepository();

            var build = await new TestReportDefinition { TestScope = scope }.BuildAsync(Context(), repository);
            build.Report?.Dispose();

            var query = Assert.Single(repository.Queries);
            Assert.Equal(scope, query.Scope);
            Assert.Equal(4, query.ScopeId);
            Assert.Equal(101, query.MaxRows);
            Assert.Equal(ReportDatabase.EventDonor, query.Database);
            Assert.Equal("Report.usp_Test_Get", query.Procedure);
            Assert.Equal(["FromDate", "Search"], query.Values.Keys.Order(StringComparer.Ordinal));
        }

        [Fact]
        public async Task BuildAsync_RowsWithinTheLimit_ReturnsTheReport()
        {
            var build = await new TestReportDefinition().BuildAsync(Context(), new FakeReportRepository());

            using var report = Assert.IsType<XtraReport>(build.Report, exactMatch: false);
            Assert.False(build.RowLimitExceeded);
            Assert.Equal(2, build.RowCount);
        }

        [Fact]
        public async Task BuildAsync_RowsAboveTheLimit_ReturnsTheRefusalWithoutAReport()
        {
            var build = await new TestReportDefinition().BuildAsync(Context(maxRows: 1), new FakeReportRepository());

            Assert.True(build.RowLimitExceeded);
            Assert.Null(build.Report);
            Assert.Equal(2, build.RowCount);
        }
    }
}
