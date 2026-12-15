namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the My Profile page. The lengths equal the Parish.UserProfile columns (script 060); the phone, zip and photo rules are those of the
    /// portals' user forms (the legacy form asked for 10 digits and a photo of at most 1,024 KB). The validator is authoritative and the frontend
    /// schema mirrors these values.
    /// </summary>
    public static class ProfileLimits
    {
        /// <summary>The longest mobile number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The fewest digits a mobile number has.</summary>
        public const int PhoneMinDigits = 10;

        /// <summary>A phone number holds digits, spaces, brackets, plus, dot and hyphen only.</summary>
        public const string PhonePattern = @"^[0-9+()\-.\s]+$";

        /// <summary>The longest address line (nvarchar(150)).</summary>
        public const int AddressMaxLength = 150;

        /// <summary>The longest city (nvarchar(50)).</summary>
        public const int CityMaxLength = 50;

        /// <summary>The longest zip or postal code (nvarchar(20)).</summary>
        public const int ZipMaxLength = 20;

        /// <summary>The zip code of the United States: 5 digits, or 5 digits, a hyphen and 4 digits (the legacy rule, applied to that country only).</summary>
        public const string UnitedStatesZipPattern = @"^\d{5}(-\d{4})?$";

        /// <summary>The identifier of the United States in dbo.Country (the legacy id kept by script 002).</summary>
        public const int UnitedStatesCountryId = 1;

        /// <summary>The largest photo in bytes (1 MB).</summary>
        public const int PhotoMaxBytes = 1_048_576;

        /// <summary>The longest stored photo file name (Parish.UserProfile.PhotoFileName nvarchar(255)).</summary>
        public const int PhotoFileNameMaxLength = 255;

        /// <summary>The digits of the e-mail change code (Parish.usp_Profile_EmailChange_Manage @Code nvarchar(6), script 883).</summary>
        public const int EmailCodeLength = 6;

        /// <summary>The e-mail change code is exactly six digits.</summary>
        public const string EmailCodePattern = @"^\d{6}$";

        /// <summary>The minutes an e-mail change code stays valid.</summary>
        public const int EmailCodeMinutes = 10;

        /// <summary>The wrong codes allowed per user in one hour; the next try is refused until the hour has passed.</summary>
        public const int EmailCodeMaxAttempts = 5;

        /// <summary>The seconds a user waits before another code is mailed.</summary>
        public const int EmailCodeResendSeconds = 60;
    }
}
