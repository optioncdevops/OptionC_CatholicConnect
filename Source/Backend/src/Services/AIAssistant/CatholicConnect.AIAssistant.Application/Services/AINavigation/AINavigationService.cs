namespace CatholicConnect.AIAssistant.Application.Services.AINavigation
{
    /// <summary>
    /// Business-logic implementation of IAINavigationService: the navigation card of the portal chat.
    /// Service Responsibility:
    /// - The card is built from the Published knowledge catalog and the signed-in role's rights, never by the model, with no model call and no tokens.
    /// - The portal, diocese, parish, user and role come only from UserContextData (the verified token).
    /// - Reads only; fails closed (a page whose right cannot be known is not shown) and never fails the chat.
    /// </summary>
    public class AINavigationService(IAIChatRepository chatRepository, IAIDataToolRepository dataToolRepository, IAIActionRepository actionRepository, IMemoryCache cache, UserContextData userContext, ILogger<AINavigationService> logger): IAINavigationService
    {
        #region GET Methods

        /// <summary>
        /// Builds the navigation card of a reply.
        /// </summary>
        /// <remarks>
        /// Purpose: Give the user the menu path and buttons to open the pages a reply names, so the user does not have to find them.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AINavigationService.BuildAsync() -> IAIChatRepository, IAIDataToolRepository and IAIActionRepository.
        /// Validation Details: The token must carry a user, a role and a diocese (and a parish on the Parish portal). Only routes that look like portal routes are read (AIChatRuleEngine.FindRoutes), the first
        /// AINavigationLimits.MaxRoutesRead of them.
        /// Business Logic: The routes are matched to the Published catalog of the portal (one read with the parents and the add pages); the Read right of the role is read for the menu features of those pages and, only when an
        /// add page is among them and includeAddPages is true, the Write right too; the card opens the LIST page by default (an add page the reply names is shown as its list page); AINavigationBuilder keeps the pages the role may open. A reply with no route, no Published page or no menu feature gives no card with no rights read.
        /// Repository Interaction: QueryText.AIChatNavigationPages, AIAssistant.usp_DataTool_Rights and AIAssistant.usp_Action_Rights (only with an add page and includeAddPages true).
        /// Response Details: The card; null when no page is left or anything fails (logged).
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="reply">The reply text the user will see.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <param name="includeAddPages">True only when the user asked to add or change something (the add pages and the add buttons are shown, and the Write right is read); false (the default) gives the list page only.</param>
        /// <returns>The card; null when none applies.</returns>
        public async Task<AINavigationCardResult?> BuildAsync(string portal, string reply, string language, bool includeAddPages = false)
        {
            return await BuildForRoutesAsync(portal, AIChatRuleEngine.FindRoutes(reply), language, includeAddPages);
        }

        /// <summary>
        /// Builds the navigation card for pages named by their routes.
        /// </summary>
        /// <remarks>
        /// Purpose: Give the user the menu path and the button to open the page a data answer was read from (or any page named by route), so the user can check the data there.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AINavigationService.BuildForRoutesAsync() -> IAIChatRepository, IAIDataToolRepository and IAIActionRepository.
        /// Validation Details: As <see cref="BuildAsync"/>: the token must carry a user, a role and a diocese (and a parish on the Parish portal); the first AINavigationLimits.MaxRoutesRead routes are read.
        /// Business Logic: As <see cref="BuildAsync"/>; the routes are matched to the Published catalog, the Read right of the role is read for the menu features of those pages, and only the pages the role may open are kept.
        /// Repository Interaction: QueryText.AIChatNavigationPages, AIAssistant.usp_DataTool_Rights and AIAssistant.usp_Action_Rights (only with an add page and includeAddPages true).
        /// Response Details: The card; null when no page is left or anything fails (logged).
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="routes">The routes inside the portal app.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <param name="includeAddPages">True only when the user asked to add or change something (the add pages and the add buttons are shown, and the Write right is read); false (the default) gives the list page only.</param>
        /// <returns>The card; null when none applies.</returns>
        public async Task<AINavigationCardResult?> BuildForRoutesAsync(string portal, IReadOnlyList<string> routes, string language, bool includeAddPages = false)
        {
            ArgumentNullException.ThrowIfNull(routes);
            bool isParish = portal == AIChatLimits.ParishPortal;
            if (routes.Count == 0 || userContext.UserId <= 0 || userContext.RoleId <= 0 || userContext.DioceseId <= 0 || (isParish && userContext.ParishId <= 0) || (portal != AIChatLimits.DiocesePortal && !isParish))
            {
                return null;
            }

            try
            {
                var candidates = routes.Take(AINavigationLimits.MaxRoutesRead).ToList();
                var rows = await chatRepository.GetNavigationPagesAsync(new AIChatNavigationDTO { PortalCode = portal, Routes = string.Join(',', candidates) });
                var featureIds = AINavigationBuilder.GetFeatureIds(rows);
                if (rows.Count == 0 || featureIds.Count == 0)
                {
                    return null;
                }

                var rights = new AIActionRightsDTO
                {
                    PortalCode = portal,
                    DioceseId = userContext.DioceseId,
                    ParishId = isParish ? userContext.ParishId : 0,
                    UserId = userContext.UserId,
                    RoleId = userContext.RoleId,
                    FeatureIds = string.Join(',', featureIds)
                };
                var readable = await dataToolRepository.GetDataToolReadableFeatureListAsync(rights);
                var writable = includeAddPages && AINavigationBuilder.NeedsWriteRight(rows) ? await actionRepository.GetActionWritableFeatureListAsync(rights) : [];
                return AINavigationBuilder.Build(rows, candidates, language, readable, writable, includeAddPages);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.NavigationFailed, userContext.UserId);
                return null;
            }
        }

        /// <summary>
        /// Finds the pages a "find me the page" message names and builds their card.
        /// </summary>
        /// <remarks>
        /// Purpose: Answer "find the Pastor Transfer page" with the page itself, from the Published catalog, with no model call: the model only knows the help of the page the user is on.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AINavigationService.FindPagesAsync() -> IAIChatRepository (version, pages), AIPageFinder.Rank(), then <see cref="BuildForRoutesAsync"/>.
        /// Validation Details: The token must carry a user and the portal must be diocese or parish; no term gives no card and reads nothing.
        /// Business Logic: The Published version number of the portal is read (one row) and the pages of that version are kept in memory for AINavigationLimits.FinderCacheMinutes under a key that holds the portal and
        /// the version, so one read serves many messages and a new publication is read at once. AIPageFinder.Rank() picks at most three routes (every term must name the page; a page not available in the portal yet is
        /// never picked); the card is built by BuildForRoutesAsync, which keeps only the pages the signed-in role may open (a page about a restricted activity is a page like any other: opening it does nothing).
        /// Repository Interaction: QueryText.AIChatPublishedVersion, QueryText.AIChatFinderPages (once per version and cache period), then those of BuildForRoutesAsync.
        /// Response Details: The card; null when no page matches or the role may open none (the chat goes on to the FAQ and the model), or when anything fails (logged as a warning).
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="terms">The search terms taken from the message.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <param name="includeAddPages">True only when the user asked to add or change something (the add pages and the add buttons are shown, and the Write right is read); false (the default) gives the list page only.</param>
        /// <returns>The card; null when none applies.</returns>
        public async Task<AINavigationCardResult?> FindPagesAsync(string portal, IReadOnlyList<string> terms, string language, bool includeAddPages = false)
        {
            ArgumentNullException.ThrowIfNull(terms);
            if (terms.Count == 0 || userContext.UserId <= 0 || (portal != AIChatLimits.DiocesePortal && portal != AIChatLimits.ParishPortal))
            {
                return null;
            }

            try
            {
                var pages = await GetCatalogPagesAsync(portal);
                if (pages is null)
                {
                    return null;
                }

                var routes = AIPageFinder.Rank(pages, terms, language);
                return routes.Count == 0 ? null : await BuildForRoutesAsync(portal, routes, language, includeAddPages);
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIChatLogMessages.PageFinderFailed, userContext.UserId);
                return null;
            }
        }

        /// <summary>
        /// Finds the pages whose help the model should also see for a question.
        /// </summary>
        /// <remarks>
        /// Purpose: The model only sees the help of the page the user is on, so "How do I add a parish?" asked on the dashboard got "I do not have a page for that"; this adds the help of the pages the question names.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AINavigationService.FindRelatedRoutesAsync() -> IAIChatRepository (version, pages), AIPageFinder.RankRelated().
        /// Validation Details: The token must carry a user and the portal must be diocese or parish; a blank message reads nothing.
        /// Business Logic: The pages of the Published version are the ones the finder keeps in memory (one read per version and cache period); AIPageFinder.RankRelated() scores them against the subject words of the message and
        /// skips the page the user is on. Only help text is added to the prompt: the card at the end of the reply still shows only the pages the role may open.
        /// Repository Interaction: QueryText.AIChatPublishedVersion, QueryText.AIChatFinderPages (once per version and cache period).
        /// Response Details: At most AINavigationLimits.RelatedMaxPages routes; empty when none applies or anything fails (logged as a warning).
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <param name="currentRoute">The route the user is on, whose help is already in the prompt; null or empty for none.</param>
        /// <returns>The routes, best first.</returns>
        public async Task<IReadOnlyList<string>> FindRelatedRoutesAsync(string portal, string message, string language, string? currentRoute)
        {
            if (string.IsNullOrWhiteSpace(message) || userContext.UserId <= 0 || (portal != AIChatLimits.DiocesePortal && portal != AIChatLimits.ParishPortal))
            {
                return [];
            }

            try
            {
                var pages = await GetCatalogPagesAsync(portal);
                return pages is null ? [] : AIPageFinder.RankRelated(pages, message, language, portal, currentRoute, AINavigationLimits.RelatedMaxPages);
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIChatLogMessages.RelatedPagesFailed, userContext.UserId);
                return [];
            }
        }

        /// <summary>
        /// Gives the titles of pages of the Published catalog by their routes.
        /// </summary>
        /// <remarks>
        /// Purpose: The model names pages by their routes so the server can build the card; the user must read page names, so the chat replaces each route with the title of its page.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AINavigationService.GetPageTitlesAsync() -> IAIChatRepository (version, pages from the cache).
        /// Validation Details: The token must carry a user and the portal must be diocese or parish; no route reads nothing.
        /// Business Logic: A route is found as it is in the catalog, or by the catalog route without its last parameter segment ("/communication-center/:tab?" for "/communication-center").
        /// Repository Interaction: QueryText.AIChatPublishedVersion, QueryText.AIChatFinderPages (once per version and cache period).
        /// Response Details: The title in the chat language (the English one when the other is empty), by route; empty when anything fails (logged as a warning).
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="routes">The routes (lower case) whose titles are wanted.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <returns>The titles by route.</returns>
        public async Task<IReadOnlyDictionary<string, string>> GetPageTitlesAsync(string portal, IReadOnlyList<string> routes, string language)
        {
            ArgumentNullException.ThrowIfNull(routes);
            if (routes.Count == 0 || userContext.UserId <= 0 || (portal != AIChatLimits.DiocesePortal && portal != AIChatLimits.ParishPortal))
            {
                return new Dictionary<string, string>();
            }

            try
            {
                var pages = await GetCatalogPagesAsync(portal);
                return pages is null ? new Dictionary<string, string>() : AIPageFinder.TitlesOf(pages, routes, language);
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIChatLogMessages.RelatedPagesFailed, userContext.UserId);
                return new Dictionary<string, string>();
            }
        }

        /// <summary>
        /// Builds the map of the portal menu for an overview answer.
        /// </summary>
        /// <remarks>
        /// Purpose: "Give me an overview of the system" is not about the page the user is on; the model needs the menu of the portal to explain what the system is for, so it is added to the prompt for that question only.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AINavigationService.GetPortalMapAsync() -> IAIChatRepository (version, pages from the cache), AIPageFinder.BuildPortalMap().
        /// Validation Details: The token must carry a user and the portal must be diocese or parish.
        /// Business Logic: The menu groups and page names of the Published version; forms, views and pages not available yet are left out. Names only, so the block stays small; the card still shows only the pages the role may open.
        /// Repository Interaction: QueryText.AIChatPublishedVersion, QueryText.AIChatFinderPages (once per version and cache period).
        /// Response Details: One line per group; empty when none applies or anything fails (logged as a warning).
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <returns>The map lines.</returns>
        public async Task<string> GetPortalMapAsync(string portal, string language)
        {
            if (userContext.UserId <= 0 || (portal != AIChatLimits.DiocesePortal && portal != AIChatLimits.ParishPortal))
            {
                return string.Empty;
            }

            try
            {
                var pages = await GetCatalogPagesAsync(portal);
                return pages is null ? string.Empty : AIPageFinder.BuildPortalMap(pages, language);
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIChatLogMessages.RelatedPagesFailed, userContext.UserId);
                return string.Empty;
            }
        }

        #endregion GET Methods

        #region Private Methods

        /// <summary>
        /// Reads the pages of the Published catalog of a portal, kept in memory per portal and Published version.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>The pages; null when the portal has no Published version.</returns>
        private async Task<List<AIChatFinderPageResult>?> GetCatalogPagesAsync(string portal)
        {
            int? version = await chatRepository.GetPublishedVersionAsync(portal);
            if (version is null)
            {
                return null;
            }

            string key = $"{AINavigationLimits.FinderCacheKeyPrefix}{portal}.{version.Value.ToString(CultureInfo.InvariantCulture)}";
            if (!cache.TryGetValue(key, out List<AIChatFinderPageResult>? pages) || pages is null)
            {
                pages = await chatRepository.GetFinderPagesAsync(new AIChatFinderDTO { PortalCode = portal });
                cache.Set(key, pages, TimeSpan.FromMinutes(AINavigationLimits.FinderCacheMinutes));
            }

            return pages;
        }

        #endregion Private Methods
    }
}
