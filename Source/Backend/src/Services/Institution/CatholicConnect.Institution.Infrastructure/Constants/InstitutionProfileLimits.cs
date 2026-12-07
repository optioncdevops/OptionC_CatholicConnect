namespace CatholicConnect.Institution.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and formats of the Institution Profile page (decision IN22, Institutions phase IN3). Each length equals the column of dbo.Institution (script 620) and the
    /// parameter of Institution.usp_InstitutionProfile_Manage (script 724); the validator and the repository parameter sizes read them and the frontend validator mirrors them.
    /// </summary>
    public static class InstitutionProfileLimits
    {
        /// <summary>dbo.Institution.AddressLine1 and AddressLine2.</summary>
        public const int AddressMaxLength = 255;

        /// <summary>dbo.Institution.City.</summary>
        public const int CityMaxLength = 100;

        /// <summary>dbo.Institution.ZipCode.</summary>
        public const int ZipMaxLength = 10;

        /// <summary>dbo.Institution.Phone.</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The fewest digits a phone number has.</summary>
        public const int PhoneMinDigits = 10;

        /// <summary>The characters a phone number may hold: digits, +, brackets, hyphen, dot and spaces.</summary>
        public const string PhonePattern = @"^[0-9+()\-.\s]+$";

        /// <summary>dbo.Institution.Email.</summary>
        public const int EmailMaxLength = 255;

        /// <summary>dbo.Institution.Website.</summary>
        public const int WebsiteMaxLength = 255;

        /// <summary>dbo.Institution.Motto.</summary>
        public const int MottoMaxLength = 250;

        /// <summary>dbo.Institution.Vision and Mission.</summary>
        public const int StatementMaxLength = 1000;

        /// <summary>dbo.Institution.LogoFileName (the server-chosen stored name).</summary>
        public const int LogoFileNameMaxLength = 255;

        /// <summary>The largest logo file in bytes: 1 MB (the Parish logo rule).</summary>
        public const int LogoMaxBytes = 1024 * 1024;

        /// <summary>The United States (dbo.Country.Id 1): its zip code must be 5 digits, or 5 + 4.</summary>
        public const int UnitedStatesCountryId = 1;

        /// <summary>The zip format of the United States.</summary>
        public const string UnitedStatesZipPattern = @"^\d{5}(-\d{4})?$";
    }

    /// <summary>
    /// The folders, relative to the service's ApplicationFilePath:Doc_BasePath, where the Institution service stores its files (backend 0.18). The file names are chosen by the
    /// server ("{GUID}{extension}"); the browser never receives a path.
    /// </summary>
    public static class InstitutionFilePaths
    {
        /// <summary>The logos of the institutions (Institution Profile).</summary>
        public const string LogoFolder = "Logos";

        /// <summary>The documents of the institutions (Documents).</summary>
        public const string DocumentFolder = "Documents";
    }

    /// <summary>
    /// The Result of Institution.usp_InstitutionProfile_Manage ActionId 2 (update). The values are fixed by the procedure (script 724).
    /// </summary>
    public enum InstitutionProfileOutcome
    {
        /// <summary>The country is unknown or inactive (-4).</summary>
        CountryInvalid = -4,

        /// <summary>The state is not a state of the country (-5).</summary>
        StateNotInCountry = -5,

        /// <summary>The country has states and none was given (-6).</summary>
        StateRequired = -6,

        /// <summary>The institution was not found (0).</summary>
        NotFound = 0,

        /// <summary>Saved (1).</summary>
        Done = 1
    }
}
