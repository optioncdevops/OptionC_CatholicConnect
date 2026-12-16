namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIRetention
{
    /// <summary>
    /// The counts of one chat text purge. Mapped by Dapper from AIAssistant.usp_Retention_Manage (ActionId 1). Counts only: never a message, a title or any text.
    /// </summary>
    public class AIChatRetentionResult
    {
        /// <summary>
        /// Gets or sets the number of chat messages deleted.
        /// </summary>
        public int MessagesDeleted { get; set; }

        /// <summary>
        /// Gets or sets the number of conversation titles cleared.
        /// </summary>
        public int TitlesCleared { get; set; }

        /// <summary>
        /// Gets or sets the number of empty conversations deleted.
        /// </summary>
        public int ConversationsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the chat text retention in days that was applied (the setting clamped to 7 to 365).
        /// </summary>
        public int RetentionDays { get; set; }
    }

    /// <summary>
    /// The counts of one history purge. Mapped by Dapper from AIAssistant.usp_Retention_Manage (ActionId 2). Usage and ledger rows are never purged.
    /// </summary>
    public class AIHistoryRetentionResult
    {
        /// <summary>
        /// Gets or sets the number of key event rows deleted.
        /// </summary>
        public int KeyEventsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the number of account event rows deleted.
        /// </summary>
        public int AccountEventsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the number of configuration audit rows deleted.
        /// </summary>
        public int AuditRowsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the history retention in years that was applied.
        /// </summary>
        public int RetentionYears { get; set; }
    }

    /// <summary>
    /// The counts of one question statistics sample purge. Mapped by Dapper from AIAssistant.usp_Retention_Manage (ActionId 4). Counts only: never a question or an answer.
    /// </summary>
    public class AIQuestionRetentionResult
    {
        /// <summary>
        /// Gets or sets the number of question statistic rows whose sample question, sample answer and keywords were cleared (the counts of the rows stay).
        /// </summary>
        public int SamplesCleared { get; set; }

        /// <summary>
        /// Gets or sets the chat text retention in days that was applied to the samples (the setting clamped to 7 to 365).
        /// </summary>
        public int RetentionDays { get; set; }
    }

    /// <summary>
    /// The counts of one purge of promoted Draft FAQ entries. Mapped by Dapper from AIAssistant.usp_Retention_Manage (ActionId 5). Counts only: never a question or an answer.
    /// </summary>
    public class AIPromotedDraftRetentionResult
    {
        /// <summary>
        /// Gets or sets the number of Draft FAQ entries (made from a top question, never edited or activated) whose answer and phrases were cleared; the entry shell stays.
        /// </summary>
        public int DraftsCleared { get; set; }

        /// <summary>
        /// Gets or sets the chat text retention in days that was applied (the setting clamped to 7 to 365).
        /// </summary>
        public int RetentionDays { get; set; }
    }

    /// <summary>
    /// The counts of one purge of single-ask question statistics. Mapped by Dapper from AIAssistant.usp_Retention_Manage (ActionId 6). Counts only.
    /// </summary>
    public class AIQuestionSingletonRetentionResult
    {
        /// <summary>
        /// Gets or sets the number of question statistic rows deleted (asked once, no sample, not promoted, not dismissed, older than the period).
        /// </summary>
        public int RowsDeleted { get; set; }

        /// <summary>
        /// Gets or sets the singleton purge period in days that was applied (the setting QuestionStatSingletonPurgeDays clamped to 30 to 3650).
        /// </summary>
        public int RetentionDays { get; set; }
    }

    /// <summary>
    /// The outcome of one run of the retention job: the counts of each step, or null for a step that failed. Counts only.
    /// </summary>
    public class AIRetentionRunResult
    {
        /// <summary>
        /// Gets or sets the counts of the chat text step; null when the step failed.
        /// </summary>
        public AIChatRetentionResult? Chat { get; set; }

        /// <summary>
        /// Gets or sets the counts of the history step; null when the step failed.
        /// </summary>
        public AIHistoryRetentionResult? History { get; set; }

        /// <summary>
        /// Gets or sets the counts of the question sample step; null when the step failed.
        /// </summary>
        public AIQuestionRetentionResult? QuestionSamples { get; set; }

        /// <summary>
        /// Gets or sets the counts of the promoted Draft step; null when the step failed.
        /// </summary>
        public AIPromotedDraftRetentionResult? PromotedDrafts { get; set; }

        /// <summary>
        /// Gets or sets the counts of the single-ask statistics step; null when the step failed.
        /// </summary>
        public AIQuestionSingletonRetentionResult? QuestionSingletons { get; set; }

        /// <summary>
        /// Gets or sets the counts of the security event step; null when the step failed.
        /// </summary>
        public AISecurityEventRetentionResult? SecurityEvents { get; set; }
    }
}
