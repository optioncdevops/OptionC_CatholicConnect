namespace CatholicConnect.Institution.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and sort columns of the Staff page (decisions IN10, IN25, Institutions phase IN3). The lengths equal dbo.InstitutionStaff (script 622) and the parameters of
    /// Institution.usp_Staff_Manage (script 827); the validators and the repository read them and the frontend validator mirrors them.
    /// </summary>
    public static class StaffLimits
    {
        /// <summary>dbo.InstitutionStaff.FirstName and LastName.</summary>
        public const int NameMaxLength = 100;

        /// <summary>dbo.InstitutionStaff.Email.</summary>
        public const int EmailMaxLength = 255;

        /// <summary>dbo.InstitutionStaff.Phone.</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>dbo.InstitutionStaff.AddressLine1 and AddressLine2.</summary>
        public const int AddressLineMaxLength = 255;

        /// <summary>dbo.InstitutionStaff.City.</summary>
        public const int CityMaxLength = 100;

        /// <summary>dbo.InstitutionStaff.ZipCode.</summary>
        public const int ZipCodeMaxLength = 10;

        /// <summary>dbo.InstitutionStaff.Notes.</summary>
        public const int NotesMaxLength = 1000;

        /// <summary>The fewest characters the person picker searches with (the picker reads a whole diocese and matches the start of the names or the e-mail).</summary>
        public const int PersonSearchMinLength = 3;

        /// <summary>The list sort column of the name (the default).</summary>
        public const string SortByName = "name";

        /// <summary>The list sort column of the job role.</summary>
        public const string SortByJobRole = "jobRole";

        /// <summary>The list sort column of the role category.</summary>
        public const string SortByCategory = "category";

        /// <summary>The list sort column of the source.</summary>
        public const string SortBySource = "source";

        /// <summary>The list sort column of the Date From.</summary>
        public const string SortByDateFrom = "dateFrom";

        /// <summary>The list sort column of the Date To.</summary>
        public const string SortByDateTo = "dateTo";

        /// <summary>Every sort column the list accepts (the procedure maps them through a CASE whitelist).</summary>
        public static readonly IReadOnlyList<string> SortColumns = [SortByName, SortByJobRole, SortByCategory, SortBySource, SortByDateFrom, SortByDateTo];
    }

    /// <summary>
    /// Where a staff person comes from (computed by Institution.usp_Staff_Manage, script 827; the values are fixed). 1 is a person entered by the institution, 3 to 5 a person
    /// picked from the diocese, 2 a row added by a congregation assignment (IN25, never chosen on the form).
    /// </summary>
    public enum StaffSource
    {
        /// <summary>Entered By The Institution.</summary>
        Entered = 1,

        /// <summary>Assigned By Congregation (read only here, IN25).</summary>
        Congregation = 2,

        /// <summary>A parish member (Parish.Member).</summary>
        ParishMember = 3,

        /// <summary>A pastor (dbo.UserDetails with role 6).</summary>
        Pastor = 4,

        /// <summary>A religious (dbo.ReligiousPerson).</summary>
        Religious = 5
    }

    /// <summary>
    /// The status filter of the Staff list.
    /// </summary>
    public enum StaffStatus
    {
        /// <summary>Current rows (no Date To).</summary>
        Current = 1,

        /// <summary>Past rows (with a Date To).</summary>
        Past = 2
    }

    /// <summary>
    /// The Result of the writes of Institution.usp_Staff_Manage (script 827, re-created by 927; a positive result is a staff id or 1). Fixed by the procedure.
    /// </summary>
    public enum StaffOutcome
    {
        /// <summary>Another person currently holds this Head role here (-22, script 927): one current holder per Head role (script 926).</summary>
        HeadRoleTaken = -22,

        /// <summary>Another staff person here already has the new e-mail or names of an entered person (-21).</summary>
        PersonExists = -21,

        /// <summary>The e-mail of a person who has or had a login here is read only (-20).</summary>
        EmailLocked = -20,

        /// <summary>The Date From of a role change is in the future (-19).</summary>
        RoleChangeDateFuture = -19,

        /// <summary>The person is already signed in here: the row was linked, nothing to invite (-16).</summary>
        AlreadySignedIn = -16,

        /// <summary>Date To is before the row's Date From (-14).</summary>
        DateToInvalid = -14,

        /// <summary>At least one active Admin must remain (-11).</summary>
        LastAdmin = -11,

        /// <summary>Can Sign In needs an e-mail (-10).</summary>
        EmailMissing = -10,

        /// <summary>The row has ended (-9).</summary>
        Ended = -9,

        /// <summary>The Date From of a new role must be after the current Date From (-8).</summary>
        RoleChangeDateInvalid = -8,

        /// <summary>The person already holds that job role here (-7).</summary>
        Duplicate = -7,

        /// <summary>The person is assigned here by the congregation (-6, IN25).</summary>
        AssignedByCongregation = -6,

        /// <summary>The picked person is not in the institution's diocese (-5).</summary>
        PersonNotFound = -5,

        /// <summary>The job role is not an active role of the institution (-4).</summary>
        JobRoleInvalid = -4,

        /// <summary>The row is kept by the congregation (-2, IN25).</summary>
        CongregationRow = -2,

        /// <summary>Only the Admin may do this (-1).</summary>
        AdminOnly = -1,

        /// <summary>No such staff row in the institution (0).</summary>
        NotFound = 0
    }

    /// <summary>
    /// The access the Admin gives a staff person on one feature (the Access tab, IN9): stored as Institution.UserModuleAccess CanView / CanManage (script 828).
    /// </summary>
    public enum StaffAccessLevel
    {
        /// <summary>No access (no row).</summary>
        None = 0,

        /// <summary>View (CanView).</summary>
        View = 1,

        /// <summary>Manage (CanView and CanManage).</summary>
        Manage = 2
    }

    /// <summary>
    /// The Result of Institution.usp_StaffAccess_Manage (script 828). Fixed by the procedure.
    /// </summary>
    public enum StaffAccessOutcome
    {
        /// <summary>The person is an Admin and has every access (-18).</summary>
        PersonIsAdmin = -18,

        /// <summary>The person cannot sign in yet (-17).</summary>
        NoLogin = -17,

        /// <summary>Only the Admin may give access (-1).</summary>
        AdminOnly = -1,

        /// <summary>No such staff row in the institution (0).</summary>
        NotFound = 0,

        /// <summary>Found or saved (1).</summary>
        Done = 1
    }

    /// <summary>
    /// Limits and layout of the Import Staff template (decision IN28, script 829). The headings are fixed: the upload is refused when one differs.
    /// </summary>
    public static class StaffImportLimits
    {
        /// <summary>The largest workbook accepted, in bytes (2 MB).</summary>
        public const int MaxFileBytes = 2 * 1024 * 1024;

        /// <summary>The most data rows one file may hold.</summary>
        public const int MaxDataRows = 1000;

        /// <summary>The most worksheet rows read (blank rows included).</summary>
        public const int MaxSheetRows = 5001;

        /// <summary>The most messages listed in the check answer.</summary>
        public const int MaxListedMessages = 200;

        /// <summary>The number of columns of the template.</summary>
        public const int ColumnCount = 7;

        /// <summary>The zero-based column of First Name.</summary>
        public const int FirstNameColumn = 0;

        /// <summary>The zero-based column of Last Name.</summary>
        public const int LastNameColumn = 1;

        /// <summary>The zero-based column of Email.</summary>
        public const int EmailColumn = 2;

        /// <summary>The zero-based column of Phone.</summary>
        public const int PhoneColumn = 3;

        /// <summary>The zero-based column of Role.</summary>
        public const int RoleColumn = 4;

        /// <summary>The zero-based column of Date From.</summary>
        public const int DateFromColumn = 5;

        /// <summary>The zero-based column of Can Sign In.</summary>
        public const int CanSignInColumn = 6;

        /// <summary>
        /// The most rows of one file with Can Sign In Yes: each is invited (an account and a mail) one by one after the commit, in the request, so the number is bounded.
        /// </summary>
        public const int MaxSignInRows = 50;

        /// <summary>The ImportedRows of the commit when a unique violation stopped it (nothing saved; script 829).</summary>
        public const int CommitConflict = -1;

        /// <summary>The file extension accepted.</summary>
        public const string FileExtension = ".xlsx";

        /// <summary>The media type of the template.</summary>
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The file name of the template.</summary>
        public const string TemplateFileName = "StaffTemplate.xlsx";

        /// <summary>The worksheet of the staff rows.</summary>
        public const string StaffSheetName = "Staff";

        /// <summary>The worksheet listing the active job roles.</summary>
        public const string JobRolesSheetName = "Job Role List";

        /// <summary>The worksheet of the instructions.</summary>
        public const string InstructionsSheetName = "Instructions";

        /// <summary>The date format of the Date From column.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The Excel number format of the date column.</summary>
        public const string DateNumberFormat = "yyyy-mm-dd";

        /// <summary>The first byte of a zip file (an .xlsx is a zip).</summary>
        public const byte ZipFirstByte = 0x50;

        /// <summary>The second byte of a zip file.</summary>
        public const byte ZipSecondByte = 0x4B;

        /// <summary>The Can Sign In value that switches it on.</summary>
        public const string Yes = "Yes";

        /// <summary>The Can Sign In value that leaves it off.</summary>
        public const string No = "No";

        /// <summary>The headings of the Staff worksheet, in order.</summary>
        public static readonly IReadOnlyList<string> Headings = ["First Name *", "Last Name *", "Email", "Phone", "Role *", "Date From *", "Can Sign In"];

        /// <summary>The column widths of the Staff worksheet.</summary>
        public static readonly IReadOnlyList<double> ColumnWidths = [24, 24, 34, 18, 30, 16, 14];

        /// <summary>The column widths of the Job Role List worksheet (role name, category).</summary>
        public static readonly IReadOnlyList<double> JobRolesColumnWidths = [40, 32];

        /// <summary>The column width of the Instructions worksheet.</summary>
        public static readonly IReadOnlyList<double> InstructionsColumnWidths = [140];

        /// <summary>The zero-based date columns of the Staff worksheet.</summary>
        public static readonly IReadOnlyList<int> DateColumns = [DateFromColumn];
    }

    /// <summary>
    /// The ResultCode of a finding of Institution.usp_StaffImport_Manage (script 829). Fixed by the procedure.
    /// </summary>
    public enum StaffImportCode
    {
        /// <summary>The Head role already has a current holder here, or an earlier row of the file gives it to another person (-22, script 928).</summary>
        HeadRoleTaken = -22,

        /// <summary>Can Sign In without an e-mail (-10).</summary>
        EmailMissing = -10,

        /// <summary>The person already holds that role here, or twice in the file (-7).</summary>
        Duplicate = -7,

        /// <summary>The Role is not an active job role of the institution (-4).</summary>
        RoleUnknown = -4,

        /// <summary>Can Sign In asked by a caller who is not the Admin (-1).</summary>
        AdminOnly = -1
    }
}
