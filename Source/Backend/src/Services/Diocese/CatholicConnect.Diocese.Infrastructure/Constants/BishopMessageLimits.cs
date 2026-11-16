namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Bishop's message: the column size of Diocese.BishopMessage. The validator uses it; the frontend mirrors it.
    /// </summary>
    public static class BishopMessageLimits
    {
        /// <summary>The longest Bishop's message, plain text (Diocese.BishopMessage.Message).</summary>
        public const int MessageMaxLength = 4000;
    }
}
