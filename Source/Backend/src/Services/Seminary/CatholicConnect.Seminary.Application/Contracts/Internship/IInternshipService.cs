namespace CatholicConnect.Seminary.Application.Contracts.Internship
{
    /// <summary>
    /// Service contract of Internships (module 8; URD 7.8, 8.6): the lists, sites, placements and their steps. Every method answers ResultArgs with the API's message.
    /// </summary>
    public interface IInternshipService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Internships pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement and site forms and the rating lists.
        /// Request Flow: InternshipController.GetInternshipLookups() -> IInternshipService.GetLookupsAsync() -> IInternshipRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IInternshipRepository.GetLookupsAsync().
        /// Response Details: Success with an InternshipLookupsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetLookupsAsync();

        /// <summary>
        /// Returns one page of the internship sites.
        /// </summary>
        /// <remarks>
        /// Purpose: The sites list.
        /// Request Flow: InternshipController.GetSites() -> IInternshipService.GetSitesAsync() -> IInternshipRepository.GetSitesAsync().
        /// Validation Details: SiteQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IInternshipRepository.GetSitesAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSitesAsync(SiteQueryDTO query);

        /// <summary>
        /// Returns one page of the placements the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The placements list.
        /// Request Flow: InternshipController.GetPlacements() -> IInternshipService.GetPlacementsAsync() -> IInternshipRepository.GetPlacementsAsync().
        /// Validation Details: PlacementQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IInternshipRepository.GetPlacementsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPlacementsAsync(PlacementQueryDTO query);

        /// <summary>
        /// Returns one placement with its parts.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement page.
        /// Request Flow: InternshipController.GetPlacement() -> IInternshipService.GetPlacementAsync() -> IInternshipRepository.GetPlacementAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: -6 answers NotFound.
        /// Service Interaction: Calls IInternshipRepository.GetPlacementAsync().
        /// Response Details: Success with a PlacementDetailResult; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The placement.</param>
        /// <returns>ResultArgs containing the placement.</returns>
        Task<ResultArgs> GetPlacementAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a site.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Site (Administration group).
        /// Request Flow: InternshipController.AddSite() -> IInternshipService.AddSiteAsync() -> IInternshipRepository.SaveSiteAsync().
        /// Validation Details: SiteDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.SaveSiteAsync() with id 0.
        /// Response Details: Created "Saved Successfully."; Conflict; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The site.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddSiteAsync(SiteDTO input);

        /// <summary>
        /// Proposes a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Placement (Administration group).
        /// Request Flow: InternshipController.AddPlacement() -> IInternshipService.AddPlacementAsync() -> IInternshipRepository.SavePlacementAsync().
        /// Validation Details: PlacementDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.SavePlacementAsync() with id 0.
        /// Response Details: Created "Saved Successfully. Waiting For The Sponsor's Site Approval."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddPlacementAsync(PlacementDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a site.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Site (Administration group).
        /// Request Flow: InternshipController.UpdateSite() -> IInternshipService.UpdateSiteAsync() -> IInternshipRepository.SaveSiteAsync().
        /// Validation Details: UpdateSiteDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the update; the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.SaveSiteAsync() with the site id.
        /// Response Details: Success "Updated Successfully."; Conflict; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The site.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSiteAsync(UpdateSiteDTO input);

        /// <summary>
        /// Changes a proposed placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Placement (Administration group).
        /// Request Flow: InternshipController.UpdatePlacement() -> IInternshipService.UpdatePlacementAsync() -> IInternshipRepository.SavePlacementAsync().
        /// Validation Details: UpdatePlacementDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the update; the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.SavePlacementAsync() with the placement id.
        /// Response Details: Success "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdatePlacementAsync(UpdatePlacementDTO input);

        /// <summary>
        /// Records the sponsor's approval of the site.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Site Approval (Administration group).
        /// Request Flow: InternshipController.RecordSiteApproval() -> IInternshipService.RecordSiteApprovalAsync() -> IInternshipRepository.RecordSiteApprovalAsync().
        /// Validation Details: SiteApprovalDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the approval; the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.RecordSiteApprovalAsync().
        /// Response Details: Success "Site Approval Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The placement and the approval.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RecordSiteApprovalAsync(SiteApprovalDTO input);

        /// <summary>
        /// Starts a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Start Placement (Administration group).
        /// Request Flow: InternshipController.StartPlacement() -> IInternshipService.StartAsync() -> IInternshipRepository.StartAsync().
        /// Validation Details: PlacementRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the start; the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.StartAsync().
        /// Response Details: Success "Placement Started."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> StartAsync(PlacementRefDTO input);

        /// <summary>
        /// Confirms a week for the supervisor.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm Week (Administration group).
        /// Request Flow: InternshipController.ConfirmWeek() -> IInternshipService.ConfirmWeekAsync() -> IInternshipRepository.ConfirmWeekAsync().
        /// Validation Details: ConfirmWeekDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the confirmation; the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.ConfirmWeekAsync().
        /// Response Details: Success "Week Confirmed."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The placement and the weekly log.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ConfirmWeekAsync(ConfirmWeekDTO input);

        /// <summary>
        /// Records a supervisor evaluation received outside the portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Supervisor Evaluation (Administration group).
        /// Request Flow: InternshipController.RecordSupervisorEvaluation() -> IInternshipService.RecordSupervisorEvaluationAsync() -> IInternshipRepository.RecordSupervisorEvaluationAsync().
        /// Validation Details: SupervisorEvaluationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the record; the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.RecordSupervisorEvaluationAsync().
        /// Response Details: Success "Supervisor Evaluation Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The placement and the evaluation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RecordSupervisorEvaluationAsync(SupervisorEvaluationDTO input);

        /// <summary>
        /// Marks the final supervisor evaluation reviewed.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark Reviewed (Administration group).
        /// Request Flow: InternshipController.ReviewPlacement() -> IInternshipService.ReviewAsync() -> IInternshipRepository.ReviewAsync().
        /// Validation Details: PlacementReviewDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the review; the negative outcomes map through InternshipStatusMap.
        /// Service Interaction: Calls IInternshipRepository.ReviewAsync().
        /// Response Details: Success "Marked As Reviewed."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The placement, the comment and whether to attach.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReviewAsync(PlacementReviewDTO input);

        #endregion PUT Methods
    }
}
