namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIFaq
{
    /// <summary>
    /// Query DTO of the FAQ entry list. Bound from the query string of AIFaqController.GetAIFaqList. The search text is a prefix of the question. Sort columns: QuestionText, HitCount, LastHitAt,
    /// Status and CreatedAt; with no sort the newest entry comes first.
    /// </summary>
    public class AIFaqQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the portal filter (diocese, parish, ...); null for all.
        /// </summary>
        public string? PortalCode { get; set; }

        /// <summary>
        /// Gets or sets the page filter (the entries of exactly this route); null for all.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the language filter, en or es; null for all.
        /// </summary>
        public string? Language { get; set; }

        /// <summary>
        /// Gets or sets the status filter: 1 Draft, 2 Active, 3 Needs Review, 4 Retired; null for all.
        /// </summary>
        public int? Status { get; set; }

        /// <summary>
        /// Gets or sets the needs-review filter: true lists only the Active entries written against an older knowledge version of their portal, false only the others; null for all.
        /// </summary>
        public bool? NeedsReview { get; set; }
    }

    /// <summary>
    /// The identifier of one FAQ entry. Bound from the query string of AIFaqController.GetAIFaqById.
    /// </summary>
    public class AIFaqIdDTO
    {
        /// <summary>
        /// Gets or sets the FAQ entry identifier.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The columns every FAQ entry input names (add and update): the page and language it answers in, the staff's question, the answer, an optional token estimate and the other phrasings of
    /// the question. The portal, the status, the knowledge version and the audit columns are not part of an update.
    /// </summary>
    public class AIFaqBaseDTO
    {
        /// <summary>
        /// Gets or sets the page the entry belongs to (a route that starts with a slash); null or empty answers on every page of the portal.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the language of the question and the answer, en or es. An English entry never answers a Spanish chat.
        /// </summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the staff's canonical question (at most 300 characters).
        /// </summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the answer the chat gives (at most 4000 characters). It must pass the safety rules of the chat, names no organization and holds no personal data.
        /// </summary>
        public string AnswerText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the model tokens one answer from this entry is estimated to save; null uses the platform default (the setting AIChat:FaqEstimatedTokensPerAnswer).
        /// </summary>
        public int? EstimatedTokensSaved { get; set; }

        /// <summary>
        /// Gets or sets the other phrasings of the question (at most 20, each at most 300 characters). The canonical question is always a phrase; sending it again is harmless. The set replaces the
        /// phrasings of the entry on an update.
        /// </summary>
        public List<string> Phrases { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add a FAQ entry as a Draft. Bound from the JSON body of AIFaqController.AddAIFaq.
    /// </summary>
    public class AIFaqDTO: AIFaqBaseDTO
    {
        /// <summary>
        /// Gets or sets the portal the entry belongs to: diocese, parish, event, congregation, donor or seminary. It never changes once saved.
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to change a FAQ entry: its identifier and the full set of editable values (the phrasings are replaced). Saving stamps the entry with the current Published knowledge version
    /// of its portal, which clears its needs-review flag.
    /// </summary>
    public class AIFaqUpdateDTO: AIFaqBaseDTO
    {
        /// <summary>
        /// Gets or sets the FAQ entry identifier.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to change the status of a FAQ entry. Bound from the JSON body of AIFaqController.UpdateAIFaqStatus. Activating screens the answer with the safety rules of the chat.
    /// </summary>
    public class AIFaqStatusDTO
    {
        /// <summary>
        /// Gets or sets the FAQ entry identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the new status: 1 Draft, 2 Active, 3 Needs Review, 4 Retired.
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// One phrasing of a FAQ entry as the procedure reads it from JSON: the text, the key (SHA-256 of the normalized text as 64 hex characters) and the keyword set. The property names are the JSON
    /// names the procedure reads (usp_Faq_Manage), so they are not renamed.
    /// </summary>
    public class AIFaqPhraseItem
    {
        /// <summary>
        /// Gets or sets the phrase as the staff typed it.
        /// </summary>
        public string PhraseText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the SHA-256 of the normalized phrase, 64 hex characters.
        /// </summary>
        public string PhraseKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the normalized, sorted, distinct keywords of the phrase separated by one space (empty when the phrase is only stop words).
        /// </summary>
        public string TokenSet { get; set; } = string.Empty;
    }

    /// <summary>
    /// Repository input to add or change a FAQ entry: the trimmed, validated values of the request plus what the service computed (the question key and the phrase set). Never bound from a
    /// request, so a client cannot send a key of its own.
    /// </summary>
    public class AIFaqSaveDTO
    {
        /// <summary>Gets or sets the entry to change; 0 when an entry is added.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the portal of an added entry (ignored on an update).</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the page route, or null for every page.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language, en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the canonical question.</summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the SHA-256 of the normalized canonical question, 64 hex characters.</summary>
        public string QuestionKeyHex { get; set; } = string.Empty;

        /// <summary>Gets or sets the answer.</summary>
        public string AnswerText { get; set; } = string.Empty;

        /// <summary>Gets or sets the token estimate of one answer, or null for the platform default.</summary>
        public int? EstimatedTokensSaved { get; set; }

        /// <summary>Gets or sets the phrase set: the canonical question and the other phrasings, deduplicated by key.</summary>
        public List<AIFaqPhraseItem> Phrases { get; set; } = [];
    }

    /// <summary>
    /// Repository input of the chat's FAQ reads (usp_Faq_Lookup): the portal, the page, the language and the key of the question.
    /// </summary>
    public class AIFaqLookupDTO
    {
        /// <summary>Gets or sets the portal code of the chat user, diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the page the user is on, or null.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language the chat answers in, en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the SHA-256 of the normalized question, 64 hex characters (the exact match).</summary>
        public string PhraseKeyHex { get; set; } = string.Empty;

        /// <summary>Gets or sets the most candidate phrases the keyword-overlap read returns.</summary>
        public int MaxCandidates { get; set; }

        /// <summary>Gets or sets the entry to read (the read of the best candidate).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Repository input to record one answer from the FAQ (usp_Faq_Manage ActionId 7): the hit counters of the entry and the usage row.
    /// </summary>
    public class AIFaqHitDTO
    {
        /// <summary>Gets or sets the FAQ entry that answered.</summary>
        public int FaqId { get; set; }

        /// <summary>Gets or sets the AI account the answer is recorded for.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the portal user, from the token.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the conversation the answer was stored in.</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets how long the FAQ answer took, in milliseconds.</summary>
        public int LatencyMs { get; set; }

        /// <summary>Gets or sets the estimated model tokens this answer saved.</summary>
        public long SavedTokens { get; set; }
    }

    /// <summary>
    /// The statuses of a FAQ entry (the Status column of AIAssistant.FaqEntry). The values are stored and never change.
    /// </summary>
    public static class AIFaqStatus
    {
        /// <summary>Written but not answering yet.</summary>
        public const int Draft = 1;

        /// <summary>Approved: the chat answers from it.</summary>
        public const int Active = 2;

        /// <summary>Set by staff by hand: a reviewer must look at it; the chat does not answer from it.</summary>
        public const int NeedsReview = 3;

        /// <summary>No longer used; kept for the record.</summary>
        public const int Retired = 4;
    }

    /// <summary>
    /// The outcomes of a FAQ write (usp_Faq_Manage ActionId 1, 2 and 6) that the service maps to a status code. The procedure answers Id (add) or RowsAffected (change).
    /// </summary>
    public static class AIFaqOutcome
    {
        /// <summary>The portal does not exist (add) or the entry does not exist (change).</summary>
        public const int NotFound = -1;

        /// <summary>Add and update: the same question exists in the portal, page and language (a status change reads -2 as <see cref="AnswerRequired"/>).</summary>
        public const int Duplicate = -2;

        /// <summary>Status change (usp_Faq_Manage ActionId 6): an entry with no answer cannot be activated. Same value as <see cref="Duplicate"/>, which only the add and the update return.</summary>
        public const int AnswerRequired = -2;

        /// <summary>A phrase is already used by another entry of the same portal, page and language.</summary>
        public const int PhraseInUse = -3;

        /// <summary>Add and update: the phrase set is empty, not valid or lacks the canonical question.</summary>
        public const int PhrasesInvalid = -4;

        /// <summary>Status change: nothing was written because the entry already has this status.</summary>
        public const int NoChange = 0;
    }

    /// <summary>
    /// The allowed values and the lengths of the FAQ columns (the columns and checks of AIAssistant.FaqEntry and FaqPhrase).
    /// </summary>
    public static class AIFaqLimits
    {
        /// <summary>The longest question and the longest phrase (AIAssistant.FaqEntry.QuestionText and FaqPhrase.PhraseText).</summary>
        public const int QuestionMaxLength = 300;

        /// <summary>The longest answer (AIAssistant.FaqEntry.AnswerText).</summary>
        public const int AnswerMaxLength = 4000;

        /// <summary>The most other phrasings an entry may carry.</summary>
        public const int MaxPhrases = 20;

        /// <summary>The longest page route (AIAssistant.FaqEntry.RoutePath).</summary>
        public const int RoutePathMaxLength = 200;

        /// <summary>The size of the language column (AIAssistant.FaqEntry.Language), the SQL parameter size.</summary>
        public const int LanguageMaxLength = 10;

        /// <summary>The size of the keyword set of a phrase (AIAssistant.FaqPhrase.TokenSet and QuestionStat.SampleTokenSet), the SQL parameter size.</summary>
        public const int TokenSetMaxLength = 400;

        /// <summary>The size of the key parameters: a SHA-256 as hex characters.</summary>
        public const int KeyHexLength = 64;

        /// <summary>The highest token estimate of one answer a staff user may enter.</summary>
        public const int EstimatedTokensMax = 100000;

        /// <summary>The shortest name of the signed-in user (a first or last name) that the sample check looks for in a question and an answer; a shorter name would match too many ordinary words.</summary>
        public const int MinNameLengthForScreen = 3;

        /// <summary>The shortest organization name (after normalization) that the tenant-name check looks for: the names of dioceses, parishes, congregations, provinces and seminaries.</summary>
        public const int MinTenantNameLength = 4;

        /// <summary>The diocese or parish id of a text that belongs to no organization: staff-written FAQ text and the check of every organization (nothing is excluded as the user's own).</summary>
        public const int NoTenantId = 0;

        /// <summary>The languages of an entry (the table check CK_FaqEntry_Language).</summary>
        public static readonly IReadOnlyCollection<string> Languages = ["en", "es"];

        /// <summary>The statuses an entry may be set to (the table check CK_FaqEntry_Status).</summary>
        public static readonly IReadOnlyCollection<int> Statuses = [AIFaqStatus.Draft, AIFaqStatus.Active, AIFaqStatus.NeedsReview, AIFaqStatus.Retired];

        /// <summary>The sort columns of the entry list (the whitelist of usp_Faq_Manage ActionId 5).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["QuestionText", "HitCount", "LastHitAt", "Status", "CreatedAt"];
    }
}
