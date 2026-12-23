namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and formats of the sign-in forms. The lengths equal the columns of dbo.UserDetails; the password rule is the legacy
    /// portal's rule for a new password. The frontend validator mirrors these values. The limits of this service live in the
    /// Infrastructure project because the validators (API) and the parameter sizes of the repositories both use them, and Infrastructure
    /// is the one project both can see.
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>Maximum length of an e-mail address (dbo.UserDetails.Email).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>Maximum length of the one-time CFR launch code.</summary>
        public const int LaunchCodeMaxLength = 200;

        /// <summary>Maximum length of the entity-type hint of a CFR launch ("diocese", "parish", 2, 3).</summary>
        public const int LaunchEntityTypeMaxLength = 20;

        /// <summary>Minimum length of a password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>Maximum length of a password (the nvarchar(40) password parameters of the procedures).</summary>
        public const int PasswordMaxLength = 40;

        /// <summary>A new password needs a lower-case letter, an upper-case letter, a digit and a character that is none of these.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$";
    }

    /// <summary>
    /// Field limits and formats of the diocese details form; the lengths equal the columns of dbo.Diocese.
    /// </summary>
    public static class DioceseLimits
    {
        /// <summary>Maximum length of the diocese name.</summary>
        public const int NameMaxLength = 250;

        /// <summary>Maximum length of the motto.</summary>
        public const int MottoMaxLength = 255;

        /// <summary>Maximum length of an address line.</summary>
        public const int AddressMaxLength = 255;

        /// <summary>Maximum length of the city.</summary>
        public const int CityMaxLength = 50;

        /// <summary>Maximum length of the zip code.</summary>
        public const int ZipCodeMaxLength = 10;

        /// <summary>Format of the zip code (the legacy rule: 5 digits, optionally followed by a dash and 4 digits).</summary>
        public const string ZipCodePattern = @"^\d{5}(-\d{4})?$";

        /// <summary>Maximum length of the e-mail address.</summary>
        public const int EmailMaxLength = 255;

        /// <summary>Maximum length of a phone number.</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>A phone number holds at least 10 digits (the legacy rule); spaces, brackets, dashes and a plus sign may surround them.</summary>
        public const string PhonePattern = @"^[+()\-\s]*(\d[+()\-\s]*){10,}$";

        /// <summary>Maximum length of the landline country calling code: a plus sign and up to four digits (the length of dbo.Diocese.LandlineCountryCode).</summary>
        public const int LandlineCountryCodeMaxLength = 5;

        /// <summary>Format of the landline country calling code: a plus sign and one to four digits, the first one not zero (+1, +91, +1242).</summary>
        public const string LandlineCountryCodePattern = @"^\+[1-9]\d{0,3}$";

        /// <summary>The country calling code of the United States (the North American numbering plan), the code whose numbers get the US landline rule.</summary>
        public const string UsCountryCode = "+1";

        /// <summary>The characters a typed landline number may hold: digits, spaces, hyphens, dots, brackets and a leading plus sign.</summary>
        public const string PhoneCharactersPattern = @"^\+?[\d\s().\-]+$";

        /// <summary>A US landline after normalising: ten digits, the area code and the exchange code each starting with 2 to 9, then four digits.</summary>
        public const string UsLandlineDigitsPattern = @"^[2-9]\d{2}[2-9]\d{2}\d{4}$";

        /// <summary>A landline of another country after normalising: four to fourteen digits.</summary>
        public const string InternationalLandlineDigitsPattern = @"^\d{4,14}$";

        /// <summary>Maximum length of the fax number.</summary>
        public const int FaxMaxLength = 15;

        /// <summary>Maximum length of the website address.</summary>
        public const int WebsiteMaxLength = 255;

        /// <summary>Maximum text characters of the history and of the notes (rich text, tags not counted: the columns are nvarchar(max), so this limit is the form's and the API's).</summary>
        public const int RichTextMaxLength = 1000;
    }

    /// <summary>
    /// Field limits and formats of the vicariate form; the lengths equal the columns of dbo.Vicariate.
    /// </summary>
    public static class VicariateLimits
    {
        /// <summary>Maximum length of the vicariate code (Id on the form).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>Maximum length of the vicariate name.</summary>
        public const int NameMaxLength = 100;

        /// <summary>Maximum length of a phone number.</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>Format of the mobile number (the legacy mask): (999) 999-9999.</summary>
        public const string MobilePattern = @"^\(\d{3}\) \d{3}-\d{4}$";

        /// <summary>Maximum length of the e-mail address.</summary>
        public const int EmailMaxLength = 50;
    }

    /// <summary>
    /// Field limits and formats of the institute form; the lengths equal the columns of Diocese.Institute.
    /// </summary>
    public static class InstituteLimits
    {
        /// <summary>Maximum length of the institute code (Institute Id on the form).</summary>
        public const int CodeMaxLength = 15;

        /// <summary>Maximum length of the institute name.</summary>
        public const int NameMaxLength = 250;

        /// <summary>The legacy keypress rule of the name: letters, spaces and punctuation, no digit.</summary>
        public const string NamePattern = @"^\D+$";

        /// <summary>Managed by Religious Men.</summary>
        public const int ManageByMen = 1;

        /// <summary>Managed by Religious Women.</summary>
        public const int ManageByWomen = 2;
    }
    /// <summary>
    /// Field limits and formats of the parish and mission parish forms; the lengths equal the columns of dbo.Parish and dbo.UserDetails.
    /// </summary>
    public static class ParishLimits
    {
        /// <summary>The largest parish logo accepted, in bytes (1 MB; the Diocese portal's Parish form).</summary>
        public const int LogoMaxBytes = 1_048_576;

        /// <summary>The longest stored logo file name (dbo.Parish.LogoFileName nvarchar(255)).</summary>
        public const int LogoFileNameMaxLength = 255;

        /// <summary>Maximum length of the code (Id on the form).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>Maximum length of the name and of the patron.</summary>
        public const int NameMaxLength = 250;

        /// <summary>Maximum length of an address line, the e-mail address, the website and the landmark.</summary>
        public const int TextMaxLength = 255;

        /// <summary>Maximum length of the city.</summary>
        public const int CityMaxLength = 100;

        /// <summary>Maximum length of the zip code.</summary>
        public const int ZipCodeMaxLength = 10;

        /// <summary>Maximum length of a phone number.</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>Maximum length of the first or last name of the parish administrator.</summary>
        public const int PersonNameMaxLength = 100;

        /// <summary>A person's name holds letters, spaces, apostrophes, dots and hyphens (the legacy rule was letters only).</summary>
        public const string PersonNamePattern = @"^[\p{L} .'-]+$";
    }

    /// <summary>
    /// Limits of the date fields.
    /// </summary>
    public static class DateLimits
    {
        /// <summary>
        /// How many hours a time zone can be ahead of UTC: a date the user types as "today" is accepted as long as it is not later than
        /// the server's UTC clock plus this offset, so no user is told that today is in the future.
        /// </summary>
        public const int LatestUtcOffsetHours = 14;

        /// <summary>The earliest year a date of the leadership history may have (the year the date is not allowed to precede).</summary>
        public const int EarliestYear = 1500;
    }

    /// <summary>
    /// The four offices of the diocese leadership history (Diocese.LeadershipHistory.RoleKind); the numbers are stored and never change.
    /// </summary>
    public enum DioceseLeadershipRole
    {
        /// <summary>The bishop.</summary>
        Bishop = 1,

        /// <summary>The bishop's secretary.</summary>
        BishopSecretary = 2,

        /// <summary>The vicar general.</summary>
        VicarGeneral = 3,

        /// <summary>The administrator.</summary>
        Administrator = 4
    }

    /// <summary>
    /// Field limits of the leadership history; the lengths equal the columns of Diocese.LeadershipHistory.
    /// </summary>
    public static class DioceseLeadershipLimits
    {
        /// <summary>Maximum length of the name of a past holder.</summary>
        public const int NameMaxLength = 200;

        /// <summary>Maximum length of the notes of a history row.</summary>
        public const int NotesMaxLength = 500;
    }

    /// <summary>
    /// Parameter sizes that are not a field limit.
    /// </summary>
    public static class SqlSize
    {
        /// <summary>The size Dapper and SqlClient use for an nvarchar(max) parameter.</summary>
        public const int Max = -1;
    }
}
