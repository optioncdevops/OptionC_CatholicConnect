namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationReport
{
    /// <summary>
    /// The congregation columns every row of a congregation report carries (dbo.usp_CongregationReport_Get): the presence and its congregation, diocese and province.
    /// </summary>
    public class CongregationReportBaseResult
    {
        /// <summary>Gets or sets the presence (the congregation in one diocese).</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the congregation (master).</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the name of the congregation.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation of the congregation, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the congregation type (1 Men, 2 Women).</summary>
        public int CongregationType { get; set; }

        /// <summary>Gets or sets the name of the diocese of the presence.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the province of the presence, or null.</summary>
        public string? ProvinceName { get; set; }
    }

    /// <summary>
    /// One row of the summary report (ActionId 1): the counts of one presence. A Local Superior's row counts the house and its current residents only.
    /// </summary>
    public class CongregationSummaryResult: CongregationReportBaseResult
    {
        /// <summary>Gets or sets the status of the presence (1 Present, 2 Withdrawn).</summary>
        public int PresenceStatus { get; set; }

        /// <summary>Gets or sets the number of active houses.</summary>
        public int HouseCount { get; set; }

        /// <summary>Gets or sets the number of members with status 1 to 5 (Active, In Formation, Retired, Infirm, Exclaustrated).</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the number of members with status 1 Active.</summary>
        public int StatusActiveCount { get; set; }

        /// <summary>Gets or sets the number of members with status 2 In Formation.</summary>
        public int StatusInFormationCount { get; set; }

        /// <summary>Gets or sets the number of members with status 3 Retired.</summary>
        public int StatusRetiredCount { get; set; }

        /// <summary>Gets or sets the number of members with status 4 Infirm.</summary>
        public int StatusInfirmCount { get; set; }

        /// <summary>Gets or sets the number of members with status 5 Exclaustrated.</summary>
        public int StatusExclaustratedCount { get; set; }

        /// <summary>Gets or sets the number of members with status 6 Left The Congregation.</summary>
        public int StatusLeftCount { get; set; }

        /// <summary>Gets or sets the number of members with status 7 Deceased.</summary>
        public int StatusDeceasedCount { get; set; }

        /// <summary>Gets or sets the number of members in formation by the RC3 rule (status In Formation, or Active and neither perpetually professed nor ordained).</summary>
        public int InFormationCount { get; set; }

        /// <summary>Gets or sets the number of members away now (an absence started on or before today and not returned).</summary>
        public int AwayNowCount { get; set; }

        /// <summary>Gets or sets the number of members away past their expected return date.</summary>
        public int OverdueCount { get; set; }

        /// <summary>Gets or sets the number of active works (0 for a Local Superior).</summary>
        public int WorkCount { get; set; }

        /// <summary>Gets or sets the number of open parish links (0 for a Local Superior).</summary>
        public int ParishCount { get; set; }
    }

    /// <summary>
    /// The congregation columns and the identifier of one listed row (an absence, an assignment, a house or a work).
    /// </summary>
    public class CongregationReportRowResult: CongregationReportBaseResult
    {
        /// <summary>Gets or sets the identifier of the row (absence, assignment, house or work).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The member columns of a row of the away members and assignments ending reports.
    /// </summary>
    public class CongregationReportMemberResult: CongregationReportRowResult
    {
        /// <summary>Gets or sets the membership (dbo.CongregationMember).</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the first name of the member.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name of the member.</summary>
        public string LastName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the away members report (ActionId 2): an open absence started on or before today.
    /// </summary>
    public class CongregationAwayMemberResult: CongregationReportMemberResult
    {
        /// <summary>Gets or sets the purpose of the absence.</summary>
        public string AbsencePurposeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the country of the absence.</summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the host institution, or null.</summary>
        public string? HostInstitution { get; set; }

        /// <summary>Gets or sets the contact phone during the absence, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the contact e-mail during the absence, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the expected return date, or null (open-ended).</summary>
        public DateTime? ExpectedReturnDate { get; set; }

        /// <summary>Gets or sets the days past the expected return date, or null when not overdue.</summary>
        public int? DaysOverdue { get; set; }

        /// <summary>Gets or sets whether the country differs from the country of the presence's diocese.</summary>
        public bool IsAbroad { get; set; }

        /// <summary>Gets or sets the absence status (2 Away, 3 Overdue).</summary>
        public int AbsenceStatus { get; set; }
    }

    /// <summary>
    /// One row of the assignments ending report (ActionId 3): an open temporary assignment ending within the window or overdue.
    /// </summary>
    public class CongregationAssignmentEndingResult: CongregationReportMemberResult
    {
        /// <summary>Gets or sets the assignment kind (1 Residence, 2 Institution, 4 Parish Ministry, 5 Diocesan Institution Or Office, 6 Other / External; 3 Parish Institution is retired).</summary>
        public int AssignmentKind { get; set; }

        /// <summary>Gets or sets the place (house, work, institution, parish or place name), or null.</summary>
        public string? TargetName { get; set; }

        /// <summary>Gets or sets the role.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the expected end date.</summary>
        public DateTime ExpectedEndDate { get; set; }

        /// <summary>Gets or sets the days from today to the expected end (negative when overdue).</summary>
        public int DaysLeft { get; set; }

        /// <summary>Gets or sets the assignment status (2 Ending Soon, 3 Overdue).</summary>
        public int AssignmentStatus { get; set; }
    }

    /// <summary>
    /// One row of the houses report (ActionId 4).
    /// </summary>
    public class CongregationHouseReportResult: CongregationReportRowResult
    {
        /// <summary>Gets or sets the name of the house.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the house type.</summary>
        public string HouseTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish the house lies in, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the Local Superior (the latest open Residence with role Local Superior), or null.</summary>
        public string? LocalSuperiorName { get; set; }

        /// <summary>Gets or sets the number of current residents.</summary>
        public int ResidentCount { get; set; }

        /// <summary>Gets or sets the date the house was established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets whether the house is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One row of the works report (ActionId 5): a kind 3 institution of the register owned by the presence (dbo.Institution, script 652).
    /// </summary>
    public class CongregationWorkReportResult: CongregationReportRowResult
    {
        /// <summary>Gets or sets the name of the work.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the work type (the institution type, dbo.InstitutionType.Name).</summary>
        public string WorkTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish the work is located in, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the head of the work (the latest current institution assignment whose job role has the category Head), or null.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets the date the work started (the institution's EstablishedOn), or null.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets whether the work is active.</summary>
        public bool IsActive { get; set; }
    }
}
