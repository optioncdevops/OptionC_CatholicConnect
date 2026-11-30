namespace CatholicConnect.Report.API.Tests.Reports
{
    /// <summary>
    /// Tests for <see cref="PrintMenu"/>: every report of the Report Portal list opens in LayoutFactory, its names are unique, its filters are
    /// URL parameters the report storage reads, and Find matches a name regardless of case.
    /// </summary>
    public class PrintMenuTests
    {
        public static TheoryData<string> Names()
        {
            var names = new TheoryData<string>();
            foreach (var item in PrintMenu.Items)
            {
                names.Add(item.Name);
            }

            return names;
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void Items_EveryReport_OpensInTheLayoutFactory(string name)
        {
            using var report = LayoutFactory.GetReport(name);

            Assert.NotNull(report);
        }

        [Fact]
        public void Items_Names_AreUnique()
        {
            Assert.Equal(PrintMenu.Items.Count, PrintMenu.Items.Select(item => item.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }

        [Fact]
        public void Items_Filters_AreKnownUrlParameters()
        {
            string[] known = [PrintCatalog.SearchParameter, PrintCatalog.IsClosedParameter, PrintCatalog.SortByParameter, PrintCatalog.SortDescendingParameter];

            Assert.All(PrintMenu.Items.SelectMany(item => item.Filters), filter => Assert.Contains(filter.Key, known));
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void SampleParameters_EveryReport_IsAJsonObjectWithEveryParameterLeftOut(string name)
        {
            var item = PrintMenu.Find(name)!;

            using var json = JsonDocument.Parse(PrintMenu.SampleParameters(item));

            Assert.Equal(JsonValueKind.Object, json.RootElement.ValueKind);
            Assert.Equal(item.Filters.Select(filter => filter.Key), json.RootElement.EnumerateObject().Select(property => property.Name));
            foreach (var filter in item.Filters)
            {
                var value = json.RootElement.GetProperty(filter.Key);
                Assert.Equal(filter.Kind == PrintFilterKind.Toggle ? JsonValueKind.False : JsonValueKind.Null, value.ValueKind);
            }
        }

        [Fact]
        public void Section_EveryModule_HoldsExactlyItsReports()
        {
            int total = 0;
            foreach (var module in Enum.GetValues<PrintModule>())
            {
                var section = PrintMenu.Section(module.ToString());

                Assert.Equal(module, section.Module);
                Assert.All(section.Items, item => Assert.Equal(module, item.Module));
                total += section.Items.Count;
            }

            Assert.Equal(PrintMenu.Items.Count, total);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Unknown")]
        [InlineData("99")]
        public void Section_AbsentOrUnknownModule_ShowsDiocese(string? module)
        {
            Assert.Equal(PrintModule.Diocese, PrintMenu.Section(module).Module);
        }

        [Fact]
        public void ModuleLink_Module_AddsTheModuleQuery()
        {
            Assert.Equal("reports?module=Parish", ReportPortalPaths.ModuleLink(ReportPortalPaths.Root, PrintModule.Parish));
        }

        [Theory]
        [InlineData("DioceseList", true)]
        [InlineData("dioceselist", true)]
        [InlineData("Unknown", false)]
        [InlineData(null, false)]
        public void Find_Name_ReturnsTheReportWhenListed(string? name, bool expected)
        {
            Assert.Equal(expected, PrintMenu.Find(name) is not null);
        }
    }
}
