namespace CatholicConnect.AIAssistant.Application.Models.AIFaq
{
    /// <summary>
    /// The question the chat asks the FAQ about: the portal and page the user is on, the language the chat answers in and the message. The diocese, parish and user come from UserContextData.
    /// </summary>
    public class AIFaqChatRequest
    {
        /// <summary>Gets or sets the portal code of the chat user, diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the page the user is on, or null.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language the chat answers in, en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the message the user typed (already screened by the rule engine).</summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// A FAQ answer the chat may give: it passed the language check and the safety rules at answer time.
    /// </summary>
    public class AIFaqChatAnswer
    {
        /// <summary>Gets or sets the FAQ entry that answers.</summary>
        public int FaqId { get; set; }

        /// <summary>Gets or sets the answer text, trimmed.</summary>
        public string AnswerText { get; set; } = string.Empty;

        /// <summary>Gets or sets the model tokens this answer is estimated to save (the estimate of the entry, else the platform default).</summary>
        public long SavedTokens { get; set; }
    }

    /// <summary>
    /// What the chat reports after it answered from the FAQ: the usage row and the hit counters, and the question statistic.
    /// </summary>
    public class AIFaqAnsweredRequest
    {
        /// <summary>Gets or sets the portal code of the chat user.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the page the user is on, or null.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language the chat answered in.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the message the user typed.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets the FAQ entry that answered.</summary>
        public int FaqId { get; set; }

        /// <summary>Gets or sets the AI account of the user.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the conversation the answer was stored in.</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets how long the answer took, in milliseconds.</summary>
        public int LatencyMs { get; set; }

        /// <summary>Gets or sets the estimated model tokens the answer saved.</summary>
        public long SavedTokens { get; set; }

        /// <summary>Gets or sets a value indicating whether the message was the FIRST message of its conversation (no earlier turn). Only a first message is counted in the question statistics, so a conversation history cannot steer or inflate them.</summary>
        public bool IsFirstTurn { get; set; }
    }

    /// <summary>
    /// What the chat reports after the model answered a question: the question statistic with, when allowed, the samples.
    /// </summary>
    public class AIModelAnsweredRequest
    {
        /// <summary>Gets or sets the portal code of the chat user.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the page the user is on, or null.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language the chat answered in.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the message the user typed.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets the answer that was shown (the standard text when a rule replaced the model's answer).</summary>
        public string Reply { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether a safety rule replaced the model's answer; such a question is counted but no sample is kept.</summary>
        public bool IsRefused { get; set; }

        /// <summary>Gets or sets a value indicating whether the message was the FIRST message of its conversation (no earlier turn in the history). Only a first message is counted and may give a sample: a history the user steered can neither produce a sample nor inflate a count.</summary>
        public bool IsFirstTurn { get; set; }

        /// <summary>Gets or sets a value indicating whether the reply screen of the model path already found the name of another organization in the reply; the result is reused, so the sample check does not scan the reply for names again.</summary>
        public bool ReplyHasForeignNames { get; set; }
    }

    /// <summary>
    /// What the chat reports after the user rated an answer: the answer, the account and the rating before and after. The question behind the answer is read by the service, never sent by the client.
    /// </summary>
    public class AIFaqFeedbackRequest
    {
        /// <summary>Gets or sets the portal code of the chat user.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the rated assistant message.</summary>
        public long MessageId { get; set; }

        /// <summary>Gets or sets the AI account of the user (from the access check, never from the request).</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the rating the user had before: 0 none, 1 up, 2 down.</summary>
        public int PreviousRating { get; set; }

        /// <summary>Gets or sets the rating the user has now: 0 removed, 1 up, 2 down.</summary>
        public int Rating { get; set; }
    }

    /// <summary>
    /// An answer text to screen before it is saved, activated, promoted or served. A FAQ answer is global text: no organization is the user's own, so the request carries no diocese or parish.
    /// </summary>
    public class AIFaqScreenRequest
    {
        /// <summary>Gets or sets the answer text.</summary>
        public string AnswerText { get; set; } = string.Empty;

        /// <summary>Gets or sets the portal whose published routes the answer may name.</summary>
        public string PortalCode { get; set; } = string.Empty;

    }

    /// <summary>
    /// The verdict of the screen of an answer text.
    /// </summary>
    public class AIFaqScreenResult
    {
        /// <summary>Gets or sets a value indicating whether the answer may be saved, activated or served.</summary>
        public bool IsAllowed { get; set; } = true;

        /// <summary>Gets or sets the rule that refused it (a locked rule code, or PERSONAL_DATA); null when it is allowed.</summary>
        public string? RuleCode { get; set; }
    }
}
