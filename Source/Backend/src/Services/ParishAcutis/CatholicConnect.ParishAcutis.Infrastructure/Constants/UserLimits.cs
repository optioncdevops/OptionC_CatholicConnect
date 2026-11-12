namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Acutis user form. The lengths equal the column types of ParishAcutis.UserDetails (script 051);
    /// the validator is authoritative and the frontend schema mirrors these values. The e-mail and password limits are in AuthenticationLimits.
    /// </summary>
    public static class UserLimits
    {
        /// <summary>The longest first name (ParishAcutis.UserDetails.FirstName nvarchar(100)).</summary>
        public const int FirstNameMaxLength = 100;

        /// <summary>The longest middle name (ParishAcutis.UserDetails.MiddleName nvarchar(50)).</summary>
        public const int MiddleNameMaxLength = 50;

        /// <summary>The longest last name (ParishAcutis.UserDetails.LastName nvarchar(100)).</summary>
        public const int LastNameMaxLength = 100;

        /// <summary>The longest phone number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The fewest digits a phone number has (the legacy form asked for 10 digits).</summary>
        public const int PhoneMinDigits = 10;

        /// <summary>A phone number holds digits, spaces, brackets, plus, dot and hyphen only.</summary>
        public const string PhonePattern = @"^[0-9+()\-.\s]+$";

        /// <summary>The longest address line (nvarchar(150)).</summary>
        public const int AddressMaxLength = 150;

        /// <summary>The longest city (nvarchar(50)).</summary>
        public const int CityMaxLength = 50;

        /// <summary>The longest zip or postal code (nvarchar(20)).</summary>
        public const int ZipMaxLength = 20;

        /// <summary>The zip code of the United States: 5 digits, or 5 digits, a hyphen and 4 digits (the legacy rule, now applied to that country only).</summary>
        public const string UnitedStatesZipPattern = @"^\d{5}(-\d{4})?$";

        /// <summary>The identifier of the United States in dbo.Country (the legacy id kept by script 002).</summary>
        public const int UnitedStatesCountryId = 1;

        /// <summary>The value of the male gender (ParishAcutis.UserDetails.Gender).</summary>
        public const byte GenderMale = 0;

        /// <summary>The value of the female gender (ParishAcutis.UserDetails.Gender).</summary>
        public const byte GenderFemale = 1;

        /// <summary>The largest photo in bytes (1 MB; the legacy form allowed 1,024 KB in the browser only).</summary>
        public const int PhotoMaxBytes = 1_048_576;

        /// <summary>The longest stored photo file name (ParishAcutis.UserDetails.PhotoFileName nvarchar(255)).</summary>
        public const int PhotoFileNameMaxLength = 255;

        /// <summary>The extension of a PNG photo.</summary>
        public const string PngExtension = ".png";

        /// <summary>The extension of a JPEG photo.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The other extension of a JPEG photo.</summary>
        public const string JpegExtension = ".jpeg";

        /// <summary>The number of leading bytes read to recognise the type of a photo.</summary>
        public const int PhotoSignatureLength = 8;

        /// <summary>Gets the first bytes of every PNG file.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>Gets the first bytes of every JPEG file.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];
    }
}
