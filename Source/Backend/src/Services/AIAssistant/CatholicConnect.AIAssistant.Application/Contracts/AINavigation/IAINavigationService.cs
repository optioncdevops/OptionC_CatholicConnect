namespace CatholicConnect.AIAssistant.Application.Contracts.AINavigation
{
    /// <summary>
    /// Service contract of the navigation card of the portal chat: the pages a reply names, as a card with the menu path and buttons, for the pages the signed-in role may open. The portal, diocese, parish, user and role
    /// come only from UserContextData (the verified token). The card opens the LIST page by default: the add pages (and the add buttons) are on it only when the caller says the user asked to add or change something.
    /// </summary>
    public interface IAINavigationService
    {
        #region GET Methods

        /// <summary>
        /// Builds the navigation card of a reply.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="reply">The reply text the user will see.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <param name="includeAddPages">True only when the user asked to add or change something (the add pages and the add buttons are shown); false (the default) gives the list page only.</param>
        /// <returns>The card; null when the reply names no page the user's role may open, or when anything fails (the chat never fails because of the card).</returns>
        Task<AINavigationCardResult?> BuildAsync(string portal, string reply, string language, bool includeAddPages = false);

        /// <summary>
        /// Builds the navigation card for pages named by their routes (for example the page a data answer was read from), with the same rights check as <see cref="BuildAsync"/>.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="routes">The routes inside the portal app, for example "/announcements" or "/" for the dashboard.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <param name="includeAddPages">True only when the user asked to add or change something; false (the default) gives the list page only.</param>
        /// <returns>The card; null when no route is a page the user's role may open, or when anything fails.</returns>
        Task<AINavigationCardResult?> BuildForRoutesAsync(string portal, IReadOnlyList<string> routes, string language, bool includeAddPages = false);

        /// <summary>
        /// Finds the pages of the Published catalog that the search terms of a "find me the page" message name and builds their card, with the same rights check as <see cref="BuildAsync"/>. No model call.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="terms">The search terms taken from the message (AIPageFinder.ExtractTerms).</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <param name="includeAddPages">True only when the user asked to add or change something; false (the default) gives the list page only.</param>
        /// <returns>The card; null when no page matches, the role may open none of them, or anything fails (the chat never fails because of the finder).</returns>
        Task<AINavigationCardResult?> FindPagesAsync(string portal, IReadOnlyList<string> terms, string language, bool includeAddPages = false);

        #endregion GET Methods
    }
}
