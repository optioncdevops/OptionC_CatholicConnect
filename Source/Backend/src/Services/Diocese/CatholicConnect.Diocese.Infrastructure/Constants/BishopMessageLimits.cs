namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Bishop's message (Diocese.BishopMessage, script 120). The validator uses it; the frontend mirrors it.
    /// </summary>
    public static class BishopMessageLimits
    {
        /// <summary>The longest Bishop's message accepted, as rich text HTML (the column is nvarchar(max); the request is bounded, the same value as the pastor message).</summary>
        public const int MessageMaxLength = 20000;

        /// <summary>The most characters of text of a Bishop's message, the tags not counted (the editor's counter; owner request 2026-12-17, QA Communication report 2026-12-18).</summary>
        public const int MessageTextMaxLength = 1000;

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1), so the sanitised HTML is never cut.</summary>
        public const int UnboundedTextSize = -1;

        /// <summary>
        /// Longest search text of the version history (the size of the SQL parameter).
        /// </summary>
        public const int HistorySearchMaxLength = 100;

        /// <summary>
        /// Longest name of the person who saved (the column Diocese.BishopMessageVersion.UpdatedByName).
        /// </summary>
        public const int UpdatedByNameMaxLength = 201;

        /// <summary>
        /// Longest change summary (the column Diocese.BishopMessageVersion.ChangeSummary).
        /// </summary>
        public const int ChangeSummaryMaxLength = 300;
    }
}
