namespace CatholicConnect.AIAssistant.Application.Tests.Services.AINavigation
{
    /// <summary>
    /// Tests for the page finder read texts of the Infrastructure project (<see cref="CatholicConnect.AIAssistant.Infrastructure.QueryText.AIChatFinderPages"/> and <see cref="CatholicConnect.AIAssistant.Infrastructure.QueryText.AIChatPublishedVersion"/>): they read only the Published pages of one portal,
    /// are bounded, use named parameters from <c>Params</c>, and select the columns of <see cref="AIChatFinderPageResult"/> by name.
    /// </summary>
    public class AIChatFinderQueryTextTests
    {
        /// <summary>The finder read takes the Published version (Status 2) of the portal, the pages of Kind 1 with a route, the parent's titles, a TOP bound and a stable order.</summary>
        [Fact]
        public void FinderPages_ReadsThePublishedPagesOfOnePortal_Bounded()
        {
            string sql = CatholicConnect.AIAssistant.Infrastructure.QueryText.AIChatFinderPages;

            Assert.Contains("v.PortalCode = @PortalCode", sql, StringComparison.Ordinal);
            Assert.Contains("v.Status = 2", sql, StringComparison.Ordinal);
            Assert.Contains("p.Kind = 1", sql, StringComparison.Ordinal);
            Assert.Contains("p.RoutePath IS NOT NULL", sql, StringComparison.Ordinal);
            Assert.Contains("TOP (@MaxRows)", sql, StringComparison.Ordinal);
            Assert.Contains("LEFT JOIN AIAssistant.KnowledgePage AS g ON g.Id = p.ParentId", sql, StringComparison.Ordinal);
            Assert.Contains("ORDER BY p.SortOrder, p.Id", sql, StringComparison.Ordinal);
            Assert.DoesNotContain("SELECT *", sql, StringComparison.Ordinal);
        }

        /// <summary>Every column of the result class is selected by its own name or alias, and the parameters are the constants of Params.</summary>
        [Fact]
        public void FinderPages_SelectsTheColumnsOfTheResult_WithTheParamsConstants()
        {
            string sql = CatholicConnect.AIAssistant.Infrastructure.QueryText.AIChatFinderPages;

            foreach (string column in new[] { "p.RoutePath", "p.TitleEn", "p.TitleEs", "g.TitleEn AS ParentTitleEn", "g.TitleEs AS ParentTitleEs", "p.PurposeEn" })
            {
                Assert.Contains(column, sql, StringComparison.Ordinal);
            }

            Assert.Equal(["ParentTitleEn", "ParentTitleEs", "PurposeEn", "RoutePath", "TitleEn", "TitleEs"], typeof(AIChatFinderPageResult).GetProperties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.Equal("@PortalCode", CatholicConnect.AIAssistant.Infrastructure.Params.Common.PortalCode);
            Assert.Equal("@MaxRows", CatholicConnect.AIAssistant.Infrastructure.Params.AIChat.MaxRows);
            Assert.Contains(CatholicConnect.AIAssistant.Infrastructure.Params.AIChat.MaxRows, sql, StringComparison.Ordinal);
            Assert.InRange(AIChatLimits.FinderMaxPages, 250, 1000);
        }

        /// <summary>The version read is one Published row of the portal.</summary>
        [Fact]
        public void PublishedVersion_ReadsTheNumberOfThePublishedVersion()
        {
            string sql = CatholicConnect.AIAssistant.Infrastructure.QueryText.AIChatPublishedVersion;

            Assert.Contains("v.VersionNumber", sql, StringComparison.Ordinal);
            Assert.Contains("v.PortalCode = @PortalCode", sql, StringComparison.Ordinal);
            Assert.Contains("v.Status = 2", sql, StringComparison.Ordinal);
        }

        /// <summary>The finder read selects the same pages as the navigation card read: Published, Kind 1, with a route.</summary>
        [Fact]
        public void FinderPages_SelectsThePagesTheCardCanOpen()
        {
            Assert.Contains("v.Status = 2 AND p.Kind = 1", CatholicConnect.AIAssistant.Infrastructure.QueryText.AIChatNavigationPages, StringComparison.Ordinal);
            Assert.Contains("v.Status = 2 AND p.Kind = 1", CatholicConnect.AIAssistant.Infrastructure.QueryText.AIChatFinderPages, StringComparison.Ordinal);
        }
    }
}
