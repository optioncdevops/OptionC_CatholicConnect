namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIFaq
{
    /// <summary>
    /// The columns every FAQ entry output shows. Mapped by Dapper from AIAssistant.usp_Faq_Manage (ActionId 4 and 5).
    /// </summary>
    public class AIFaqBaseResult
    {
        /// <summary>
        /// Gets or sets the FAQ entry identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the portal the entry belongs to.
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the page the entry belongs to; null answers on every page of the portal.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the language of the entry, en or es.
        /// </summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the staff's canonical question.
        /// </summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status: 1 Draft, 2 Active, 3 Needs Review, 4 Retired.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets how many times the chat answered from the entry.
        /// </summary>
        public long HitCount { get; set; }

        /// <summary>
        /// Gets or sets when the chat last answered from the entry (UTC); null when it never did.
        /// </summary>
        public DateTime? LastHitAt { get; set; }

        /// <summary>
        /// Gets or sets the Published knowledge version number of the portal the answer was written (or last saved) against; null when the portal had none.
        /// </summary>
        public int? KnowledgeVersionNumber { get; set; }

        /// <summary>
        /// Gets or sets the Published knowledge version number of the portal now; null when the portal has none.
        /// </summary>
        public int? CurrentKnowledgeVersionNumber { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the entry is Active and was written against an older knowledge version than the portal's current one. Computed, never stored. The entry
        /// still answers in the chat until staff review it.
        /// </summary>
        public bool NeedsReview { get; set; }

        /// <summary>
        /// Gets or sets the model tokens one answer is estimated to save; null uses the platform default.
        /// </summary>
        public int? EstimatedTokensSaved { get; set; }

        /// <summary>
        /// Gets or sets the estimated model tokens all answers from the entry have saved.
        /// </summary>
        public long SavedTokensTotal { get; set; }

        /// <summary>
        /// Gets or sets when the entry was last changed (UTC); null when it never was.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// One row of the FAQ entry list: the columns a grid shows. Mapped by Dapper from AIAssistant.usp_Faq_Manage (ActionId 5).
    /// </summary>
    public class AIFaqListResult: AIFaqBaseResult
    {
        /// <summary>
        /// Gets or sets how many phrasings the entry has (the canonical question included).
        /// </summary>
        public int PhraseCount { get; set; }
    }

    /// <summary>
    /// One phrasing of a FAQ entry. Mapped by Dapper from AIAssistant.usp_Faq_Manage (ActionId 4, second result set).
    /// </summary>
    public class AIFaqPhraseResult
    {
        /// <summary>
        /// Gets or sets the phrase identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the phrase as the staff typed it.
        /// </summary>
        public string PhraseText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the phrase is the canonical question of the entry.
        /// </summary>
        public bool IsCanonical { get; set; }
    }

    /// <summary>
    /// One FAQ entry with its answer, its audit columns and its phrasings. Mapped by Dapper from AIAssistant.usp_Faq_Manage (ActionId 4).
    /// </summary>
    public class AIFaqResult: AIFaqBaseResult
    {
        /// <summary>
        /// Gets or sets the answer the chat gives.
        /// </summary>
        public string AnswerText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the staff user (an Acutis user id) who added the entry; null when it was made from a question statistic by no known user.
        /// </summary>
        public int? CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets when the entry was added (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the staff user who last changed the entry.
        /// </summary>
        public int? UpdatedBy { get; set; }

        /// <summary>
        /// Gets or sets the phrasings of the entry, the canonical question first.
        /// </summary>
        public List<AIFaqPhraseResult> Phrases { get; set; } = [];
    }

    /// <summary>
    /// The FAQ entry the chat answers from (usp_Faq_Lookup ActionId 1 and 3). Used by the service only; the client never gets it.
    /// </summary>
    public class AIFaqAnswerResult
    {
        /// <summary>Gets or sets the FAQ entry identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the page of the entry; null for every page.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language of the entry, en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the answer.</summary>
        public string AnswerText { get; set; } = string.Empty;

        /// <summary>Gets or sets the model tokens one answer is estimated to save; null uses the platform default.</summary>
        public int? EstimatedTokensSaved { get; set; }
    }

    /// <summary>
    /// One Active phrase for the keyword-overlap match (usp_Faq_Lookup ActionId 2). Used by the service only.
    /// </summary>
    public class AIFaqCandidateResult
    {
        /// <summary>Gets or sets the FAQ entry the phrase belongs to.</summary>
        public int FaqId { get; set; }

        /// <summary>Gets or sets the page of the entry; null for every page.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the normalized, sorted, distinct keywords of the phrase separated by one space.</summary>
        public string TokenSet { get; set; } = string.Empty;
    }

    /// <summary>
    /// The usage row written for one answer from the FAQ (usp_Faq_Manage ActionId 7).
    /// </summary>
    public class AIFaqHitResult
    {
        /// <summary>Gets or sets the new usage row, or -1 when the entry does not exist.</summary>
        public long RequestId { get; set; }
    }
}
