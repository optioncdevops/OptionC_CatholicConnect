namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the My Profile page. The text lengths equal the Diocese.Person columns (script 082), the same ones the Pastors and Staff forms use; the validator is authoritative
    /// and the frontend mirrors these values.
    /// </summary>
    public static class ProfileLimits
    {
        /// <summary>The longest mobile number (nvarchar(20)).</summary>
        public const int MobileMaxLength = 20;

        /// <summary>The longest address line (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip code (nvarchar(10)).</summary>
        public const int ZipCodeMaxLength = 10;

        /// <summary>The largest photo accepted, in bytes (1 MB, the same as the photo of a pastor or a staff member).</summary>
        public const int PhotoMaxBytes = 1_048_576;

        /// <summary>The longest stored photo file name (nvarchar(260)); a GUID plus the extension.</summary>
        public const int PhotoFileNameMaxLength = 260;
    }
}
