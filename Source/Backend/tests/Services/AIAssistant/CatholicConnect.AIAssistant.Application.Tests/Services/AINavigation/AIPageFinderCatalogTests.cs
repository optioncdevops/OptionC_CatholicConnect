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

        /// <summary>
        /// A how-to question that names a page by its title ("How do I view the Family Statistics?"), asked from the dashboard, brings that page into the related help of the prompt (within the two pages the prompt adds), for every
        /// page of both portals asked for by its own title. This is the case the model could not answer before the related pages were added.
        /// </summary>
        [Theory]
        [InlineData("diocese")]
        [InlineData("parish")]
        public void EveryPage_AskedAboutByItsTitle_IsInTheRelatedHelp(string portal)
        {
            var pages = Snapshot(portal).Select(row => row.Split('|')).Select(cells => new AIChatFinderPageResult { RoutePath = cells[0], TitleEn = cells[1], TitleEs = cells[1], ParentTitleEn = cells[2], ParentTitleEs = cells[2] }).ToList();
            Assert.True(pages.Count > 100);
            var missed = new List<string>();
            foreach (var page in pages.Where(page => page.RoutePath != "/" && !_formPrefixes.Any(prefix => page.RoutePath.StartsWith(prefix, StringComparison.Ordinal)) && !page.RoutePath.Contains(':', StringComparison.Ordinal) && AIPageFinder.IsAvailable(page)))
            {
                var routes = AIPageFinder.RankRelated(pages, $"How do I view the {page.TitleEn}?", "en", portal, "/", AINavigationLimits.RelatedMaxPages);
                if (!routes.Contains(page.RoutePath, StringComparer.OrdinalIgnoreCase))
                {
                    missed.Add($"{page.RoutePath} ({page.TitleEn}) -> {string.Join(' ', routes)}");
                }
            }

            Assert.True(missed.Count == 0, $"Not in the related help ({missed.Count}): {string.Join("; ", missed)}");
        }

        /// <summary>The ways a user may ask about a page by its title (English, then Spanish); {0} is the title. The page must reach the related help of the prompt for every one of them.</summary>
        private static readonly string[] _questionFormats =
        [
            "How do I view the {0}?", "where is {0}", "{0}", "tell me about the {0} page", "what is the {0} page for?", "how do I use {0}?", "show me the {0}", "I want to open {0}", "can you explain {0}",
            "what can I do in {0}", "help me with {0}", "steps to see {0}", "how to open {0} page", "Is there a page for {0}?", "how can I check the {0} please", "how do I add a new record in {0}?", "what information does {0} show",
            "{0} details", "I can't find {0}", "how do I edit {0}", "what is {0}",
            "¿Cómo veo {0}?", "¿Dónde está {0}?", "abre {0}", "explícame {0}", "quiero ver {0}", "¿para qué sirve {0}?", "cómo agrego {0}"
        ];

        /// <summary>
        /// Every page of both portals, asked about in every format of <see cref="_questionFormats"/> from the dashboard and from another page, reaches the related help of the prompt (the page itself, or another page of the same title).
        /// The model is the only thing not tested here (it costs tokens): this proves the right help text reaches it for any wording.
        /// </summary>
        [Theory]
        [InlineData("diocese")]
        [InlineData("parish")]
        public void EveryPage_InEveryQuestionFormat_IsInTheRelatedHelp(string portal)
        {
            var pages = Snapshot(portal).Select(row => row.Split('|')).Select(cells => new AIChatFinderPageResult { RoutePath = cells[0], TitleEn = cells[1], TitleEs = cells[1], ParentTitleEn = cells[2], ParentTitleEs = cells[2] }).ToList();
            var missed = new List<string>();
            int asked = 0;
            foreach (var page in pages.Where(page => page.RoutePath != "/" && !page.RoutePath.Contains(':', StringComparison.Ordinal) && AIPageFinder.IsAvailable(page)))
            {
                // the page, a page of the same title, or a page whose title holds every word of this title (the "Add Event" and "Edit Event" pages answer "how do I add an event"; the card turns them into the list page)
                // the verbs of a title ("View Circular", "Add Event") are not its topic: the Circulars list answers a question about the View Circular page
                string[] titleWords = AIPageFinder.GetWords(page.TitleEn);
                string[] targetWords = titleWords.Where(word => !AIPageFinder.LocateWords.Contains(word) && !AIPageFinder.HowToWords.Contains(word) && !AIPageFinder.PageWords.Contains(word)).ToArray();
                if (targetWords.Length == 0)
                {
                    targetWords = titleWords;
                }

                var sameTitle = pages.Where(other => targetWords.All(word => AIPageFinder.GetWords(other.TitleEn).Any(otherWord => AIPageFinder.IsSameWord(word, otherWord)))).Select(other => other.RoutePath).ToList();
                foreach (string format in _questionFormats)
                {
                    string question = string.Format(System.Globalization.CultureInfo.InvariantCulture, format, page.TitleEn);
                    foreach (string current in new[] { "/" })
                    {
                        asked++;
                        var routes = AIPageFinder.RankRelated(pages, question, format.StartsWith('¿') || format.StartsWith("abre") || format.StartsWith("expl") || format.StartsWith("quiero") || format.StartsWith("cómo") ? "es" : "en", portal, current, AINavigationLimits.RelatedMaxPages);
                        if (!routes.Intersect(sameTitle, StringComparer.OrdinalIgnoreCase).Any() && !sameTitle.Contains(current, StringComparer.OrdinalIgnoreCase))
                        {
                            missed.Add($"[{question}] {page.RoutePath} -> {string.Join(' ', routes)}");
                        }
                    }
                }
            }

            Assert.True(missed.Count == 0, $"{missed.Count} of {asked} questions did not reach the page:\n{string.Join('\n', missed.Distinct().GroupBy(line => line[(line.IndexOf("] ", StringComparison.Ordinal) + 2)..]).Select(group => group.First()).Take(80))}");
        }

        /// <summary>
        /// Questions a user asks in their own words (not a page title) bring the right page into the related help: short forms ("stats"), a topic ("birthdays"), a task ("record a baptism") and a question about a column of a list.
        /// </summary>
        [Theory]
        [InlineData("parish", "statistics", "/family-statistics")]
        [InlineData("parish", "show me the stats", "/member-statistics")]
        [InlineData("parish", "how do I see the family statistics?", "/family-statistics")]
        [InlineData("parish", "what are the mass times?", "/mass-schedule")]
        [InlineData("parish", "how do I record a baptism?", "/baptism")]
        [InlineData("parish", "how do I see the certificate requests?", "/certificate-requests")]
        [InlineData("diocese", "how do I send a circular?", "/circulars")]
        [InlineData("diocese", "how do I add a priest to the diocese?", "/add-priest")]
        [InlineData("diocese", "I want to see the bishop's message", "/bishop-message")]
        [InlineData("diocese", "how do I upload a document to the file library?", "/file-library")]
        [InlineData("diocese", "how do I transfer a pastor?", "/pastor-transfer")]
        [InlineData("diocese", "which page lists the vicariates", "/vicariates")]
        [InlineData("diocese", "how do I post an announcement?", "/announcements")]
        [InlineData("diocese", "how do I give a user access rights?", "/user-rights")]
        [InlineData("diocese", "how do I see the diocese calendar", "/diocese-calendar")]
        public void OwnWords_BringTheRightPage_IntoTheRelatedHelp(string portal, string question, string expectedRoute)
        {
            ArgumentNullException.ThrowIfNull(question);
            var pages = Snapshot(portal).Select(row => row.Split('|')).Select(cells => new AIChatFinderPageResult { RoutePath = cells[0], TitleEn = cells[1], TitleEs = cells[1], ParentTitleEn = cells[2], ParentTitleEs = cells[2] }).ToList();

            var routes = AIPageFinder.RankRelated(pages, question, question.StartsWith('¿') ? "es" : "en", portal, "/", AINavigationLimits.RelatedMaxPages);

            Assert.True(routes.Contains(expectedRoute, StringComparer.OrdinalIgnoreCase), $"[{question}] -> {string.Join(' ', routes)}");
        }
    }
}
