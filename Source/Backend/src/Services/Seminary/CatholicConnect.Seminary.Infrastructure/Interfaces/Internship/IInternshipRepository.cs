namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Internship
{
    /// <summary>
    /// Data access of Internships (module 8; Seminary.usp_Internship_Manage, script 634): the lists, sites, placements and their steps. The seminary and the caller always come from
    /// UserContextData; who sees which placement and the Administration group are checked in SQL Server.
    /// </summary>
    public interface IInternshipRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the lists of the Internships pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement and site forms and the rating lists.
        /// Request Flow: InternshipService.GetLookupsAsync() -> IInternshipRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active sites, placement types and rating scale of the seminary; the seminarians only for the Administration group.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.One.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<InternshipLookupsResult> GetLookupsAsync();

        /// <summary>
        /// Reads one page of the internship sites.
        /// </summary>
        /// <remarks>
        /// Purpose: The sites list.
        /// Request Flow: InternshipService.GetSitesAsync() -> IInternshipRepository.GetSitesAsync() -> SQL Server.
        /// Validation Details: SiteQueryDTOValidator ran before the action.
        /// Business Logic: Paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Two.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<SiteResult>> GetSitesAsync(SiteQueryDTO query);

        /// <summary>
        /// Reads one page of the placements the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The placements list.
        /// Request Flow: InternshipService.GetPlacementsAsync() -> IInternshipRepository.GetPlacementsAsync() -> SQL Server.
        /// Validation Details: PlacementQueryDTOValidator ran before the action.
        /// Business Logic: An Admin sees every placement, a Formator his seminarians'; paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Three.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<PlacementListResult>> GetPlacementsAsync(PlacementQueryDTO query);

        /// <summary>
        /// Reads one placement with its weekly logs, supervisor evaluations and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement page.
        /// Request Flow: InternshipService.GetPlacementAsync() -> IInternshipRepository.GetPlacementAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result -6 when not found or not visible; the parts are read only when Result is 1.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Four.
        /// Response Details: The outcome and, when found, the placement and its parts.
        /// </remarks>
        /// <param name="id">The placement.</param>
        /// <returns>The outcome and the placement.</returns>
        Task<PlacementDetailResult> GetPlacementAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a site.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Site (Administration group).
        /// Request Flow: InternshipService.SaveSiteAsync() -> IInternshipRepository.SaveSiteAsync() -> SQL Server.
        /// Validation Details: SiteDTOValidator ran before the action.
        /// Business Logic: The name is unique in the seminary; the type, state, country and parish must exist.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Five (Id 0 adds, otherwise changes).
        /// Response Details: The site id, or -1, -6, -32.
        /// </remarks>
        /// <param name="input">The site.</param>
        /// <param name="id">The site to change, or 0 to add.</param>
        /// <returns>The site id, or a negative result code.</returns>
        Task<int> SaveSiteAsync(SiteDTO input, int id);

        /// <summary>
        /// Adds or changes a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Placement and Edit Placement (Administration group).
        /// Request Flow: InternshipService.SavePlacementAsync() -> IInternshipRepository.SavePlacementAsync() -> SQL Server.
        /// Validation Details: PlacementDTOValidator ran before the action.
        /// Business Logic: A new placement is Proposed; a change only while Proposed; a blank type or supervisor takes the site's.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Six (Id 0 adds, otherwise changes).
        /// Response Details: The placement id, or -6, -24, -32, -41.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <param name="id">The placement to change, or 0 to add.</param>
        /// <returns>The placement id, or a negative result code.</returns>
        Task<int> SavePlacementAsync(PlacementDTO input, int id);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Records the sponsor's approval of the site.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Site Approval (Administration group).
        /// Request Flow: InternshipService.RecordSiteApprovalAsync() -> IInternshipRepository.RecordSiteApprovalAsync() -> SQL Server.
        /// Validation Details: SiteApprovalDTOValidator ran before the action.
        /// Business Logic: Proposed becomes Sponsor Approved with who approved and when.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Seven.
        /// Response Details: 1, or -6, -24, -32.
        /// </remarks>
        /// <param name="input">The placement and the approval.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> RecordSiteApprovalAsync(SiteApprovalDTO input);

        /// <summary>
        /// Starts a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Start Placement (Administration group).
        /// Request Flow: InternshipService.StartAsync() -> IInternshipRepository.StartAsync() -> SQL Server.
        /// Validation Details: PlacementRefDTOValidator ran before the action.
        /// Business Logic: Sponsor Approved becomes Running; the two supervisor evaluations are created; the seminarian is notified.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Eight.
        /// Response Details: 1, or -6, -24, -32.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> StartAsync(PlacementRefDTO input);

        /// <summary>
        /// Confirms a week for the supervisor.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm Week (Administration group).
        /// Request Flow: InternshipService.ConfirmWeekAsync() -> IInternshipRepository.ConfirmWeekAsync() -> SQL Server.
        /// Validation Details: ConfirmWeekDTOValidator ran before the action.
        /// Business Logic: Only while Running or Final Submitted, and once per week.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Nine.
        /// Response Details: 1, or -6, -24, -32.
        /// </remarks>
        /// <param name="input">The placement and the weekly log.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> ConfirmWeekAsync(ConfirmWeekDTO input);

        /// <summary>
        /// Records a supervisor evaluation received outside the portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Supervisor Evaluation (Administration group).
        /// Request Flow: InternshipService.RecordSupervisorEvaluationAsync() -> IInternshipRepository.RecordSupervisorEvaluationAsync() -> SQL Server.
        /// Validation Details: SupervisorEvaluationDTOValidator ran before the action.
        /// Business Logic: Only while Running or Final Submitted and not reviewed; the items replace the earlier ones; the Final moves the placement to Final Submitted.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Ten.
        /// Response Details: 1, or -6, -24, -32.
        /// </remarks>
        /// <param name="input">The placement and the evaluation.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> RecordSupervisorEvaluationAsync(SupervisorEvaluationDTO input);

        /// <summary>
        /// Marks the final supervisor evaluation reviewed.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark Reviewed (Administration group).
        /// Request Flow: InternshipService.ReviewAsync() -> IInternshipRepository.ReviewAsync() -> SQL Server.
        /// Validation Details: PlacementReviewDTOValidator ran before the action.
        /// Business Logic: Final Submitted becomes Reviewed; the final evaluation can be attached to the seminarian's open annual evaluation.
        /// Repository Interaction: StoredProcedure.InternshipManage, ActionId DefaultNumber.Eleven.
        /// Response Details: 1, or -6, -24, -32, -40.
        /// </remarks>
        /// <param name="input">The placement, the comment and whether to attach.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> ReviewAsync(PlacementReviewDTO input);

        #endregion PUT Methods
    }
}
