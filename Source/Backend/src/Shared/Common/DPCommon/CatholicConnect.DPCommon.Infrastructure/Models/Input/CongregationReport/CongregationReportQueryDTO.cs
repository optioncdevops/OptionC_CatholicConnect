namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationReport
{
    /// <summary>
    /// The query every congregation report shares (dbo.usp_CongregationReport_Get): paging, search, sort and the two optional narrowing filters. The scope (the diocese of a staff token,
    /// or the congregation, province and house of a Congregation token) comes from the token, never from the query.
    /// </summary>
    public class CongregationReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the congregation type filter of the Diocese report (1 Men, 2 Women), or null for both. The portal refuses it (its congregation is fixed).</summary>
        public byte? CongregationType { get; set; }

        /// <summary>Gets or sets one presence to report on (one congregation in the Diocese report, one diocese in the portal), or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }
    }

    /// <summary>
    /// The query of the summary report (CongregationReport/GetSummary, PortalReport/GetSummary): the shared filters and the presence status. Sort: congregation (default),
    /// abbreviation, type, diocese, province, status, houses, members, awayNow.
    /// </summary>
    public class CongregationSummaryQueryDTO: CongregationReportQueryDTO
    {
        /// <summary>Gets or sets the presence status filter (1 Present, 2 Withdrawn), or null for both.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The query of the away members report (GetAwayMembers): the shared filters, the status and the abroad flag. Sort: member (default), congregation, diocese, purpose, country,
    /// city, startDate, expectedReturnDate, status.
    /// </summary>
    public class CongregationAwayQueryDTO: CongregationReportQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 Away Now: away and overdue, the default; 2 Overdue only), or null for Away Now.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the abroad filter (true abroad, false in the diocese's country), or null for both.</summary>
        public bool? IsAbroad { get; set; }
    }

    /// <summary>
    /// The query of the assignments ending report (GetAssignmentsEnding): the shared filters, the status and the window. Sort: expectedEndDate (default), member, congregation,
    /// diocese, kind, place, role, startDate, status.
    /// </summary>
    public class CongregationAssignmentEndingQueryDTO: CongregationReportQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 Ending Soon, 2 Overdue), or null for both.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the window in days from today (1 to 365); the overdue assignments are always inside it.</summary>
        public int Days { get; set; } = CongregationReportLimits.DefaultDays;
    }

    /// <summary>
    /// The query of the houses and works reports of the Diocese (CongregationReport/GetHouses, GetWorks): the shared filters and the active flag. Sort: congregation (default), name,
    /// type, parish, city, establishedOn (houses) or startedOn (works), active.
    /// </summary>
    public class CongregationPlaceQueryDTO: CongregationReportQueryDTO
    {
        /// <summary>Gets or sets the active filter, or null for active and inactive rows.</summary>
        public bool? IsActive { get; set; }
    }
}
