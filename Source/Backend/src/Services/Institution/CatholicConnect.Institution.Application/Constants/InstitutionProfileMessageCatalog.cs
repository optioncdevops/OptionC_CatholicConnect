namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// The user-facing messages of the Institution Profile page (decision IN22, Institutions phase IN3): the service answers and the validator messages. Title Case, ending with a
    /// period (backend-api-standards 0.27).
    /// </summary>
    public static class InstitutionProfileMessages
    {
        /// <summary>The country is unknown or inactive.</summary>
        public const string CountryInvalid = "Select A Valid Country.";

        /// <summary>The state is not a state of the country.</summary>
        public const string StateNotInCountry = "The State Does Not Belong To The Country.";

        /// <summary>The country has states and none was given.</summary>
        public const string StateRequired = "State Is Required For This Country.";

        /// <summary>Validation: a state without a country.</summary>
        public const string CountryRequiredForState = "Select The Country Of The State.";

        /// <summary>Validation: an identifier that is not positive.</summary>
        public const string SelectionInvalid = "Select A Valid Value.";

        /// <summary>Validation: an address line too long.</summary>
        public const string AddressTooLong = "Address Must Be At Most 255 Characters.";

        /// <summary>Validation: the city too long.</summary>
        public const string CityTooLong = "City Must Be At Most 100 Characters.";

        /// <summary>Validation: the zip code too long.</summary>
        public const string ZipTooLong = "Zip Code Must Be At Most 10 Characters.";

        /// <summary>Validation: a United States zip code in the wrong format.</summary>
        public const string ZipInvalidUnitedStates = "Enter A Valid Zip Code (12345 Or 12345-6789).";

        /// <summary>Validation: the phone is not a phone number.</summary>
        public const string PhoneInvalid = "Enter A Valid Phone Number Of At Least 10 Digits.";

        /// <summary>Validation: the e-mail is not valid or too long.</summary>
        public const string EmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Validation: the website is not an http or https address or too long.</summary>
        public const string WebsiteInvalid = "Enter A Valid Website Starting With http:// Or https://.";

        /// <summary>Validation: the motto too long.</summary>
        public const string MottoTooLong = "Motto Must Be At Most 250 Characters.";

        /// <summary>Validation: the vision too long.</summary>
        public const string VisionTooLong = "Vision Must Be At Most 1000 Characters.";

        /// <summary>Validation: the mission too long.</summary>
        public const string MissionTooLong = "Mission Must Be At Most 1000 Characters.";

        /// <summary>Validation: the logo is larger than 1 MB.</summary>
        public const string LogoTooLarge = "Logo Must Be At Most 1 MB.";

        /// <summary>Validation and service check: the logo is not a PNG or JPEG image.</summary>
        public const string LogoInvalidType = "Logo Must Be A PNG Or JPEG Image.";
    }

    /// <summary>
    /// Log templates of the Institution Profile page. Identifiers only.
    /// </summary>
    public static class InstitutionProfileLogMessages
    {
        /// <summary>An exception while reading the profile or its lists.</summary>
        public const string GetProfileFailed = "Error while reading the profile of institution {InstitutionId}";

        /// <summary>An exception while saving the profile.</summary>
        public const string UpdateProfileFailed = "Error while saving the profile of institution {InstitutionId} by user {UserId}";

        /// <summary>An exception while reading the logo.</summary>
        public const string GetLogoFailed = "Error while reading the logo of institution {InstitutionId}";

        /// <summary>The row names a logo file that is not in the folder.</summary>
        public const string LogoFileMissing = "The logo file of institution {InstitutionId} is missing";

        /// <summary>A replaced, removed or unused logo file could not be deleted.</summary>
        public const string LogoCleanupFailed = "The logo file {FileName} could not be deleted";
    }
}
