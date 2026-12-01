namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Acutis parish form (the legacy add / edit parish form with the defects of the inventory fixed). The lengths equal the column types of
    /// dbo.Parish and dbo.UserDetails (scripts 005, 013 and 033), not the legacy form, which allowed less than the columns (name 150, patron 75, city 25,
    /// e-mail 50) and forced letters only on names; the validator is authoritative and the frontend schema mirrors these values. The e-mail and password
    /// limits of the administrator are in AuthenticationLimits, the phone rules and the image signatures are shared with UserLimits, the logo size and the
    /// date tolerance with DioceseLimits.
    /// </summary>
    public static class ParishLimits
    {
        /// <summary>The longest parish code (dbo.Parish.Code nvarchar(20)).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The longest parish name or patron (dbo.Parish.Name and Patron nvarchar(250)).</summary>
        public const int NameMaxLength = 250;

        /// <summary>The longest address line, e-mail and website (nvarchar(255)).</summary>
        public const int TextMaxLength = 255;

        /// <summary>The longest city (dbo.Parish.City nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip or postal code (dbo.Parish.ZipCode nvarchar(10)).</summary>
        public const int ZipMaxLength = 10;

        /// <summary>The longest mobile or landline number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The longest parish priest name (dbo.Parish.ParishPriest nvarchar(150)).</summary>
        public const int ParishPriestMaxLength = 150;

        /// <summary>The longest first or last name of the administrator (dbo.UserDetails nvarchar(100)).</summary>
        public const int AdminNameMaxLength = 100;

        /// <summary>The longest stored logo file name (dbo.Parish.LogoFileName nvarchar(255)).</summary>
        public const int LogoFileNameMaxLength = 255;

        /// <summary>The most pastors (and the most associate pastors, and the most assistant pastors) a new parish can be given.</summary>
        public const int ClergyMaxCount = 100;

        /// <summary>The size of the SQL parameter that carries a clergy list as a JSON array of identifiers (100 identifiers of at most 11 digits plus separators fit).</summary>
        public const int ClergyIdsSqlSize = 4000;

        /// <summary>The largest logo in bytes (1 MB, as the diocese logo and the user photo).</summary>
        public const int LogoMaxBytes = DioceseLimits.LogoMaxBytes;

        /// <summary>How many hours a time zone can be ahead of UTC (the same tolerance as the diocese dates).</summary>
        public const int LatestUtcOffsetHours = DioceseLimits.LatestUtcOffsetHours;
    }
}
