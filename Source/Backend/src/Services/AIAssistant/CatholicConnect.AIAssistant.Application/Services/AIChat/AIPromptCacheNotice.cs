namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// Remembers the portal and page pairs for which "caching skipped: the prompt start is too small" was already logged, so the message appears once and not on every question. The set is bounded
    /// so it cannot grow without limit. The service uses the one instance of the process, <see cref="Process"/>, so the message is logged once per process; a test makes its own instance.
    /// </summary>
    /// <param name="maxTrackedPages">The most portal and page pairs remembered; a pair beyond it is not logged.</param>
    public sealed class AIPromptCacheNotice(int maxTrackedPages)
    {
        /// <summary>The most portal and page pairs the process remembers (the published catalog has far fewer pages).</summary>
        public const int MaxTrackedPages = 500;

        /// <summary>The page name used when the page has no published help.</summary>
        public const string NoPage = "(none)";

        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _seen = new(StringComparer.Ordinal);

        /// <summary>Gets the instance of this process.</summary>
        public static AIPromptCacheNotice Process { get; } = new(MaxTrackedPages);

        /// <summary>
        /// Marks a portal and page pair as logged.
        /// </summary>
        /// <param name="portalCode">The portal code, diocese or parish.</param>
        /// <param name="page">The page code of the published page, or <see cref="NoPage"/>.</param>
        /// <returns>True the first time the pair is marked (log it); false afterwards, or when the set is full.</returns>
        public bool TryMarkFirst(string portalCode, string page)
        {
            return _seen.Count < maxTrackedPages && _seen.TryAdd($"{portalCode}|{page}", 0);
        }
    }
}
