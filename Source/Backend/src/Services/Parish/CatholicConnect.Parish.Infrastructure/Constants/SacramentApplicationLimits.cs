namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the sacrament applications (the columns of Parish.SacramentApplication, script 902).
    /// </summary>
    public static class SacramentApplicationLimits
    {
        /// <summary>The longest notes of an application or note of a decision (nvarchar(500)).</summary>
        public const int TextMaxLength = 500;

        /// <summary>The highest sacrament (3 confirmation).</summary>
        public const byte KindMax = 3;

        /// <summary>The highest status (3 rejected).</summary>
        public const byte StatusMax = 3;

        /// <summary>The latest preferred date, in years from today: a date further away is a typing mistake.</summary>
        public const int PreferredDateMaxYears = 5;
    }
}
