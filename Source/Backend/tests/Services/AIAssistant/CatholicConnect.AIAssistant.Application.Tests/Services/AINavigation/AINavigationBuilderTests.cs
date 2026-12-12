namespace CatholicConnect.AIAssistant.Application.Tests.Services.AINavigation
{
    /// <summary>
    /// Tests for <see cref="AINavigationBuilder"/> and <see cref="AIChatRuleEngine.FindRoutes"/>: which routes of a reply become card pages, the menu path and buttons from the catalog rows, and that a page the role may not
    /// open, a page whose right cannot be known and a page that needs a chosen record never produce a link that would not work.
    /// </summary>
    public class AINavigationBuilderTests
    {
        private static readonly IReadOnlyCollection<int> _none = [];

        private static AIChatNavigationRowResult Row(int root, int depth, int id, string title, string? route, byte kind = 1, int? feature = null, string? spanish = null)
        {
            return new AIChatNavigationRowResult { RootId = root, Depth = depth, Id = id, Kind = kind, RoutePath = route, TitleEn = title, TitleEs = spanish ?? string.Empty, SourceFeatureId = feature };
        }

        /// <summary>The rows the catalog read returns for /commissions: the page, its menu group, and its add page.</summary>
        private static List<AIChatNavigationRowResult> CommissionRows()
        {
            return
            [
                Row(20, 0, 20, "Commissions", "/commissions", feature: 20, spanish: "Comisiones"),
                Row(20, 1, 3, "Group Ministries", null, kind: 0, spanish: "Ministerios de grupo"),
                Row(20, -1, 21, "Add Commission", "/add-commission")
            ];
        }

        // ---- the routes of a reply ----

        /// <summary>The routes of a reply are found in order, lower case, each once; a web address, an e-mail and a plain word are not routes.</summary>
        [Fact]
        public void FindRoutes_ReadsPortalRoutesInOrder()
        {
            var routes = AIChatRuleEngine.FindRoutes("Open `/Commissions` then /add-commission, and /commissions again. See https://example.org/page or a@b.org.");

            Assert.Equal(["/commissions", "/add-commission"], routes);
            Assert.Empty(AIChatRuleEngine.FindRoutes(null));
            Assert.Empty(AIChatRuleEngine.FindRoutes("No page named here."));
        }

        // ---- the card ----

        /// <summary>A menu page the role may open gets its title, the menu path from the group, the route and, with the Write right, the add button.</summary>
        [Fact]
        public void Build_MenuPage_HasPathRouteAndAddButton()
        {
            var card = AINavigationBuilder.Build(CommissionRows(), ["/commissions"], "en", [20], [20], true);

            var page = Assert.Single(Assert.IsType<AINavigationCardResult>(card).Pages);
            Assert.Equal(("Commissions", "/commissions"), (page.Title, page.Route));
            Assert.Equal(["Group Ministries", "Commissions"], page.Path);
            var link = Assert.Single(page.Links);
            Assert.Equal(("Add Commission", "/add-commission"), (link.Label, link.Route));
        }

        /// <summary>Read only: the page opens but no add button is offered (the portal would refuse the add).</summary>
        [Fact]
        public void Build_ReadOnlyRole_HasNoAddButton()
        {
            var page = Assert.Single(AINavigationBuilder.Build(CommissionRows(), ["/commissions"], "en", [20], _none, true)!.Pages);

            Assert.Empty(page.Links);
        }

        /// <summary>No Read right: no card at all, and a page with no menu feature anywhere in its chain is left out (its right cannot be known).</summary>
        [Fact]
        public void Build_NoRightOrUnknownRight_GivesNoCard()
        {
            Assert.Null(AINavigationBuilder.Build(CommissionRows(), ["/commissions"], "en", _none, _none, true));

            var unlisted = new List<AIChatNavigationRowResult> { Row(7, 0, 7, "Hidden Page", "/hidden-page") };
            Assert.Null(AINavigationBuilder.Build(unlisted, ["/hidden-page"], "en", [20, 7], [20, 7], true));
        }

        /// <summary>An add page needs the Write right (Read is not enough) and its path runs from the group through the list page to the add page.</summary>
        [Fact]
        public void Build_AddPage_NeedsTheWriteRight()
        {
            var rows = new List<AIChatNavigationRowResult>
            {
                Row(21, 0, 21, "Add Commission", "/add-commission"),
                Row(21, 1, 20, "Commissions", "/commissions", feature: 20),
                Row(21, 2, 3, "Group Ministries", null, kind: 0)
            };

            Assert.Null(AINavigationBuilder.Build(rows, ["/add-commission"], "en", [20], _none, true));
            var page = Assert.Single(AINavigationBuilder.Build(rows, ["/add-commission"], "en", [20], [20], true)!.Pages);
            Assert.Equal(("Add Commission", "/add-commission"), (page.Title, page.Route));
            Assert.Equal(["Group Ministries", "Commissions", "Add Commission"], page.Path);
            Assert.Empty(page.Links);
        }

        /// <summary>A page that needs a chosen record (an edit page) is shown as the menu page it belongs to, never as a link to the empty form.</summary>
        [Fact]
        public void Build_EditPage_IsShownAsItsMenuPage()
        {
            var rows = new List<AIChatNavigationRowResult>
            {
                Row(22, 0, 22, "Edit Commission", "/edit-commission"),
                Row(22, 1, 20, "Commissions", "/commissions", feature: 20),
                Row(22, 2, 3, "Group Ministries", null, kind: 0)
            };

            var page = Assert.Single(AINavigationBuilder.Build(rows, ["/edit-commission"], "en", [20], _none, true)!.Pages);

            Assert.Equal(("Commissions", "/commissions"), (page.Title, page.Route));
            Assert.Equal(["Group Ministries", "Commissions"], page.Path);
        }

        /// <summary>The Spanish chat gets the Spanish titles, and a blank Spanish title falls back to the English one.</summary>
        [Fact]
        public void Build_Spanish_UsesSpanishTitlesWithFallback()
        {
            var page = Assert.Single(AINavigationBuilder.Build(CommissionRows(), ["/commissions"], "es", [20], [20], true)!.Pages);

            Assert.Equal("Comisiones", page.Title);
            Assert.Equal(["Ministerios de grupo", "Comisiones"], page.Path);
            Assert.Equal("Add Commission", page.Links[0].Label);
        }

        /// <summary>A reply that names a page and its add page gets one page with the button, not two cards; a route that is not a Published page is skipped; repeated pages are shown once.</summary>
        [Fact]
        public void Build_PageAndItsAddPage_IsOneCardPage()
        {
            var rows = CommissionRows();
            rows.AddRange([Row(21, 0, 21, "Add Commission", "/add-commission"), Row(21, 1, 20, "Commissions", "/commissions", feature: 20), Row(21, 2, 3, "Group Ministries", null, kind: 0)]);

            var card = AINavigationBuilder.Build(rows, ["/commissions", "/add-commission", "/unknown", "/commissions"], "en", [20], [20], true);

            var page = Assert.Single(card!.Pages);
            Assert.Equal("/commissions", page.Route);
            Assert.Single(page.Links);
        }

        /// <summary>At most three pages are shown, the first ones named.</summary>
        [Fact]
        public void Build_ManyPages_ShowsAtMostThree()
        {
            var rows = Enumerable.Range(1, 5).Select(number => Row(number, 0, number, $"Page {number}", $"/page-{number}", feature: number)).ToList();

            var card = AINavigationBuilder.Build(rows, [.. Enumerable.Range(1, 5).Select(number => $"/page-{number}")], "en", [1, 2, 3, 4, 5], _none, true);

            Assert.Equal(["/page-1", "/page-2", "/page-3"], card!.Pages.Select(page => page.Route));
        }

        // ---- the list page by default ----

        /// <summary>By default (the user did not ask to add or change anything) a menu page opens as the list page with no add button, even for a role that may write.</summary>
        [Fact]
        public void Build_DefaultListPage_HasNoAddButton()
        {
            var page = Assert.Single(AINavigationBuilder.Build(CommissionRows(), ["/commissions"], "en", [20], [20], false)!.Pages);

            Assert.Equal(("Commissions", "/commissions"), (page.Title, page.Route));
            Assert.Equal(["Group Ministries", "Commissions"], page.Path);
            Assert.Empty(page.Links);
        }

        /// <summary>A reply that names an add page gives the list page it belongs to, with its menu path, when the user did not ask to add anything; the Write right is not needed for it.</summary>
        [Fact]
        public void Build_AddPageNamed_ShowsTheListPageByDefault()
        {
            var rows = new List<AIChatNavigationRowResult>
            {
                Row(21, 0, 21, "Add Commission", "/add-commission"),
                Row(21, 1, 20, "Commissions", "/commissions", feature: 20),
                Row(21, 2, 3, "Group Ministries", null, kind: 0)
            };

            var page = Assert.Single(AINavigationBuilder.Build(rows, ["/add-commission"], "en", [20], _none, false)!.Pages);

            Assert.Equal(("Commissions", "/commissions"), (page.Title, page.Route));
            Assert.Equal(["Group Ministries", "Commissions"], page.Path);
            Assert.Empty(page.Links);
            Assert.Null(AINavigationBuilder.Build(rows, ["/add-commission"], "en", _none, [20], false));
        }

        /// <summary>The list page and the add page it holds are shown once: naming both gives the list page only, and the add button appears only when add pages are included.</summary>
        [Fact]
        public void Build_ListAndAddNamed_ShowOnePageByDefault()
        {
            var rows = new List<AIChatNavigationRowResult>
            {
                Row(20, 0, 20, "Commissions", "/commissions", feature: 20),
                Row(20, 1, 3, "Group Ministries", null, kind: 0),
                Row(20, -1, 21, "Add Commission", "/add-commission"),
                Row(21, 0, 21, "Add Commission", "/add-commission"),
                Row(21, 1, 20, "Commissions", "/commissions", feature: 20),
                Row(21, 2, 3, "Group Ministries", null, kind: 0)
            };

            var byDefault = AINavigationBuilder.Build(rows, ["/commissions", "/add-commission"], "en", [20], [20], false)!;
            var withAdd = AINavigationBuilder.Build(rows, ["/commissions", "/add-commission"], "en", [20], [20], true)!;

            Assert.Equal(["/commissions"], byDefault.Pages.Select(page => page.Route));
            Assert.Empty(byDefault.Pages[0].Links);
            Assert.Equal(["/commissions"], withAdd.Pages.Select(page => page.Route));
            Assert.Equal("/add-commission", Assert.Single(withAdd.Pages[0].Links).Route);
        }

        /// <summary>The features asked about are the menu features of the pages and their parents, and the Write right is read only when an add page is among the rows.</summary>
        [Fact]
        public void FeatureIds_AndWriteNeed_ReadTheRows()
        {
            var rows = CommissionRows();

            Assert.Equal([20], AINavigationBuilder.GetFeatureIds(rows));
            Assert.True(AINavigationBuilder.NeedsWriteRight(rows));
            Assert.False(AINavigationBuilder.NeedsWriteRight([Row(1, 0, 1, "Families", "/families", feature: 3)]));
        }
    }
}
