namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and fixed values of the Seminaries page of the Diocese and Congregation portals (Seminary.Seminary and Seminary.UserAccount, scripts 614 and 625). The validators
    /// and the parameter sizes of the repository both use them; the frontend validator mirrors them.
    /// </summary>
    public static class OwnerSeminaryLimits
    {
        /// <summary>Maximum length of the seminary name (Seminary.Seminary.Name).</summary>
        public const int NameMaxLength = 200;

        /// <summary>Maximum length of the abbreviation.</summary>
        public const int AbbreviationMaxLength = 30;

        /// <summary>Maximum length of an address line.</summary>
        public const int AddressMaxLength = 200;

        /// <summary>Maximum length of the city and the county.</summary>
        public const int CityMaxLength = 100;

        /// <summary>Maximum length of the ZIP code.</summary>
        public const int ZipMaxLength = 20;

        /// <summary>Maximum length of a phone, fax or mobile number.</summary>
        public const int PhoneMaxLength = 30;

        /// <summary>The least number of digits of a phone, fax or mobile number when one is given.</summary>
        public const int PhoneMinDigits = 10;

        /// <summary>The id of the United States in dbo.Country: its zip code is 5 digits or ZIP+4.</summary>
        public const int UnitedStatesCountryId = 1;

        /// <summary>The zip code of the United States: 5 digits, or 5 digits, a dash and 4 digits (ZIP+4).</summary>
        public const string UnitedStatesZipPattern = @"^\d{5}(-\d{4})?$";

        /// <summary>The form of an e-mail address (the seminary e-mail and the Administrator sign-in e-mail).</summary>
        public const string EmailPattern = @"^[A-Za-z0-9._%+'-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";

        /// <summary>Maximum length of the seminary e-mail and website.</summary>
        public const int EmailMaxLength = 256;

        /// <summary>Maximum length of the Administrator's first and last name (Seminary.UserAccount).</summary>
        public const int PersonNameMaxLength = 100;

        /// <summary>Maximum length of the Administrator's sign-in e-mail (Seminary.UserAccount.Email).</summary>
        public const int AdminEmailMaxLength = 255;

        /// <summary>Maximum length of the stage list sent to the procedure ("1,2,3,4").</summary>
        public const int StageIdsMaxLength = 50;

        /// <summary>Seminary type: Minor Seminary (offers only the Minor Seminary pathway, stage 5).</summary>
        public const int TypeMinor = 1;

        /// <summary>Seminary type: Religious Seminary (the highest type value).</summary>
        public const int TypeReligious = 3;

        /// <summary>The first PPF stage (Propaedeutic).</summary>
        public const int StageFirstPpf = 1;

        /// <summary>The last PPF stage (Vocational Synthesis).</summary>
        public const int StageLastPpf = 4;

        /// <summary>The Minor Seminary pathway (not a PPF stage).</summary>
        public const int StageMinorPathway = 5;

        /// <summary>Owner type of a diocese (Seminary.Seminary.OwnerType).</summary>
        public const int OwnerDiocese = 1;

        /// <summary>Owner type of a congregation (Seminary.Seminary.OwnerType).</summary>
        public const int OwnerCongregation = 2;

        /// <summary>Sort column of the list: name (the default).</summary>
        public const string SortByName = "Name";

        /// <summary>Sort column of the list: type.</summary>
        public const string SortByType = "Type";

        /// <summary>Sort column of the list: city.</summary>
        public const string SortByCity = "City";

        /// <summary>Sort column of the list: number of seminarians.</summary>
        public const string SortBySeminarians = "Seminarians";

        /// <summary>Sort column of the list: status.</summary>
        public const string SortByStatus = "Status";

        /// <summary>Procedure outcome: the name is used by another active seminary.</summary>
        public const int ResultNameExists = -1;

        /// <summary>Procedure outcome: the Administrator e-mail is used by a Seminary account.</summary>
        public const int ResultAdminEmailExists = -2;

        /// <summary>Procedure outcome: the stages do not fit the seminary type.</summary>
        public const int ResultStagesInvalid = -3;

        /// <summary>Procedure outcome: the seminary is not found or not owned by the caller.</summary>
        public const int ResultNotFound = -4;
    }
}
