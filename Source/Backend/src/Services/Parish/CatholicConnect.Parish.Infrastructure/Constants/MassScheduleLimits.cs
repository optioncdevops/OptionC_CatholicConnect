namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the mass schedule (the columns of script 089 and the legacy form). The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class MassScheduleLimits
    {
        /// <summary>The longest description and note (nvarchar(150)).</summary>
        public const int TextMaxLength = 150;

        /// <summary>The longest place name (nvarchar(50)).</summary>
        public const int PlaceNameMaxLength = 50;

        /// <summary>The most times one schedule may have.</summary>
        public const int TimesMax = 20;

        /// <summary>The first schedule type (Daily Services).</summary>
        public const byte FirstType = 1;

        /// <summary>The last schedule type (Special Services).</summary>
        public const byte LastType = 5;

        /// <summary>The weekly type (Weekly Services), the days required.</summary>
        public const byte WeeklyType = 2;

        /// <summary>The monthly type (Monthly Services), the days required.</summary>
        public const byte MonthlyType = 3;

        /// <summary>The feast type (Feast Celebration), the date and description required.</summary>
        public const byte FeastType = 4;

        /// <summary>The special type (Special Services), the date and description required.</summary>
        public const byte SpecialType = 5;

        /// <summary>The longest span of one liturgy calendar read, in days.</summary>
        public const int CalendarMaxDays = 62;
    }
}
