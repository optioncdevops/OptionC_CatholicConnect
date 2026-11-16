namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Pastors screens (the Add and Edit Pastor form and its tabs). The text lengths equal the columns of dbo.UserDetails and the Diocese.Person tables
    /// (scripts 005 and 082); the rules are the legacy form rules. The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class PriestLimits
    {
        /// <summary>The role id of a Bishop (a Bishop never has a parish and the diocese has at most one).</summary>
        public const int BishopRoleId = 4;

        /// <summary>The role id of a Pastor.</summary>
        public const int PastorRoleId = 6;

        /// <summary>The role id of an Associate Pastor.</summary>
        public const int AssociatePastorRoleId = 11;

        /// <summary>The role id of an Assistant Pastor.</summary>
        public const int AssistantPastorRoleId = 12;

        /// <summary>The longest first or last name (nvarchar(100) of dbo.UserDetails).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest middle name (nvarchar(50)).</summary>
        public const int MiddleNameMaxLength = 50;

        /// <summary>The longest contact or login e-mail (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest mobile number (nvarchar(20)).</summary>
        public const int MobileMaxLength = 20;

        /// <summary>The longest consecrators text (nvarchar(150)).</summary>
        public const int ConsecratorsMaxLength = 150;

        /// <summary>The longest address line (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip code (nvarchar(10)).</summary>
        public const int ZipCodeMaxLength = 10;

        /// <summary>The longest name of a person in the Sacraments tab: god father, god mother, pastor, bishop (nvarchar(50)).</summary>
        public const int SacramentPersonMaxLength = 50;

        /// <summary>The longest parish, place, burial place or rites text in the Sacraments tab (nvarchar(150)).</summary>
        public const int SacramentTextMaxLength = 150;

        /// <summary>The longest place of the anointing (nvarchar(100)).</summary>
        public const int AnointingPlaceMaxLength = 100;

        /// <summary>The longest institution of an education or formation row (nvarchar(200)).</summary>
        public const int InstitutionMaxLength = 200;

        /// <summary>The longest head of the institution of a formation row (nvarchar(50)).</summary>
        public const int FormationHeadMaxLength = 50;

        /// <summary>The longest place of a formation row (nvarchar(150)).</summary>
        public const int FormationPlaceMaxLength = 150;

        /// <summary>The earliest year of passing an education row accepts.</summary>
        public const int EarliestEducationYear = 1900;

        /// <summary>The education level up to which no program is asked for (the legacy rule: a program is asked for above level 3).</summary>
        public const int LastLevelWithoutPrograms = 3;

        /// <summary>The largest photo or signature image accepted, in bytes (1 MB).</summary>
        public const int ImageMaxBytes = 1_048_576;

        /// <summary>The longest stored file name of a photo or signature (nvarchar(260)); a GUID plus the extension.</summary>
        public const int StoredFileNameMaxLength = 260;
    }
}
