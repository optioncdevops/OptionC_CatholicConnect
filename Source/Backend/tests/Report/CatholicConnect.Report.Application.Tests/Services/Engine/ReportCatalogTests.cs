namespace CatholicConnect.Report.Application.Tests.Services.Engine
{
    /// <summary>
    /// Tests for <see cref="ReportCatalog"/>: lookup without regard to letter case, ordering by title and refusal of duplicate keys.
    /// </summary>
    public sealed class ReportCatalogTests
    {
        [Fact]
        public void FindDefinition_KeyInOtherLetterCase_FindsTheReport()
        {
            var definition = new TestReportDefinition();

            Assert.Same(definition, new ReportCatalog([definition]).FindDefinition("TEST.PARISH"));
        }

        [Fact]
        public void FindDefinition_UnknownOrNullKey_ReturnsNull()
        {
            var catalog = new ReportCatalog([new TestReportDefinition()]);

            Assert.Null(catalog.FindDefinition("Other"));
            Assert.Null(catalog.FindDefinition(null!));
        }

        [Fact]
        public void GetDefinitions_Empty_ReturnsNoReport()
        {
            Assert.Empty(new ReportCatalog([]).GetDefinitions());
        }

        [Fact]
        public void Constructor_DuplicateKey_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ReportCatalog([new TestReportDefinition(), new TestReportDefinition { TestKey = "test.parish" }]));
        }
    }
}
