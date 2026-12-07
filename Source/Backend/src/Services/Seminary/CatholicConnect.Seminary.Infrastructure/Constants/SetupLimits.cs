namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of module 2 (Seminary Profile, Staff And Rights, Settings; script 628). The lengths equal the columns of the Seminary tables;
    /// the validators (API) and the parameter sizes of the repositories both use them; the frontend validators mirror them.
    /// </summary>
    public static class SetupLimits
    {
        /// <summary>Maximum length of the seminary name.</summary>
        public const int SeminaryNameMaxLength = 200;

        /// <summary>Maximum length of the abbreviation.</summary>
        public const int AbbreviationMaxLength = 30;

        /// <summary>Maximum length of an address line.</summary>
        public const int AddressMaxLength = 200;

        /// <summary>Maximum length of the city and the county.</summary>
        public const int CityMaxLength = 100;

        /// <summary>Maximum length of the ZIP code.</summary>
        public const int ZipMaxLength = 20;

        /// <summary>Maximum length of a phone or mobile number.</summary>
        public const int PhoneMaxLength = 30;

        /// <summary>Maximum length of the seminary e-mail and website.</summary>
        public const int SeminaryEmailMaxLength = 256;

        /// <summary>Maximum length of a first or last name (Seminary.UserAccount).</summary>
        public const int PersonNameMaxLength = 100;

        /// <summary>Maximum length of an academic year name ("2026-2027").</summary>
        public const int AcademicYearMaxLength = 20;

        /// <summary>Format of an academic year name: four digits, a hyphen, four digits.</summary>
        public const string AcademicYearPattern = @"^\d{4}-\d{4}$";

        /// <summary>Maximum length of the stage list sent to the procedure.</summary>
        public const int StageIdsMaxLength = 50;

        /// <summary>Maximum length of a year level name.</summary>
        public const int YearLevelNameMaxLength = 60;

        /// <summary>Maximum length of a grade ("A-").</summary>
        public const int GradeMaxLength = 10;

        /// <summary>Maximum length of a grade description.</summary>
        public const int GradeDescriptionMaxLength = 100;

        /// <summary>Maximum length of a master list value.</summary>
        public const int MasterValueMaxLength = 150;

        /// <summary>Maximum length of the change types a reason applies to ("1,3,4").</summary>
        public const int AppliesToMaxLength = 20;

        /// <summary>Minimum length of a password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>A password needs a lower-case letter, an upper-case letter, a digit and a character that is none of these (the rule of the other portals).</summary>
        public const string PasswordPattern = @"^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";

        /// <summary>Phone characters.</summary>
        public const string PhonePattern = @"^[0-9+()\-.\s]+$";

        /// <summary>The least number of digits of the seminary phone or fax when one is given.</summary>
        public const int PhoneMinDigits = 10;

        /// <summary>The id of the United States in dbo.Country: its zip code is 5 digits or ZIP+4.</summary>
        public const int UnitedStatesCountryId = 1;

        /// <summary>The zip code of the United States: 5 digits, or 5 digits, a dash and 4 digits (ZIP+4).</summary>
        public const string UnitedStatesZipPattern = @"^\d{5}(-\d{4})?$";

        /// <summary>The form of the seminary e-mail.</summary>
        public const string EmailPattern = @"^[A-Za-z0-9._%+'-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";

        /// <summary>The lowest seminary type (1 Minor Seminary).</summary>
        public const int TypeMinor = 1;

        /// <summary>The highest seminary type (3 Religious Seminary).</summary>
        public const int TypeReligious = 3;

        /// <summary>The first PPF stage (1 Propaedeutic).</summary>
        public const int StageFirstPpf = 1;

        /// <summary>The last PPF stage (4 Vocational Synthesis).</summary>
        public const int StageLastPpf = 4;

        /// <summary>The Minor Seminary pathway (stage 5).</summary>
        public const int StageMinorPathway = 5;

        /// <summary>The first master list type (1 Course Area).</summary>
        public const int MasterTypeFirst = 1;

        /// <summary>The last master list type (6 Document Type).</summary>
        public const int MasterTypeLast = 6;

        /// <summary>The role number of Admin; the roles are defined in Seminary.usp_Staff_Manage: 1 Admin, 2 Formator, 3 Faculty (script 647).</summary>
        public const int StaffRoleAdmin = 1;

        /// <summary>The highest role number a staff member may be given (3 Faculty).</summary>
        public const int StaffRoleLast = 3;

        /// <summary>The longest staff notes (Seminary.Staff.Notes).</summary>
        public const int StaffNotesMaxLength = 1000;

        /// <summary>The highest gender number (0 Male, 1 Female).</summary>
        public const int GenderLast = 1;

        /// <summary>The largest staff photo, in bytes (1 MB, as the Diocese staff photo).</summary>
        public const long StaffPhotoMaxBytes = 1024L * 1024;

        /// <summary>The size of the stored photo file name (Seminary.UserAccount.PhotoFileName).</summary>
        public const int StaffPhotoFileNameMaxLength = 255;

        /// <summary>The folder, relative to Doc_BasePath, under which the staff photos are kept (one flat folder, GUID file names: a person may work in several seminaries and the photo is the person's).</summary>
        public const string StaffPhotoFolder = "StaffPhotos";

        /// <summary>The result code of Seminary.usp_Staff_Manage when the staff member is the Administrator or the caller and the change would make the account inactive or locked.</summary>
        public const int ResultAccountProtected = -7;

        /// <summary>The result code of Seminary.usp_Staff_Manage when the new sign-in e-mail already belongs to another account.</summary>
        public const int ResultEmailUsed = -9;

        /// <summary>The result code of Seminary.usp_Staff_Manage when a state is not an active state of its country.</summary>
        public const int ResultStateNotInCountry = -8;

        /// <summary>The size of the role list parameter of Seminary.usp_Staff_Manage (a JSON array of role numbers).</summary>
        public const int RoleIdsMaxLength = 100;

        /// <summary>The last staff menu a User Rights tick may name (9 Reports).</summary>
        public const int LastStaffFeature = 9;

        /// <summary>The largest theology prerequisite minimum, in credit hours.</summary>
        public const int CreditMinimumMax = 200;

        /// <summary>The longest retention, in years (Seminary.Setting.RetentionYears).</summary>
        public const int RetentionYearsMax = 50;

        /// <summary>Sort column of the staff list: name (the default).</summary>
        public const string SortByName = "Name";

        /// <summary>Sort column of the staff list: start date.</summary>
        public const string SortByStartDate = "StartDate";

        /// <summary>Sort column of the staff list: status.</summary>
        public const string SortByStatus = "Status";

        /// <summary>Procedure outcome: the name, grade or value is already used.</summary>
        public const int ResultDuplicate = -1;

        /// <summary>Procedure outcome: a new account needs a password.</summary>
        public const int ResultPasswordRequired = -2;

        /// <summary>Procedure outcome of the profile procedure: the stages do not fit the type.</summary>
        public const int ResultStagesInvalid = -3;

        /// <summary>Procedure outcome of the staff procedure: the caller would remove their own Administration group.</summary>
        public const int ResultOwnGroup = -3;

        /// <summary>Procedure outcome of the staff procedure: the Administrator keeps Admin with both groups and their access cannot end.</summary>
        public const int ResultAdministratorProtected = -4;

        /// <summary>Procedure outcome of the profile procedure: the seminary is not found.</summary>
        public const int ResultSeminaryNotFound = -4;

        /// <summary>Procedure outcome of the profile procedure (script 638): a seminary owned by a Diocese cannot become a Religious Seminary.</summary>
        public const int ResultReligiousOwner = -7;

        /// <summary>Procedure outcome: the caller cannot end their own access.</summary>
        public const int ResultOwnAccess = -5;

        /// <summary>Procedure outcome: the record is not found in the caller's seminary.</summary>
        public const int ResultNotFound = -6;

        /// <summary>Procedure outcome: the row is in use and was kept.</summary>
        public const int ResultInUse = -7;

        /// <summary>Procedure outcome: the year level cannot move further.</summary>
        public const int ResultCannotMove = -8;
    }
}
