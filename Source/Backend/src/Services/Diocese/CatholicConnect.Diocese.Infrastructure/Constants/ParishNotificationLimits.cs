namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the parish notification form: the column sizes of Diocese.ParishNotification (script 146) and the size of a chosen-parish list. The validators use them; the frontend mirrors them.
    /// </summary>
    public static class ParishNotificationLimits
    {
        /// <summary>The longest notification title (Diocese.ParishNotification.Title, nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest notification text (Diocese.ParishNotification.Content, nvarchar(2000), plain text).</summary>
        public const int ContentMaxLength = 2000;

        /// <summary>The most parishes one notification of scope 3 (chosen parishes) can name.</summary>
        public const int MaxParishes = 500;
    }
}
