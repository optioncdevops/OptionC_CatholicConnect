namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The key every row of a report shows.
    /// </summary>
    public class ReportIdResult
    {
        /// <summary>
        /// Gets or sets the identifier of the row (the parish, institute, account, posting, ...).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// A report row with a name.
    /// </summary>
    public class ReportNamedResult: ReportIdResult
    {
        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A report row with a code and a name.
    /// </summary>
    public class ReportCodedResult: ReportNamedResult
    {
        /// <summary>
        /// Gets or sets the code.
        /// </summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// A parish of the directory (Diocese.usp_Report_Manage ActionId 1).
    /// </summary>
    public class DirectoryParishResult: ReportCodedResult
    {
        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state name, or null when the parish has no state.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the phone (the mobile number of the parish).
        /// </summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address of the parish.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicariate name, or null when the parish has none.
        /// </summary>
        public string? VicariateName { get; set; }

        /// <summary>
        /// Gets or sets the pastor and the associate and assistant pastors of the parish as one text, "Name (Role); Name (Role)", or null when it has none.
        /// </summary>
        public string? Pastors { get; set; }
    }

    /// <summary>
    /// A mission parish of the directory (Diocese.usp_Report_Manage ActionId 2).
    /// </summary>
    public class DirectoryMissionParishResult: ReportCodedResult
    {
        /// <summary>
        /// Gets or sets the name of the main parish the mission parish belongs to.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;
    }

    /// <summary>
    /// A ministry body of the directory with its active member count: the base of the association and community rows.
    /// </summary>
    public class DirectoryMinistryResult: ReportNamedResult
    {
        /// <summary>
        /// Gets or sets the number of active members.
        /// </summary>
        public int MemberCount { get; set; }
    }

    /// <summary>
    /// An association of the directory (Diocese.usp_Report_Manage ActionId 3).
    /// </summary>
    public class DirectoryAssociationResult: DirectoryMinistryResult
    {
        /// <summary>
        /// Gets or sets the office-bearers (Director, President, Vice President, Secretary, Treasurer) of the active members as "Role: Name, Name; Role: Name", or null when there are none.
        /// </summary>
        public string? OfficeBearers { get; set; }
    }

    /// <summary>
    /// A community of the directory (Diocese.usp_Report_Manage ActionId 4).
    /// </summary>
    public class DirectoryCommunityResult: DirectoryMinistryResult
    {
        /// <summary>
        /// Gets or sets the active president(s), names joined with ", ", or null when there is none.
        /// </summary>
        public string? President { get; set; }
    }

    /// <summary>
    /// An institute of the institutes report (Diocese.usp_Report_Manage ActionId 5).
    /// </summary>
    public class InstituteReportResult: ReportCodedResult
    {
        /// <summary>
        /// Gets or sets who manages the institute: "Religious Men" or "Religious Women".
        /// </summary>
        public string ManageByName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the institute is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the number of live pastors who belong to the institute.
        /// </summary>
        public int MemberCount { get; set; }
    }

    /// <summary>
    /// A member of an institute (Diocese.usp_Report_Manage ActionId 6): a pastor who belongs to one.
    /// </summary>
    public class InstituteMemberReportResult: ReportNamedResult
    {
        /// <summary>
        /// Gets or sets the role of the member.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the institute.
        /// </summary>
        public string InstituteName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish the member serves as "Name, City", or null.
        /// </summary>
        public string? ParishName { get; set; }

        /// <summary>
        /// Gets or sets the mobile number, or null.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail (the login e-mail when there is none), or null.
        /// </summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// An institution of a parish (Diocese.usp_Report_Manage ActionId 7).
    /// </summary>
    public class InstitutionReportResult: ReportCodedResult
    {
        /// <summary>
        /// Gets or sets the parish the institution belongs to as "Name, City".
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the city of the institution.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the parish manages the institution.
        /// </summary>
        public bool IsManagedByParish { get; set; }

        /// <summary>
        /// Gets or sets the mobile number, or null.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the number of active members.
        /// </summary>
        public int MemberCount { get; set; }
    }

    /// <summary>
    /// A posting of a pastor (Diocese.usp_Report_Manage ActionId 8).
    /// </summary>
    public class PastorTransferReportResult: ReportIdResult
    {
        /// <summary>
        /// Gets or sets the name of the pastor.
        /// </summary>
        public string PastorName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role of the posting.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish of the posting as "Name, City".
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first day of the posting.
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day of the posting, or null for the current posting.
        /// </summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// A parish of the Parish filter of the pastor transfer report (Diocese.usp_Report_Manage ActionId 9): the id and "Name, City".
    /// </summary>
    public class ReportParishOptionResult: ReportNamedResult
    {
    }
}
