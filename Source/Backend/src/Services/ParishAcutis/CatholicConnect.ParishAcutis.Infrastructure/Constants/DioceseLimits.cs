namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Acutis diocese form (the legacy add / edit diocese form with the defects of the inventory fixed). The lengths equal the column
    /// types of dbo.Diocese and dbo.UserDetails (scripts 003, 005 and 028), not the legacy form, which allowed more than the columns (code 50, motto 100);
    /// the validator is authoritative and the frontend schema mirrors these values. The e-mail and password limits of the administrator are in
    /// AuthenticationLimits, the phone rules and the image signatures are shared with UserLimits.
    /// </summary>
    public static class DioceseLimits
    {
        /// <summary>The longest diocese code (dbo.Diocese.Code nvarchar(20)).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The longest diocese name (dbo.Diocese.Name nvarchar(250)).</summary>
        public const int NameMaxLength = 250;

        /// <summary>The longest motto (dbo.Diocese.Motto nvarchar(50)).</summary>
        public const int MottoMaxLength = 50;

        /// <summary>The longest address line (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city (dbo.Diocese.City nvarchar(50)).</summary>
        public const int CityMaxLength = 50;

        /// <summary>The longest zip or postal code (dbo.Diocese.ZipCode nvarchar(10)).</summary>
        public const int ZipMaxLength = 10;

        /// <summary>The longest diocese e-mail (dbo.Diocese.Email nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest mobile or landline number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The longest fax number (dbo.Diocese.Fax nvarchar(15)).</summary>
        public const int FaxMaxLength = 15;

        /// <summary>A fax number holds digits only (the legacy key filter, now a rule of the server).</summary>
        public const string FaxPattern = @"^\d+$";

        /// <summary>The longest website address (dbo.Diocese.Website nvarchar(255)).</summary>
        public const int WebsiteMaxLength = 255;

        /// <summary>The longest first or last name of the administrator (dbo.UserDetails nvarchar(100)).</summary>
        public const int AdminNameMaxLength = 100;

        /// <summary>The largest logo in bytes (1 MB, as the user photo).</summary>
        public const int LogoMaxBytes = 1_048_576;

        /// <summary>The longest stored logo file name (dbo.Diocese.LogoFileName nvarchar(255)).</summary>
        public const int LogoFileNameMaxLength = 255;

        /// <summary>The smallest legacy diocese id or legacy user id (CK_Diocese_LegacyLink of script 152: both above zero).</summary>
        public const int LegacyIdMinValue = 1;

        /// <summary>The largest legacy diocese id or legacy user id (dbo.Diocese.LegacyDioceseId and LegacyUserId are int).</summary>
        public const int LegacyIdMaxValue = int.MaxValue;

        /// <summary>
        /// How many hours a time zone can be ahead of UTC: a date typed as "today" is accepted while it is not later than the server's UTC clock
        /// plus this offset, so no user is told that today is in the future.
        /// </summary>
        public const int LatestUtcOffsetHours = 14;
    }
}
