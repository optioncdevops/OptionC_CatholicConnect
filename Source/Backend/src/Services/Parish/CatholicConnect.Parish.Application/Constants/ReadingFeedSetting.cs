namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The settings of the Mass reading sync (section ReadingFeed): the Parish API copies the readings of the coming days from the public USCCB page (bible.usccb.org) into Parish.MassReading
    /// and shows them with the translation credit and the link back to the page. With Enabled false the worker does nothing.
    /// </summary>
    public class ReadingFeedSetting
    {
        /// <summary>The name of the configuration section.</summary>
        public const string SectionName = "ReadingFeed";

        /// <summary>The longest wait for the USCCB page, in seconds.</summary>
        public const int MaxTimeoutSeconds = 120;

        /// <summary>The farthest day ahead the sync copies.</summary>
        public const int MaxDaysAhead = 14;

        /// <summary>Gets or sets a value indicating whether the worker copies readings.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets the address of the readings pages; the page of a day is this address plus MMddyy.cfm.</summary>
        public string BaseUrl { get; set; } = "https://bible.usccb.org/bible/readings/";

        /// <summary>Gets or sets the translation name stored and shown with the text.</summary>
        public string Translation { get; set; } = "New American Bible, revised edition";

        /// <summary>Gets or sets the wait for one page, in seconds (1 to MaxTimeoutSeconds).</summary>
        public int TimeoutSeconds { get; set; } = 15;

        /// <summary>Gets or sets how many days after today the sync also copies (0 to MaxDaysAhead).</summary>
        public int DaysAhead { get; set; } = 3;

        /// <summary>Gets or sets the hours between two rounds of the worker (at least 1).</summary>
        public int IntervalHours { get; set; } = 6;
    }

    /// <summary>
    /// The kinds of Mass reading stored in Parish.MassReading.Kind; the values are fixed once stored.
    /// </summary>
    public enum ReadingKind
    {
        /// <summary>The first reading.</summary>
        First = 1,

        /// <summary>The responsorial psalm.</summary>
        Psalm = 2,

        /// <summary>The second reading.</summary>
        Second = 3,

        /// <summary>The Alleluia or the verse before the Gospel.</summary>
        Acclamation = 4,

        /// <summary>The Gospel.</summary>
        Gospel = 5
    }
}
