namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the activity form: the column sizes of Diocese.Activity and the rules of the legacy form. The validators and the service use them; the frontend mirrors them.
    /// </summary>
    public static class ActivityLimits
    {
        /// <summary>The longest activity title (Diocese.Activity.Title).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest objective or results text (plain text).</summary>
        public const int TextMaxLength = 2000;

        /// <summary>The longest sponsor name.</summary>
        public const int SponsoredByMaxLength = 50;

        /// <summary>The largest number of participants of one kind (the legacy field held four digits).</summary>
        public const int ParticipantsMax = 9999;

        /// <summary>The largest expenses amount (the legacy field held nine characters, two of them decimals).</summary>
        public const decimal ExpensesMax = 9999999.99m;

        /// <summary>The most people that may head one activity.</summary>
        public const int MaxOrganizers = 20;

        /// <summary>The first activity status: Planned.</summary>
        public const int StatusMin = 1;

        /// <summary>The last activity status: Cancelled (1 Planned, 2 Pending, 3 In Progress, 4 Completed, 5 Postponed, 6 Cancelled).</summary>
        public const int StatusMax = 6;

        /// <summary>The most rows the Headed By choices return.</summary>
        public const int MaxPersonRows = 50;

        /// <summary>The number of Headed By choices returned when the request gives none.</summary>
        public const int DefaultPersonRows = 10;
    }
}
