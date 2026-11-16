namespace CatholicConnect.Parish.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// Query of a report over a date range (birthdays, registered members, member notes): the paging, the search, the sort and the range. The parish is the
    /// token's. Bound from the query string of the Get, Print and Export actions; Print and Export ignore the paging and read every row up to their limit.
    /// </summary>
    public class ReportRangeQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the range (required by the birthday, registered member and note reports; optional in the parish member report).</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last day of the range (not before the first).</summary>
        public DateTime? ToDate { get; set; }
    }

    /// <summary>
    /// Query of the parish member report (feature 96): the added range, the date of birth range, the gender and the marital status, each optional (null = all).
    /// </summary>
    public class ParishMemberReportQueryDTO: ReportRangeQueryDTO
    {
        /// <summary>Gets or sets the first date of birth, or null.</summary>
        public DateTime? BirthFromDate { get; set; }

        /// <summary>Gets or sets the last date of birth, or null (not before the first).</summary>
        public DateTime? BirthToDate { get; set; }

        /// <summary>Gets or sets the gender (0 male, 1 female), or null for both.</summary>
        public byte? Gender { get; set; }

        /// <summary>Gets or sets the marital status (1 single, 2 married), or null for all.</summary>
        public byte? MaritalStatus { get; set; }
    }

    /// <summary>
    /// Query of the member directory (feature 76): the paging, the search, the sort and the directory type.
    /// </summary>
    public class DirectoryQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the directory type.</summary>
        public DirectoryType Type { get; set; } = DirectoryType.ActiveMembers;
    }

    /// <summary>
    /// Query of the family statistics (feature 73): the year and the church. Not paged: a year has at most twelve rows.
    /// </summary>
    public class FamilyStatisticsQueryDTO
    {
        /// <summary>Gets or sets the year (ReportLimits.YearMin to ReportLimits.YearMax).</summary>
        public int Year { get; set; }

        /// <summary>Gets or sets the church: null for every family of the parish, the parish's own id for its families without a mission parish, a mission
        /// parish id for its families.</summary>
        public int? ChurchId { get; set; }
    }

    /// <summary>
    /// Query of the ministry members report (feature 95, the legacy "Tags"): the paging, the search, the sort, the ministry kind and optionally one ministry.
    /// </summary>
    public class MinistryMemberReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the ministry kind.</summary>
        public MinistryKind Kind { get; set; } = MinistryKind.Association;

        /// <summary>Gets or sets the ministry, or null for every ministry of the kind.</summary>
        public int? MinistryId { get; set; }
    }

    /// <summary>
    /// Query of the parish ministries report (feature 97): the paging, the search, the sort and optionally one ministry kind.
    /// </summary>
    public class MinistryReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the ministry kind, or null for every kind.</summary>
        public MinistryKind? Kind { get; set; }
    }

    /// <summary>
    /// The types of the member directory (the six legacy directory pages, decision P77).
    /// </summary>
    public enum DirectoryType
    {
        /// <summary>The active members.</summary>
        ActiveMembers = 1,

        /// <summary>The inactive members.</summary>
        InactiveMembers = 2,

        /// <summary>The religious men of the parish (dbo.ReligiousPerson role 8).</summary>
        ReligiousMen = 3,

        /// <summary>The religious women of the parish (role 9).</summary>
        ReligiousWomen = 4,

        /// <summary>The clergy: the pastor and the associate and assistant pastors.</summary>
        Clergy = 5,

        /// <summary>The families with the count of their members.</summary>
        Families = 6
    }

    /// <summary>
    /// Query of the mailing labels (feature 71, decision P75): who gets a label and what it says. Not paged: the labels are printed on Avery 5160 sheets (at
    /// most ReportLimits.LabelRowsMax labels).
    /// </summary>
    public class MailingLabelQueryDTO
    {
        /// <summary>Gets or sets who gets a label.</summary>
        public MailingLabelTarget Target { get; set; } = MailingLabelTarget.Families;

        /// <summary>Gets or sets what a label says (a family format, 1, 4 or 5, only for the families and the members).</summary>
        public MailingLabelFormat Format { get; set; } = MailingLabelFormat.FamilyWithAddress;
    }

    /// <summary>
    /// Who gets a mailing label.
    /// </summary>
    public enum MailingLabelTarget
    {
        /// <summary>The live active families.</summary>
        Families = 1,

        /// <summary>The live, active, not archived members (a family format: their families).</summary>
        Members = 2,

        /// <summary>The live, not archived staff.</summary>
        Staff = 3,

        /// <summary>The pastor and the parish clergy.</summary>
        Clergy = 4,

        /// <summary>The religious men of the parish.</summary>
        ReligiousMen = 5,

        /// <summary>The religious women of the parish.</summary>
        ReligiousWomen = 6
    }

    /// <summary>
    /// What a mailing label says (the five legacy formats).
    /// </summary>
    public enum MailingLabelFormat
    {
        /// <summary>"To the {Family} Family" with the address.</summary>
        FamilyWithAddress = 1,

        /// <summary>"{First} {Last}" with the address.</summary>
        NameWithAddress = 2,

        /// <summary>"{First} {Last}" only.</summary>
        NameOnly = 3,

        /// <summary>"To the {Family} Family" only.</summary>
        FamilyOnly = 4,

        /// <summary>"{Family}" only.</summary>
        FamilyName = 5
    }
}
