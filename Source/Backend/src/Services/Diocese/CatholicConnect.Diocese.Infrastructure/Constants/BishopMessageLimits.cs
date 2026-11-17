namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Bishop's message (Diocese.BishopMessage, script 120). The validator uses it; the frontend mirrors it.
    /// </summary>
    public static class BishopMessageLimits
    {
        /// <summary>The longest Bishop's message accepted, as rich text HTML (the column is nvarchar(max); the request is bounded, the same value as the pastor message).</summary>
        public const int MessageMaxLength = 20000;

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1), so the sanitised HTML is never cut.</summary>
        public const int UnboundedTextSize = -1;
    }
}
