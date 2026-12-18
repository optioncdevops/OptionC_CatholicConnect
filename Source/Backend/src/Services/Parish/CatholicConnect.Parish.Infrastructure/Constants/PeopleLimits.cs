namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the family forms. The lengths equal the Parish.Family columns (script 064); the phone and zip rules are those of the legacy family form
    /// (10 digits, the United States zip format). The validator is authoritative and the frontend schema mirrors these values.
    /// </summary>
    public static class FamilyLimits
    {
        /// <summary>The longest family code (nvarchar(20)).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The longest family name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest home phone (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The longest e-mail address (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest address line (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip code (nvarchar(10)).</summary>
        public const int ZipMaxLength = 10;

        /// <summary>The most families one bulk update changes.</summary>
        public const int BulkMaxFamilies = 500;

        /// <summary>The most members a new family is created with.</summary>
        public const int NewFamilyMaxMembers = 50;

        /// <summary>The longest reason of a change of the Head of Family (Parish.FamilyHeadHistory.Reason, nvarchar(500), script 748).</summary>
        public const int HeadChangeReasonMaxLength = 500;
    }

    /// <summary>
    /// Limits of the member forms. The lengths equal the Parish.Member and Parish.MemberSacrament columns (script 064) and dbo.UserDetails for the sign-in
    /// e-mail; the password rule is the portal's (8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character); the
    /// photo rule is the one of the profile photo (PNG or JPEG, 1 MB). The validator is authoritative and the frontend schema mirrors these values.
    /// </summary>
    public static class MemberLimits
    {
        /// <summary>The longest member code (nvarchar(20)).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The longest first, middle or last name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest e-mail address, contact or sign-in (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest mobile number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The age from which a member may have sign-in access (owner decision 2026-12-16; Parish.fn_IsUnderAgeMember applies the same age at sign-in).</summary>
        public const int SignInMinimumAge = 18;

        /// <summary>The shortest sign-in password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest sign-in password (dbo.usp_Password_Encrypt takes nvarchar(40)).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>A password holds an upper-case letter, a lower-case letter, a digit and a character that is none of those.</summary>
        public const string PasswordPattern = @"^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";

        /// <summary>The largest annual income the form accepts.</summary>
        public const decimal AnnualIncomeMax = 999_999_999_999.99m;

        /// <summary>The marital status values: 1 Single, 2 Married (the legacy select).</summary>
        public const byte MaritalStatusMax = 2;

        /// <summary>The longest godfather, godmother or pastor name of a sacrament (nvarchar(50)).</summary>
        public const int SacramentNameMaxLength = 50;

        /// <summary>The longest parish, place, sponsor, spouse, burial place or rite of a sacrament (nvarchar(150)).</summary>
        public const int SacramentPlaceMaxLength = 150;

        /// <summary>The longest anointing place or parish (nvarchar(100)).</summary>
        public const int AnointingPlaceMaxLength = 100;

        /// <summary>The longest matrimony witness (nvarchar(30)).</summary>
        public const int WitnessMaxLength = 30;

        /// <summary>The largest photo in bytes (1 MB).</summary>
        public const int PhotoMaxBytes = 1_048_576;

        /// <summary>The longest stored photo file name (Parish.Member.PhotoFileName nvarchar(255)).</summary>
        public const int PhotoFileNameMaxLength = 255;
    }

    /// <summary>
    /// Limits of the member notes. The lengths equal the Parish.MemberNote columns (script 064).
    /// </summary>
    public static class MemberNoteLimits
    {
        /// <summary>The longest title (nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest note text kept by the validator (the column is nvarchar(max)).</summary>
        public const int NotesMaxLength = 4000;
    }

    /// <summary>
    /// Limits of the staff form (phase 4). The lengths equal the Parish.Staff and dbo.UserDetails columns (script 070); the contact details use ProfileLimits
    /// (Parish.UserProfile).
    /// </summary>
    public static class StaffLimits
    {
        /// <summary>The longest staff code (nvarchar(20)).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The longest first, middle or last name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest e-mail address, contact or sign-in (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The shortest sign-in password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest sign-in password (dbo.usp_Password_Encrypt takes nvarchar(40)).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>The largest photo in bytes (1 MB).</summary>
        public const int PhotoMaxBytes = 1_048_576;

        /// <summary>The longest stored photo file name (Parish.UserProfile.PhotoFileName nvarchar(255)).</summary>
        public const int PhotoFileNameMaxLength = 255;

        /// <summary>The most roles a staff member holds.</summary>
        public const int MaxRoles = 20;
    }

    /// <summary>
    /// Limits of the staff notes. The lengths equal the Parish.StaffNote columns (script 070).
    /// </summary>
    public static class StaffNoteLimits
    {
        /// <summary>The longest title (nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest note text kept by the validator (the column is nvarchar(max)).</summary>
        public const int NotesMaxLength = 4000;
    }

    /// <summary>
    /// Limits of the household forms (Parish.Household and Parish.HouseholdFamily, script 852). The address uses FamilyLimits; the validator is authoritative and
    /// the frontend schema mirrors these values.
    /// </summary>
    public static class HouseholdLimits
    {
        /// <summary>The longest household name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest reason of a removed family (Parish.HouseholdFamily.Reason, nvarchar(500)).</summary>
        public const int RemoveReasonMaxLength = 500;

        /// <summary>The most families a new household is created with.</summary>
        public const int NewHouseholdMaxFamilies = 20;
    }
}
