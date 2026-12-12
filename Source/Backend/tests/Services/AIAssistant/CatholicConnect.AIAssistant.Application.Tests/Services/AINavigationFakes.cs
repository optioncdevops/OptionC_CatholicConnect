namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake of the navigation service for the chat tests: it returns the card the test sets (none by default) and records the replies it was asked about and whether add pages were asked for.
    /// </summary>
    public sealed class FakeNavigationService: IAINavigationService
    {
        /// <summary>Gets or sets the card returned for every reply; null (the default) means no card.</summary>
        public AINavigationCardResult? Card { get; set; }

        /// <summary>Gets the replies the card was asked for.</summary>
        public List<string> Replies { get; } = [];

        /// <summary>Gets the includeAddPages flag of every card request (by reply or by route), in order.</summary>
        public List<bool> AddPageRequests { get; } = [];

        /// <summary>
        /// Records the reply and returns the configured card.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="reply">The reply.</param>
        /// <param name="language">The language.</param>
        /// <param name="includeAddPages">Whether add pages were asked for.</param>
        /// <returns>The card, or null.</returns>
        public Task<AINavigationCardResult?> BuildAsync(string portal, string reply, string language, bool includeAddPages = false)
        {
            Replies.Add(reply);
            AddPageRequests.Add(includeAddPages);
            return Task.FromResult(Card);
        }

        /// <summary>Gets the route lists the card was asked for by route.</summary>
        public List<IReadOnlyList<string>> RouteRequests { get; } = [];

        /// <summary>
        /// Records the routes and returns the configured card.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="routes">The routes.</param>
        /// <param name="language">The language.</param>
        /// <param name="includeAddPages">Whether add pages were asked for.</param>
        /// <returns>The card, or null.</returns>
        public Task<AINavigationCardResult?> BuildForRoutesAsync(string portal, IReadOnlyList<string> routes, string language, bool includeAddPages = false)
        {
            RouteRequests.Add(routes);
            AddPageRequests.Add(includeAddPages);
            return Task.FromResult(Card);
        }

        /// <summary>Gets or sets the card the page finder returns; null (the default) means the finder found nothing.</summary>
        public AINavigationCardResult? FoundCard { get; set; }

        /// <summary>Gets or sets a value telling the fake to throw from the page finder.</summary>
        public bool FinderThrows { get; set; }

        /// <summary>Gets the term lists the page finder was asked for.</summary>
        public List<IReadOnlyList<string>> FinderRequests { get; } = [];

        /// <summary>Gets the includeAddPages flag of every page finder request, in order.</summary>
        public List<bool> FinderAddPageRequests { get; } = [];

        /// <summary>Gets or sets the cards the page finder returns for each request in turn (the how-to tries several term sets); when empty, <see cref="FoundCard"/> answers every request.</summary>
        public Queue<AINavigationCardResult?> FoundCards { get; } = new();

        /// <summary>
        /// Records the terms and returns the next configured card (or throws when told to).
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="terms">The search terms.</param>
        /// <param name="language">The language.</param>
        /// <param name="includeAddPages">Whether add pages were asked for.</param>
        /// <returns>The card, or null.</returns>
        public Task<AINavigationCardResult?> FindPagesAsync(string portal, IReadOnlyList<string> terms, string language, bool includeAddPages = false)
        {
            FinderRequests.Add(terms);
            FinderAddPageRequests.Add(includeAddPages);
            return FinderThrows ? throw new InvalidOperationException("fake finder failure") : Task.FromResult(FoundCards.Count > 0 ? FoundCards.Dequeue() : FoundCard);
        }
    }
}
