namespace CatholicConnect.AIAssistant.Application.Services.AINavigation
{
    /// <summary>
    /// Builds the navigation card from the pages of the Published knowledge catalog (pure functions: no database, no clock). A page is on the card only when its title, route and menu path come from the catalog and the
    /// signed-in role holds the right for it; nothing is taken from the model but the routes its reply names, and every route is checked against the catalog first.
    /// </summary>
    public static class AINavigationBuilder
    {
        /// <summary>
        /// Returns the menu features of the rows (the pages and their parents), ascending, each once.
        /// </summary>
        /// <param name="rows">The rows of the catalog read.</param>
        /// <returns>The feature ids.</returns>
        public static IReadOnlyList<int> GetFeatureIds(IEnumerable<AIChatNavigationRowResult> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            return [.. rows.Where(row => row.SourceFeatureId is > 0).Select(row => row.SourceFeatureId!.Value).Distinct().Order()];
        }

        /// <summary>
        /// Says whether the rows need the Write right to be judged: an add page is on them (the page itself or a child page).
        /// </summary>
        /// <param name="rows">The rows of the catalog read.</param>
        /// <returns>True when the Write right is needed.</returns>
        public static bool NeedsWriteRight(IEnumerable<AIChatNavigationRowResult> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            return rows.Any(row => row.Depth <= 0 && IsAddRoute(row.RoutePath));
        }

        /// <summary>
        /// Builds the card for the routes a reply names.
        /// </summary>
        /// <remarks>
        /// Business Logic: Each route that is a Published page gives one card page. A menu page is opened as it is; any other page that needs a record chosen on its
        /// list (an edit or detail page) is shown as the menu page it belongs to, because a link to it would open an empty form. THE LIST PAGE IS THE DEFAULT: with <paramref name="includeAddPages"/> false (the user did
        /// not ask to add or change anything) a menu page carries no add button, and an add page the reply names (route starts with /add-) is shown as the list page it belongs to (its nearest parent page); only with
        /// <paramref name="includeAddPages"/> true is an add page opened as it is and does a menu page carry the add buttons of its children. The right is read for the menu feature (the page's own, else the nearest parent's):
        /// Read for a menu page, Read/Write for an add page and for the add buttons of a menu page. A page with no menu feature anywhere in its chain is left out (its right cannot be known: fail closed). The menu path is
        /// the titles of the parents from the menu group to the page. A page is shown once; an add page that is already a button of another page is not shown again; at most <see cref="AINavigationLimits.MaxPages"/> pages.
        /// </remarks>
        /// <param name="rows">The rows of the catalog read for the routes.</param>
        /// <param name="routes">The routes the reply names, in the order of the reply.</param>
        /// <param name="language">The chat language: en or es (anything else is English).</param>
        /// <param name="readable">The features on which the role holds a Read right (Read Only or Read/Write).</param>
        /// <param name="writable">The features on which the role holds the Read/Write right.</param>
        /// <param name="includeAddPages">True when the user asked to add or change something: add pages and add buttons are shown; false for the list page only.</param>
        /// <returns>The card; null when no page is left.</returns>
        public static AINavigationCardResult? Build(IReadOnlyList<AIChatNavigationRowResult> rows, IReadOnlyList<string> routes, string language, IReadOnlyCollection<int> readable, IReadOnlyCollection<int> writable, bool includeAddPages)
        {
            ArgumentNullException.ThrowIfNull(rows);
            ArgumentNullException.ThrowIfNull(routes);
            ArgumentNullException.ThrowIfNull(readable);
            ArgumentNullException.ThrowIfNull(writable);
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            var pages = new List<AINavigationPageResult>();
            foreach (string route in routes)
            {
                var root = rows.FirstOrDefault(row => row.Depth == 0 && string.Equals(row.RoutePath, route, StringComparison.OrdinalIgnoreCase));
                if (root is null)
                {
                    continue;
                }

                var chain = rows.Where(row => row.RootId == root.RootId && row.Depth >= 0).OrderBy(row => row.Depth).ToList();
                // An add page is opened as it is only when the user asked to add or change something; otherwise it is shown as the list page it belongs to (the first parent page with a menu feature)
                bool isAdd = includeAddPages && IsAddRoute(root.RoutePath);
                var entry = isAdd ? root : chain.FirstOrDefault(row => row.Kind == 1 && !string.IsNullOrEmpty(row.RoutePath) && !IsAddRoute(row.RoutePath) && row.SourceFeatureId is > 0);
                int? featureId = isAdd ? chain.Select(row => row.SourceFeatureId).FirstOrDefault(feature => feature is > 0) : entry?.SourceFeatureId;
                if (entry is null || featureId is null || !(isAdd ? writable : readable).Contains(featureId.Value) || pages.Any(page => string.Equals(page.Route, entry.RoutePath, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var links = includeAddPages && entry == root && !isAdd && writable.Contains(featureId.Value)
                    ? rows.Where(row => row.RootId == root.RootId && row.Depth == -1 && IsAddRoute(row.RoutePath)).Take(AINavigationLimits.MaxLinksPerPage).Select(row => new AINavigationLinkResult { Label = Title(row, spanish), Route = row.RoutePath! }).ToList()
                    : [];
                pages.Add(new AINavigationPageResult
                {
                    Title = Title(entry, spanish),
                    Path = [.. chain.Where(row => row.Depth >= entry.Depth).OrderByDescending(row => row.Depth).Select(row => Title(row, spanish))],
                    Route = entry.RoutePath!,
                    Links = links
                });
            }

            // An add page that is already a button of another page is not shown a second time
            var buttons = pages.SelectMany(page => page.Links.Select(link => link.Route)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var shown = pages.Where(page => !buttons.Contains(page.Route)).Take(AINavigationLimits.MaxPages).ToList();
            return shown.Count == 0 ? null : new AINavigationCardResult { Pages = shown };
        }

        /// <summary>
        /// Says whether a route is an add page.
        /// </summary>
        /// <param name="route">The route; may be null.</param>
        /// <returns>True when it starts with /add-.</returns>
        public static bool IsAddRoute(string? route)
        {
            return route is not null && route.StartsWith(AINavigationLimits.AddRoutePrefix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Returns the title of a row in the chat language; the English title when the Spanish one is blank.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="spanish">True for Spanish.</param>
        /// <returns>The title.</returns>
        public static string Title(AIChatNavigationRowResult row, bool spanish)
        {
            ArgumentNullException.ThrowIfNull(row);
            return spanish && !string.IsNullOrWhiteSpace(row.TitleEs) ? row.TitleEs.Trim() : row.TitleEn.Trim();
        }
    }
}
