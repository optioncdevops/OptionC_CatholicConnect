namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.InstitutionReport
{
    /// <summary>
    /// One row of the Institutions report (Institutions phase IN4, dbo.usp_InstitutionReport_Get action 1). Names and roles only: no staff contact data.
    /// </summary>
    public class InstitutionReportRowResult
    {
        /// <summary>Gets or sets the institution identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner's code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the institution type.</summary>
        public int InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the name of the type.</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner kind (1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic).</summary>
        public byte SponsorKind { get; set; }

        /// <summary>Gets or sets the name of the owner (the diocese, the parish or the congregation; "Independent Catholic" for kind 4).</summary>
        public string OwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese of the institution.</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the name of the diocese.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish the institution is located in, or null.</summary>
        public int? LocatedInParishId { get; set; }

        /// <summary>Gets or sets the name of the located-in parish, or null.</summary>
        public string? LocatedInParishName { get; set; }

        /// <summary>Gets or sets the name of the head (the current staff row whose job role has category Head; several: the earliest), or null.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets the job role of the head, or null.</summary>
        public string? HeadJobRole { get; set; }

        /// <summary>Gets or sets the number of current staff rows.</summary>
        public int StaffCount { get; set; }

        /// <summary>Gets or sets the number of current staff rows whose Institution portal login is active.</summary>
        public int SignInCount { get; set; }

        /// <summary>Gets or sets the date the institution was established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the date the institution closed, or null.</summary>
        public DateTime? ClosedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the institution is active (false: closed).</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in parish (or one of its missions) owns the institution; false on the other portals.</summary>
        public bool IsOwned { get; set; }

        /// <summary>Gets or sets a value indicating whether the institution is located in the signed-in parish (or one of its missions); false on the other portals.</summary>
        public bool IsLocatedIn { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in parish (or one of its missions) supports the institution; false on the other portals.</summary>
        public bool IsSupported { get; set; }
    }

    /// <summary>
    /// The counts of the Institutions card of a dashboard (dbo.usp_InstitutionReport_Get action 2, first result): the whole scope of the caller, no filter.
    /// </summary>
    public class InstitutionReportCountsResult
    {
        /// <summary>Gets or sets the number of live institutions.</summary>
        public int Total { get; set; }

        /// <summary>Gets or sets the number of active institutions.</summary>
        public int Active { get; set; }

        /// <summary>Gets or sets the number of closed institutions.</summary>
        public int Closed { get; set; }

        /// <summary>Gets or sets the number owned by a diocese (kind 1).</summary>
        public int DioceseOwned { get; set; }

        /// <summary>Gets or sets the number owned by a parish (kind 2).</summary>
        public int ParishOwned { get; set; }

        /// <summary>Gets or sets the number owned by a congregation (kind 3).</summary>
        public int CongregationOwned { get; set; }

        /// <summary>Gets or sets the number of Independent Catholic institutions (kind 4).</summary>
        public int IndependentOwned { get; set; }

        /// <summary>Gets or sets the number the signed-in parish owns (Parish portal; 0 elsewhere).</summary>
        public int Owned { get; set; }

        /// <summary>Gets or sets the number located in the signed-in parish (Parish portal; 0 elsewhere).</summary>
        public int LocatedIn { get; set; }

        /// <summary>Gets or sets the number the signed-in parish supports (Parish portal; 0 elsewhere).</summary>
        public int Supported { get; set; }
    }

    /// <summary>
    /// One type of the Institutions card (dbo.usp_InstitutionReport_Get action 2, second result): one of the types with the most institutions, or the "Other" row.
    /// </summary>
    public class InstitutionReportTypeCountResult
    {
        /// <summary>Gets or sets the type, or null for the "Other" row.</summary>
        public int? InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the name of the type ("Other" for the rest).</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of institutions of the type.</summary>
        public int InstitutionCount { get; set; }
    }

    /// <summary>
    /// The Institutions card of a dashboard: the counts and the types.
    /// </summary>
    public class InstitutionReportSummaryResult: InstitutionReportCountsResult
    {
        /// <summary>Gets or sets the types with the most institutions, then "Other".</summary>
        public List<InstitutionReportTypeCountResult> Types { get; set; } = [];
    }

    /// <summary>
    /// The filter lists of the Institutions report: the active types and the parishes the caller may filter on (the lists of dbo.usp_Institution_Manage action 6, the same scope).
    /// </summary>
    public class InstitutionReportOptionsResult
    {
        /// <summary>Gets or sets the active institution types.</summary>
        public List<InstitutionLookupResult> Types { get; set; } = [];

        /// <summary>Gets or sets the live parishes of the caller's diocese (the dioceses of the active presences on the Congregation portal).</summary>
        public List<InstitutionParishOptionResult> Parishes { get; set; } = [];
    }
}
