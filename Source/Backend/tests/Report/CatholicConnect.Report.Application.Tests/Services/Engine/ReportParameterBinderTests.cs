namespace CatholicConnect.Report.Application.Tests.Services.Engine
{
    /// <summary>
    /// Tests for <see cref="ReportParameterBinder"/>: only declared parameters are accepted, required values are enforced and every type is converted strictly.
    /// </summary>
    public sealed class ReportParameterBinderTests
    {
        /// <summary>
        /// A report definition with one optional parameter of every type.
        /// </summary>
        private sealed class AllTypesDefinition: ReportDefinition<TestRow>
        {
            /// <summary>Gets the key of the report.</summary>
            public override string Key => "Test.AllTypes";

            /// <summary>Gets the title of the report.</summary>
            public override string Title => "All Types";

            /// <summary>Gets the scope of the report.</summary>
            public override ReportScope Scope => ReportScope.Diocese;

            /// <summary>Gets one optional parameter of each type (Code is text of at most 5 characters).</summary>
            public override IReadOnlyList<ReportParameterResult> Parameters { get; } =
            [
                new ReportParameterResult { Name = "Code", Label = "Code", Type = ReportParameterType.Text, MaxLength = 5 },
                new ReportParameterResult { Name = "Count", Label = "Count", Type = ReportParameterType.Integer },
                new ReportParameterResult { Name = "Amount", Label = "Amount", Type = ReportParameterType.Decimal },
                new ReportParameterResult { Name = "OnDate", Label = "On Date", Type = ReportParameterType.Date },
                new ReportParameterResult { Name = "Active", Label = "Active", Type = ReportParameterType.Boolean }
            ];

            /// <summary>Gets the database of the report.</summary>
            protected override ReportDatabase Database => ReportDatabase.Parish;

            /// <summary>Gets the procedure of the report (a test name; nothing runs it).</summary>
            protected override string Procedure => "Report.usp_AllTypes_Get";

            /// <summary>
            /// Returns an empty report; these tests never build one.
            /// </summary>
            /// <param name="context">The request.</param>
            /// <param name="rows">The rows.</param>
            /// <returns>An empty report.</returns>
            protected override XtraReport CreateReport(ReportRequestContext context, List<TestRow> rows)
            {
                return new XtraReport();
            }
        }

        private readonly ReportParameterBinder _binder = new();

        [Fact]
        public void Bind_EveryTypeValid_ConvertsEachValue()
        {
            var result = _binder.Bind(new AllTypesDefinition(), new Dictionary<string, string?> { ["code"] = " AB1 ", ["Count"] = "42", ["Amount"] = "-12.50", ["OnDate"] = "2026-02-28", ["Active"] = "1" });

            Assert.True(result.IsValid);
            Assert.Equal("AB1", result.Values["Code"]);
            Assert.Equal(42L, result.Values["Count"]);
            Assert.Equal(-12.50m, result.Values["Amount"]);
            Assert.Equal(new DateTime(2026, 2, 28), result.Values["OnDate"]);
            Assert.Equal(true, result.Values["Active"]);
        }

        [Fact]
        public void Bind_OptionalValuesMissing_GivesNullForEach()
        {
            var result = _binder.Bind(new AllTypesDefinition(), new Dictionary<string, string?>());

            Assert.True(result.IsValid);
            Assert.Equal(5, result.Values.Count);
            Assert.All(result.Values.Values, Assert.Null);
        }

        [Theory]
        [InlineData("Count", "4.5", "Count Has An Invalid Value.")]
        [InlineData("Amount", "1,000", "Amount Has An Invalid Value.")]
        [InlineData("OnDate", "28-02-2026", "On Date Has An Invalid Value.")]
        [InlineData("Active", "yes", "Active Has An Invalid Value.")]
        [InlineData("Code", "ABCDEF", "Code Is Too Long.")]
        [InlineData("Unknown", "1", "The Parameter Unknown Is Not Known For This Report.")]
        public void Bind_RefusedValue_ReturnsItsMessage(string name, string value, string message)
        {
            var result = _binder.Bind(new AllTypesDefinition(), new Dictionary<string, string?> { [name] = value });

            Assert.False(result.IsValid);
            Assert.Equal(message, result.ErrorMessage);
        }

        [Fact]
        public void Bind_RequiredValueBlank_ReturnsRequiredMessage()
        {
            var result = _binder.Bind(new TestReportDefinition(), new Dictionary<string, string?> { ["FromDate"] = "  " });

            Assert.Equal("From Date Is Required.", result.ErrorMessage);
        }
    }
}
