namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of the Acutis Seminaries page (Seminary.Seminary, Seminary.UserAccount and Seminary.OwnershipTransfer, scripts 614,
    /// 625 and 636; procedure Seminary.usp_AcutisSeminary_Manage). The validators and the parameter sizes of the repository both use them; the frontend validator mirrors them.
    /// </summary>
    public static class AcutisSeminaryLimits
    {
        /// <summary>The longest seminary name (Seminary.Seminary.Name nvarchar(200)).</summary>
        public const int NameMaxLength = 200;

        /// <summary>The longest abbreviation (nvarchar(30)).</summary>
        public const int AbbreviationMaxLength = 30;

        /// <summary>The longest address line (nvarchar(200)).</summary>
        public const int AddressMaxLength = 200;

        /// <summary>The longest city and county (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest ZIP code (nvarchar(20)).</summary>
        public const int ZipMaxLength = 20;

        /// <summary>The longest phone, fax or mobile number (nvarchar(30)).</summary>
        public const int PhoneMaxLength = 30;

        /// <summary>The form of the seminary e-mail and the Administrator sign-in e-mail.</summary>
        public const string EmailPattern = @"^[A-Za-z0-9._%+'-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";

        /// <summary>The longest seminary e-mail and website (nvarchar(256)).</summary>
        public const int EmailMaxLength = 256;

        /// <summary>The longest first and last name of the Administrator (Seminary.UserAccount, nvarchar(100)).</summary>
        public const int PersonNameMaxLength = 100;

        /// <summary>The longest sign-in e-mail of the Administrator (Seminary.UserAccount.Email nvarchar(255)).</summary>
        public const int AdminEmailMaxLength = 255;

        /// <summary>The longest stage list sent to the procedure ("1,2,3,4"; @StageIds nvarchar(50)).</summary>
        public const int StageIdsMaxLength = 50;

        /// <summary>The longest reason of an ownership transfer (Seminary.OwnershipTransfer.Reason nvarchar(500)).</summary>
        public const int ReasonMaxLength = 500;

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
        public const byte OwnerDiocese = 1;

        /// <summary>Owner type of a congregation (Seminary.Seminary.OwnerType).</summary>
        public const byte OwnerCongregation = 2;

        /// <summary>Sort column of the list: name (the default).</summary>
        public const string SortByName = "Name";

        /// <summary>Sort column of the list: seminary type.</summary>
        public const string SortByType = "Type";

        /// <summary>Sort column of the list: owner type.</summary>
        public const string SortByOwnerType = "OwnerType";

        /// <summary>Sort column of the list: owner name.</summary>
        public const string SortByOwner = "Owner";

        /// <summary>Sort column of the list: city.</summary>
        public const string SortByCity = "City";

        /// <summary>Sort column of the list: the diocese where the seminary stands.</summary>
        public const string SortByDiocese = "Diocese";

        /// <summary>Sort column of the list: number of seminarians.</summary>
        public const string SortBySeminarians = "Seminarians";

        /// <summary>Sort column of the list: status.</summary>
        public const string SortByStatus = "Status";

        /// <summary>Procedure outcome: the change was made (update, status, transfer).</summary>
        public const int ResultDone = 1;

        /// <summary>Procedure outcome: the name is used by another active seminary.</summary>
        public const int ResultNameExists = -1;

        /// <summary>Procedure outcome: the Administrator e-mail is used by a Seminary account.</summary>
        public const int ResultAdminEmailExists = -2;

        /// <summary>Procedure outcome: the stages do not fit the seminary type.</summary>
        public const int ResultStagesInvalid = -3;

        /// <summary>Procedure outcome: the seminary is not found (or is deleted).</summary>
        public const int ResultNotFound = -4;

        /// <summary>Procedure outcome: the new owner of a transfer is the current owner.</summary>
        public const int ResultSameOwner = -5;

        /// <summary>Procedure outcome: the owner is not valid (a diocese, congregation or province that is missing, deleted or inactive, or a province of another congregation).</summary>
        public const int ResultOwnerInvalid = -6;

        /// <summary>Procedure outcome (script 638): a Religious Seminary would be owned by a Diocese (an update to the Religious type of a diocesan seminary, or a transfer of a Religious Seminary to a diocese).</summary>
        public const int ResultReligiousOwner = -7;
    }
}
