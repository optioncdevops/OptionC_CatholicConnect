namespace CatholicConnect.AIAssistant.Application.Tests.Services.AINavigation
{
    /// <summary>
    /// Tests the page finder against the real pages of both portals (the committed knowledge snapshots <c>scripts/ai-knowledge/snapshots/{diocese,parish}.json</c>): every menu or detail page, asked for by its own title
    /// ("Where is the Family Statistics page?"), must be on the card the finder builds (at most three pages), so a user who asks for a page is never answered with the wrong link. Pages whose route is an add, edit, view, import,
    /// clone or print form are reached from their list page and are not asked for by name. A title that holds a change word (Post, Bulk Edit Families) is a change request to the chat, not a find request, and is left out.
    /// </summary>
    public class AIPageFinderCatalogTests
    {
        private static readonly string[] _formPrefixes = ["/add-", "/edit-", "/view-", "/import-", "/clone-", "/print-"];

        private static string[] Snapshot(string portal)
        {
            string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "..", "..", ".."));
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "scripts", "ai-knowledge", "snapshots", $"{portal}.json")));
            var pages = document.RootElement.GetProperty("pages").EnumerateArray().ToList();
            var titles = pages.ToDictionary(page => page.GetProperty("code").GetString()!, page => page.GetProperty("title").GetString()!);
            return [.. pages.Where(page => page.GetProperty("kind").GetInt32() == 1 && !string.IsNullOrWhiteSpace(page.GetProperty("route").GetString())).Select(page =>
            {
                string? parent = page.GetProperty("parent").ValueKind == JsonValueKind.String ? page.GetProperty("parent").GetString() : null;
                return $"{page.GetProperty("route").GetString()}|{page.GetProperty("title").GetString()}|{(parent is not null && titles.TryGetValue(parent, out string? parentTitle) ? parentTitle : string.Empty)}";
            })];
        }

        /// <summary>Every page of the portal that is asked for by its own title is on the card (within the three pages a card holds).</summary>
        [Theory]
        [InlineData("diocese")]
        [InlineData("parish")]
        public void EveryPage_AskedForByItsTitle_IsOnTheCard(string portal)
        {
            var pages = Snapshot(portal).Select(row => row.Split('|')).Select(cells => new AIChatFinderPageResult { RoutePath = cells[0], TitleEn = cells[1], TitleEs = cells[1], ParentTitleEn = cells[2], ParentTitleEs = cells[2] }).ToList();
            Assert.True(pages.Count > 100);
            var missed = new List<string>();
            foreach (var page in pages.Where(page => !_formPrefixes.Any(prefix => page.RoutePath.StartsWith(prefix, StringComparison.Ordinal)) && !AIAccessNotice.AsksForChange([page.TitleEn])))
            {
                string question = $"Where is the {page.TitleEn} page?";
                var routes = AIPageFinder.IsFindRequest(question) ? AIPageFinder.Rank(pages, AIPageFinder.ExtractTerms(question), "en") : [];
                if (!routes.Contains(page.RoutePath, StringComparer.OrdinalIgnoreCase))
                {
                    missed.Add($"{page.RoutePath} ({page.TitleEn})");
                }
            }

            Assert.True(missed.Count == 0, $"Not found by title: {string.Join(", ", missed)}");
        }
    }
}
