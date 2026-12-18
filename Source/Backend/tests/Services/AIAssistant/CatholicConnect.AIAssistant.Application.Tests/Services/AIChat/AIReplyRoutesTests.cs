namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIReplyRoutes"/>: the routes the model writes never reach the user as text. A route with a title becomes the page name in bold, a route in parentheses or on the closing "Pages:" line is removed,
    /// a route with no title is removed with the words that introduced it, and a text with no route is returned unchanged.
    /// </summary>
    public class AIReplyRoutesTests
    {
        private static readonly Dictionary<string, string> _titles = new(StringComparer.Ordinal)
        {
            ["/parishes"] = "Parish",
            ["/parish-profile"] = "Parish Profile",
            ["/add-parish"] = "Add Parish",
            ["/communication-center/:tab?"] = "Communication Center",
            ["/"] = "Dashboard"
        };

        private static string Humanize(string text)
        {
            return AIReplyRoutes.Humanize(text, route => _titles.GetValueOrDefault(route));
        }

        /// <summary>
        /// A text with no route comes back exactly as it was, so a plain answer is never touched.
        /// </summary>
        [Fact]
        public void Humanize_NoRoute_ReturnsTheSameText()
        {
            const string text = "Open the Parish page from the Main Menu.  Then choose **Add Parish**.\n\n- Name\n- City";

            Assert.Equal(text, Humanize(text));
        }

        /// <summary>
        /// The closing "Pages:" line (English or Spanish, with or without bold) is removed and nothing else is changed.
        /// </summary>
        /// <param name="line">The closing line.</param>
        [Theory]
        [InlineData("Pages: /parishes, /add-parish")]
        [InlineData("**Pages:** `/parishes`, `/add-parish`")]
        [InlineData("Páginas: /parishes /add-parish")]
        public void Humanize_PagesLine_IsRemoved(string line)
        {
            Assert.Equal("Open the Parish page.", Humanize($"Open the Parish page.\n\n{line}"));
        }

        /// <summary>
        /// The closing line of an answer drawn from the Dashboard names only the root route "/": it is removed like any other closing line, alone or beside named routes (QC item IMP-68: "Pages: /" was shown to the user).
        /// </summary>
        /// <param name="line">The closing line.</param>
        [Theory]
        [InlineData("Pages: /")]
        [InlineData("**Pages:** `/`")]
        [InlineData("Pages: /.")]
        [InlineData("Pages: /, /parishes")]
        [InlineData("Páginas: / /parishes")]
        public void Humanize_PagesLineWithTheRootRoute_IsRemoved(string line)
        {
            Assert.Equal("Your parish has 12 families.", Humanize($"Your parish has 12 families.\n\n{line}"));
        }

        /// <summary>
        /// The root route written as `/` inside a sentence is the Dashboard: it becomes its name in bold, or is removed in parentheses. A slash in plain text is not a route and the text is returned unchanged.
        /// </summary>
        [Fact]
        public void Humanize_RootRouteInASentence_BecomesTheDashboardName()
        {
            Assert.Equal("Open **Dashboard** to see the cards.", Humanize("Open `/` to see the cards."));
            Assert.Equal("Open the Dashboard to see the cards.", Humanize("Open the Dashboard (`/`) to see the cards."));
            const string plain = "Choose and/or pick 1/2 of the options in the list / grid.";
            Assert.Equal(plain, Humanize(plain));
        }

        /// <summary>
        /// A closing line that names only the root route and sits beside no other text leaves the answer unchanged when removing it would leave nothing, so the user never gets an empty answer.
        /// </summary>
        [Fact]
        public void Humanize_OnlyARootPagesLine_KeepsTheText()
        {
            Assert.Equal("Pages: /", Humanize("Pages: /"));
        }

        /// <summary>
        /// A route in parentheses is removed with its parentheses, and a route that opens a parenthesis ("(`/parishes`, via Main Menu)") leaves the rest of the parenthesis.
        /// </summary>
        [Fact]
        public void Humanize_RouteInParentheses_IsRemoved()
        {
            Assert.Equal("Open the Parish page to see the list.", Humanize("Open the Parish page (`/parishes`) to see the list."));
            Assert.Equal("Open the Parish page (via Main Menu > Parish) to see the list.", Humanize("Open the Parish page (`/parishes`, via Main Menu > Parish) to see the list."));
        }

        /// <summary>
        /// A route in the middle of a sentence becomes the page name in bold, with or without backticks, bold or a "route" word before it; a route with parameters is found by its base route.
        /// </summary>
        [Fact]
        public void Humanize_RouteInASentence_BecomesThePageName()
        {
            Assert.Equal("Go to **Parish** and choose **Add Parish**.", Humanize("Go to `/parishes` and choose **/add-parish**."));
            Assert.Equal("Go to **Parish Profile** now.", Humanize("Go to the route /parish-profile now."));
            Assert.Equal("Open **Communication Center** today.", Humanize("Open /communication-center/:tab? today."));
        }

        /// <summary>
        /// A route with no title is removed with the words that introduced it ("at /x" after "page") and the spaces are tidied.
        /// </summary>
        [Fact]
        public void Humanize_RouteWithNoTitle_IsRemovedAndTidied()
        {
            Assert.Equal("Open the Reports page, then choose Export.", Humanize("Open the Reports page at `/reports/unknown`, then choose Export."));
            Assert.Equal("Open and choose Add.", Humanize("Open /unknown and choose Add."));
        }

        /// <summary>
        /// When the title was just written before the route, the route is dropped and the title is not repeated.
        /// </summary>
        [Fact]
        public void Humanize_TitleAlreadyWritten_IsNotRepeated()
        {
            Assert.Equal("Open the Parish page for the list.", Humanize("Open the Parish page - `/parishes` for the list."));
        }

        /// <summary>
        /// The screenshot case: a summary with several backticked routes shows only page names, no route, and a bullet that held only a route is dropped.
        /// </summary>
        [Fact]
        public void Humanize_SummaryWithRoutes_LeavesNoRoute()
        {
            string text = "You can do these on the Parish page:\n- View the list (`/parishes`)\n- Open one parish (`/parish-profile`)\n- `/import-parish`\n- Add a parish: `/add-parish`\n\nPages: /parishes, /parish-profile, /add-parish";

            string result = Humanize(text);

            Assert.Empty(AIChatRuleEngine.FindRoutes(result));
            Assert.DoesNotContain("`", result, StringComparison.Ordinal);
            Assert.DoesNotContain("Pages:", result, StringComparison.Ordinal);
            Assert.Contains("- View the list", result, StringComparison.Ordinal);
            Assert.Contains("- Add a parish: **Add Parish**", result, StringComparison.Ordinal);
            Assert.DoesNotContain("import", result, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// A web address or a word with a slash is not a route and stays; a reply that is only a route is returned unchanged rather than empty.
        /// </summary>
        [Fact]
        public void Humanize_UrlAndOnlyRoute_AreKept()
        {
            Assert.Equal("Read https://example.org/help and yes/no.", Humanize("Read https://example.org/help and yes/no."));
            Assert.Equal("/parishes", AIReplyRoutes.Humanize("/parishes", _ => null));
        }
    }
}
