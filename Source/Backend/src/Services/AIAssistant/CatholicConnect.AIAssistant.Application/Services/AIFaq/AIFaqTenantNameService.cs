namespace CatholicConnect.AIAssistant.Application.Services.AIFaq
{
    /// <summary>
    /// Business-logic implementation of IAIFaqTenantNameService: the in-memory list of organization names.
    /// Service Responsibility:
    /// - Reads every organization name once per cache period (IAIChatRepository.GetAllTenantNamesAsync(), one query over the reference tables), normalizes the names (AIFaqTenantNames) and keeps the list in
    ///   IMemoryCache for AIChat:FaqTenantNamesCacheMinutes (default 5). Many messages share one read; the load is serialized, so a burst of messages after the list expired reads the database once.
    /// - It does not catch: when the list cannot be loaded the exception reaches the caller, which fails closed (no FAQ answer is served, no statistic is written, a staff save is refused with 500). A failed
    ///   load is not cached, so the next call tries again.
    /// </summary>
    public class AIFaqTenantNameService(IAIChatRepository chatRepository, IMemoryCache cache, IOptions<AIChatSetting> options): IAIFaqTenantNameService
    {
        /// <summary>The key of the list in the memory cache.</summary>
        public const string CacheKey = "AIAssistant.FaqTenantNames";

        /// <summary>Serializes the load of the list, so a burst of messages after it expired reads the database once (shared by every instance of the service in the process).</summary>
        private static readonly SemaphoreSlim _loadLock = new(1, 1);

        #region GET Methods

        /// <summary>
        /// Says whether a text holds the name of any organization.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep every organization name out of the global FAQ text, the question statistics and their samples.
        /// Request Flow: AIFaqScreeningService / AIFaqChatService / AIQuestionService -> AIFaqTenantNameService.ContainsTenantNameAsync() -> IAIChatRepository.GetAllTenantNamesAsync() once per cache period.
        /// Validation Details: None; a blank text holds no name.
        /// Business Logic: The cached list holds the dioceses, parishes, congregations, congregation provinces and seminaries that are not deleted and whose normalized name has at least four characters
        /// (AIFaqTenantNames: case, punctuation, accents, apostrophes and white space ignored; St, St., Saint, Santa and San are one word). The text is normalized the same way and a name counts only as whole
        /// words. EVERY name counts, the asker's own diocese or parish included: a FAQ answer is global text, so it names no organization at all (the model path, which answers one user, still lets the
        /// user's own diocese and parish be named).
        /// Repository Interaction: IAIChatRepository.GetAllTenantNamesAsync() (QueryText.AIChatAllTenantNames) when the cache is empty or expired.
        /// Response Details: True or false; an exception when the list cannot be loaded (the caller fails closed).
        /// </remarks>
        /// <param name="text">The text to search.</param>
        /// <returns>True when a name is in the text.</returns>
        public async Task<bool> ContainsTenantNameAsync(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            if (!cache.TryGetValue(CacheKey, out IReadOnlyList<string>? names) || names is null)
            {
                await _loadLock.WaitAsync();
                try
                {
                    if (!cache.TryGetValue(CacheKey, out names) || names is null)
                    {
                        names = AIFaqTenantNames.BuildList(await chatRepository.GetAllTenantNamesAsync());
                        cache.Set(CacheKey, names, TimeSpan.FromMinutes(options.Value.FaqTenantNamesCacheMinutes));
                    }
                }
                finally
                {
                    _loadLock.Release();
                }
            }

            return AIFaqTenantNames.ContainsAny(text, names);
        }

        #endregion GET Methods
    }
}
