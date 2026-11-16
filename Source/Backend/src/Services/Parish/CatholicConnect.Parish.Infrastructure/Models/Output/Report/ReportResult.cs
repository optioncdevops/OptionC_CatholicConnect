namespace CatholicConnect.Parish.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The letterhead of a printed or exported report (Parish.usp_Report_Header): the certificate header of the parish and the name of the caller.
    /// </summary>
    public class ReportHeaderResult: CertificateParishResult
    {
        /// <summary>Gets or sets the name of the signed-in user who printed or exported the report, or null.</summary>
        public string? PrintedBy { get; set; }
    }

    /// <summary>
    /// A report ready to print (decision P74): the letterhead, every row that matches the filters (at most ReportLimits.PrintRowsMax) and the time it was read.
    /// </summary>
    /// <typeparam name="TRow">The row result of the report.</typeparam>
    public class ReportPrintResult<TRow>
    {
        /// <summary>Gets or sets the letterhead with the logo.</summary>
        public ReportHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets the report title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the filter lines printed under the title (the same lines as the export).</summary>
        public List<string> FilterLines { get; set; } = [];

        /// <summary>Gets or sets the rows, in the order of the report.</summary>
        public List<TRow> Rows { get; set; } = [];

        /// <summary>Gets or sets the number of rows that match the filters.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets the time the report was read (UTC).</summary>
        public DateTime PrintedOn { get; set; }
    }

    /// <summary>
    /// The columns every member report shares (Parish.usp_Report_Member): the member, the family and the contact.
    /// </summary>
    public class MemberReportRowResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name as "Last, First Middle".</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the family identifier.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family code.</summary>
        public string FamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// A row of the registered member report (feature 74) and of the parish member report (feature 96).
    /// </summary>
    public class MemberListReportResult: MemberReportRowResult
    {
        /// <summary>Gets or sets the time the member was added (UTC).</summary>
        public DateTime RegisteredOn { get; set; }

        /// <summary>Gets or sets the city of the family.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the gender (0 male, 1 female).</summary>
        public byte Gender { get; set; }

        /// <summary>Gets or sets the marital status (1 single, 2 married), or null.</summary>
        public byte? MaritalStatus { get; set; }
    }

    /// <summary>
    /// A row of the member notes report (feature 77): the member and one dated note.
    /// </summary>
    public class MemberNoteReportResult: MemberReportRowResult
    {
        /// <summary>Gets or sets the note identifier.</summary>
        public int NoteId { get; set; }

        /// <summary>Gets or sets the date of the note.</summary>
        public DateTime NoteDate { get; set; }

        /// <summary>Gets or sets the title of the note, or null.</summary>
        public string? Title { get; set; }

        /// <summary>Gets or sets the text of the note.</summary>
        public string Notes { get; set; } = string.Empty;
    }

    /// <summary>
    /// A row of the member directory (Parish.usp_Report_Directory 1): one shape for every type; a column the type does not have is null (members: code, family,
    /// gender, marital status, date of birth; religious people and clergy: position; families: head, member count, home phone as Mobile).
    /// </summary>
    public class DirectoryEntryResult
    {
        /// <summary>Gets or sets the identifier of the member, person, clergy account or family.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member or family code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the name ("Last, First Middle" for a person, the family name for a family).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name of a member, or null.</summary>
        public string? FamilyName { get; set; }

        /// <summary>Gets or sets the name of the head of a family, or null.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets the gender of a member (0 male, 1 female), or null.</summary>
        public byte? Gender { get; set; }

        /// <summary>Gets or sets the marital status of a member (1 single, 2 married), or null.</summary>
        public byte? MaritalStatus { get; set; }

        /// <summary>Gets or sets the designation of a religious person or the role of a clergy member, or null.</summary>
        public string? Position { get; set; }

        /// <summary>Gets or sets the mobile number (the home phone of a family), or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the number of live members of a family, or null.</summary>
        public int? MemberCount { get; set; }

        /// <summary>Gets or sets the date the member, person or family was registered, or null.</summary>
        public DateTime? RegisteredOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the row is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// A family of the member directory with its members (Parish.usp_Report_Directory 2).
    /// </summary>
    public class DirectoryFamilyResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the family code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the head of the family, or null.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets the home phone.</summary>
        public string HomePhone { get; set; } = string.Empty;

        /// <summary>Gets or sets the family e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the registration date.</summary>
        public DateTime RegisteredOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the family is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the live members, the head first.</summary>
        public List<DirectoryFamilyMemberResult> Members { get; set; } = [];
    }

    /// <summary>
    /// A member of a family of the member directory.
    /// </summary>
    public class DirectoryFamilyMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name as "Last, First Middle".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the gender (0 male, 1 female).</summary>
        public byte Gender { get; set; }

        /// <summary>Gets or sets the relationship to the head of the family.</summary>
        public string Relationship { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is the head of the family.</summary>
        public bool IsHead { get; set; }
    }

    /// <summary>
    /// The lists of the family statistics filters (Parish.usp_Report_FamilyStatistics 1).
    /// </summary>
    public class FamilyStatisticsOptionsResult
    {
        /// <summary>Gets or sets the years, latest first.</summary>
        public List<int> Years { get; set; } = [];

        /// <summary>Gets or sets the churches: the parish itself first (its families without a mission parish), then its mission parishes.</summary>
        public List<LookupResult> Churches { get; set; } = [];
    }

    /// <summary>
    /// One month of the family statistics (Parish.usp_Report_FamilyStatistics 2).
    /// </summary>
    public class FamilyStatisticsMonthResult
    {
        /// <summary>Gets or sets the month number (1 January to 12 December).</summary>
        public int MonthNumber { get; set; }

        /// <summary>Gets or sets the number of families registered in the month.</summary>
        public int NewFamilies { get; set; }

        /// <summary>Gets or sets the number of families active at the end of the month.</summary>
        public int ActiveFamilies { get; set; }

        /// <summary>Gets or sets the number of families made inactive in the month (and still inactive).</summary>
        public int InactiveFamilies { get; set; }

        /// <summary>Gets or sets the number of families deleted in the month.</summary>
        public int DeletedFamilies { get; set; }

        /// <summary>Gets or sets the number of families transferred to another parish in the month.</summary>
        public int TransferredFamilies { get; set; }
    }

    /// <summary>
    /// The family statistics of a year: the church filter and one row per month that has started.
    /// </summary>
    public class FamilyStatisticsResult
    {
        /// <summary>Gets or sets the year.</summary>
        public int Year { get; set; }

        /// <summary>Gets or sets the name of the chosen church, or null for every family of the parish.</summary>
        public string? ChurchName { get; set; }

        /// <summary>Gets or sets the months, January first.</summary>
        public List<FamilyStatisticsMonthResult> Months { get; set; } = [];
    }

    /// <summary>
    /// A row of the ministry members report (Parish.usp_Report_Ministry 2).
    /// </summary>
    public class MinistryMemberReportResult
    {
        /// <summary>Gets or sets the ministry member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the ministry identifier.</summary>
        public int MinistryId { get; set; }

        /// <summary>Gets or sets the ministry name.</summary>
        public string MinistryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the person's name as "Last, First".</summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>Gets or sets the person type (Member, Pastor, Religious Men, Religious Women).</summary>
        public string PersonTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the management role.</summary>
        public string ManagementRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of joining.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the date of exit, or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the status (1 Active, 2 Inactive, 3 Exit).</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// A row of the parish ministries report (Parish.usp_Report_Ministry 3).
    /// </summary>
    public class MinistryReportResult
    {
        /// <summary>Gets or sets the ministry identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the ministry kind.</summary>
        public MinistryKind Kind { get; set; }

        /// <summary>Gets or sets the ministry name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the active directors as "Last, First" joined with "; ", or null.</summary>
        public string? DirectorNames { get; set; }

        /// <summary>Gets or sets the establishment date.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the ministry is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the number of active members.</summary>
        public int ActiveMemberCount { get; set; }
    }
}
