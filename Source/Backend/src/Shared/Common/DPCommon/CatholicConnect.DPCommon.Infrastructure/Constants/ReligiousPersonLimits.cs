namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// The types of a religious person (dbo.Role ids, dbo.ReligiousPerson.RoleId): the page of each portal passes its type to the shared service.
    /// </summary>
    public static class ReligiousPersonType
    {
        /// <summary>Religious Men (role 8).</summary>
        public const int Men = 8;

        /// <summary>Religious Women (role 9).</summary>
        public const int Women = 9;

        /// <summary>Seminarians (role 35).</summary>
        public const int Seminarian = 35;
    }

    /// <summary>
    /// Limits of the religious person form (phase 4 step B). The lengths equal the dbo.ReligiousPerson, dbo.ReligiousPersonSacrament,
    /// dbo.ReligiousPersonEducation and dbo.ReligiousPersonFormation columns (script 072); the validators and the parameter sizes both use them.
    /// </summary>
    public static class ReligiousPersonLimits
    {
        /// <summary>The longest first, middle or last name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest e-mail address, contact or sign-in (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest mobile or fax number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The fewest digits of a mobile number.</summary>
        public const int PhoneMinDigits = 10;

        /// <summary>The characters a phone number may hold: digits, spaces, +, (, ), - and dots.</summary>
        public const string PhonePattern = @"^[0-9+()\-.\s]+$";

        /// <summary>The longest consecrators text (nvarchar(150)).</summary>
        public const int ConsecratorsMaxLength = 150;

        /// <summary>The longest address line (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip code (nvarchar(20)).</summary>
        public const int ZipMaxLength = 20;

        /// <summary>The United States is country 1; its zip code is 12345 or 12345-6789.</summary>
        public const int UnitedStatesCountryId = 1;

        /// <summary>The United States zip code format.</summary>
        public const string UnitedStatesZipPattern = @"^\d{5}(-\d{4})?$";

        /// <summary>The longest notes text kept by the validator (the column is nvarchar(max)).</summary>
        public const int NotesMaxLength = 4000;

        /// <summary>The shortest sign-in password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest sign-in password (dbo.usp_Password_Encrypt takes nvarchar(40)).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>A password holds an upper-case letter, a lower-case letter, a digit and a character that is none of those (the portals' policy).</summary>
        public const string PasswordPattern = @"^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";

        /// <summary>The longest godfather, godmother, pastor or bishop name of a sacrament, and an ordination witness (nvarchar(50)).</summary>
        public const int SacramentNameMaxLength = 50;

        /// <summary>The longest parish, place, burial place or rite of a sacrament (nvarchar(150)).</summary>
        public const int SacramentPlaceMaxLength = 150;

        /// <summary>The longest anointing place or parish (nvarchar(100)).</summary>
        public const int AnointingPlaceMaxLength = 100;

        /// <summary>The longest institution of an education or formation row (nvarchar(200)).</summary>
        public const int InstitutionMaxLength = 200;

        /// <summary>The longest head of a formation institution (nvarchar(50)).</summary>
        public const int HeadOfInstitutionMaxLength = 50;

        /// <summary>The longest notes of an education row (nvarchar(1000)).</summary>
        public const int EducationNotesMaxLength = 1000;

        /// <summary>The longest place of a formation row (nvarchar(150)).</summary>
        public const int FormationPlaceMaxLength = 150;

        /// <summary>The education levels above this one need a program (the legacy form asked for one above level 3).</summary>
        public const int ProgramRequiredAboveLevel = 3;

        /// <summary>The largest UTC offset of a time zone in hours: a date is "in the future" only when it is after today in every time zone.</summary>
        public const int LatestUtcOffsetHours = 14;

        /// <summary>The earliest year of passing.</summary>
        public const int EarliestYear = 1900;

        /// <summary>The most rows of the education or the formation grid.</summary>
        public const int MaxGridRows = 30;

        /// <summary>The largest photo in bytes (1 MB).</summary>
        public const int PhotoMaxBytes = 1_048_576;

        /// <summary>The longest stored photo file name (dbo.ReligiousPerson.PhotoFileName nvarchar(255)).</summary>
        public const int PhotoFileNameMaxLength = 255;

        /// <summary>The number of leading bytes read to recognise an image.</summary>
        public const int ImageSignatureLength = 8;

        /// <summary>The PNG file signature.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>The JPEG file signature.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

        /// <summary>The PNG file extension.</summary>
        public const string PngExtension = ".png";

        /// <summary>The short JPEG file extension.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The long JPEG file extension.</summary>
        public const string JpegExtension = ".jpeg";
    }
}
