namespace CatholicConnect.Seminary.Application.Services.Internship
{
    /// <summary>
    /// Business-logic implementation of IInternshipService for the Seminary microservice (Internships).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, maps the procedure outcomes to catalog messages with explicit status codes (InternshipStatusMap) and logs failures.
    /// </summary>
    public class InternshipService(IInternshipRepository repository, UserContextData userContext, ILogger<InternshipService> logger): IInternshipService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Internships pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement and site forms and the rating lists.
        /// Request Flow: InternshipController.GetInternshipLookups() -> InternshipService.GetLookupsAsync() -> IInternshipRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IInternshipRepository.GetLookupsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an InternshipLookupsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetLookupsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetLookupsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(GetLookupsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the internship sites.
        /// </summary>
        /// <remarks>
        /// Purpose: The sites list.
        /// Request Flow: InternshipController.GetSites() -> InternshipService.GetSitesAsync() -> IInternshipRepository.GetSitesAsync().
        /// Validation Details: SiteQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IInternshipRepository.GetSitesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSitesAsync(SiteQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetSitesAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(GetSitesAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the placements the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The placements list.
        /// Request Flow: InternshipController.GetPlacements() -> InternshipService.GetPlacementsAsync() -> IInternshipRepository.GetPlacementsAsync().
        /// Validation Details: PlacementQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given; who sees which placement is decided in SQL Server.
        /// Repository Interaction: Calls IInternshipRepository.GetPlacementsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPlacementsAsync(PlacementQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetPlacementsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(GetPlacementsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one placement with its parts.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement page.
        /// Request Flow: InternshipController.GetPlacement() -> InternshipService.GetPlacementAsync() -> IInternshipRepository.GetPlacementAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Result 1 with a placement answers it; anything else NotFound.
        /// Repository Interaction: Calls IInternshipRepository.GetPlacementAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PlacementDetailResult; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The placement.</param>
        /// <returns>ResultArgs containing the placement.</returns>
        public async Task<ResultArgs> GetPlacementAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var detail = await repository.GetPlacementAsync(id);
                if (detail.Result == InternshipLimits.ResultFound && detail.Placement is not null)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
                else
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(GetPlacementAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a site.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Site (Administration group, checked by FeatureAccessFilter and again in SQL Server).
        /// Request Flow: InternshipController.AddSite() -> InternshipService.AddSiteAsync() -> IInternshipRepository.SaveSiteAsync().
        /// Validation Details: SiteDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); -1, -6 and -32 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.SaveSiteAsync() with id 0.
        /// Response Details: Created with "Saved Successfully."; Conflict; Forbidden; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The site.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddSiteAsync(SiteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SaveSiteAsync(input, (int)DefaultNumber.Zero);
                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(outcome, ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(AddSiteAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Proposes a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Placement (Administration group).
        /// Request Flow: InternshipController.AddPlacement() -> InternshipService.AddPlacementAsync() -> IInternshipRepository.SavePlacementAsync().
        /// Validation Details: PlacementDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); -6, -32 and -41 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.SavePlacementAsync() with id 0.
        /// Response Details: Created with "Saved Successfully. Waiting For The Sponsor's Site Approval."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddPlacementAsync(PlacementDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SavePlacementAsync(input, (int)DefaultNumber.Zero);
                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(outcome, ErrorCodes.Created, SeminaryMessages.PlacementProposed);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(AddPlacementAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a site.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Site (Administration group).
        /// Request Flow: InternshipController.UpdateSite() -> InternshipService.UpdateSiteAsync() -> IInternshipRepository.SaveSiteAsync().
        /// Validation Details: UpdateSiteDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the update; -1, -6 and -32 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.SaveSiteAsync() with the site id.
        /// Response Details: Success with "Updated Successfully."; Conflict; Forbidden; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The site.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSiteAsync(UpdateSiteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(await repository.SaveSiteAsync(input, input.Id), ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(UpdateSiteAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes a proposed placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Placement (Administration group).
        /// Request Flow: InternshipController.UpdatePlacement() -> InternshipService.UpdatePlacementAsync() -> IInternshipRepository.SavePlacementAsync().
        /// Validation Details: UpdatePlacementDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the update; -6, -24, -32 and -41 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.SavePlacementAsync() with the placement id.
        /// Response Details: Success with "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdatePlacementAsync(UpdatePlacementDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(await repository.SavePlacementAsync(input, input.Id), ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(UpdatePlacementAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the sponsor's approval of the site.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Site Approval (Administration group).
        /// Request Flow: InternshipController.RecordSiteApproval() -> InternshipService.RecordSiteApprovalAsync() -> IInternshipRepository.RecordSiteApprovalAsync().
        /// Validation Details: SiteApprovalDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the approval; -6, -24 and -32 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.RecordSiteApprovalAsync().
        /// Response Details: Success with "Site Approval Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The placement and the approval.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RecordSiteApprovalAsync(SiteApprovalDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(await repository.RecordSiteApprovalAsync(input), ErrorCodes.Success, SeminaryMessages.SiteApprovalRecorded);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(RecordSiteApprovalAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Starts a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Start Placement (Administration group).
        /// Request Flow: InternshipController.StartPlacement() -> InternshipService.StartAsync() -> IInternshipRepository.StartAsync().
        /// Validation Details: PlacementRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the start (the seminarian is notified); -6, -24 and -32 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.StartAsync().
        /// Response Details: Success with "Placement Started."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> StartAsync(PlacementRefDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(await repository.StartAsync(input), ErrorCodes.Success, SeminaryMessages.PlacementStarted);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(StartAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Confirms a week for the supervisor.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm Week (Administration group).
        /// Request Flow: InternshipController.ConfirmWeek() -> InternshipService.ConfirmWeekAsync() -> IInternshipRepository.ConfirmWeekAsync().
        /// Validation Details: ConfirmWeekDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the confirmation; -6, -24 and -32 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.ConfirmWeekAsync().
        /// Response Details: Success with "Week Confirmed."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The placement and the weekly log.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ConfirmWeekAsync(ConfirmWeekDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(await repository.ConfirmWeekAsync(input), ErrorCodes.Success, SeminaryMessages.WeekConfirmed);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(ConfirmWeekAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records a supervisor evaluation received outside the portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Supervisor Evaluation (Administration group).
        /// Request Flow: InternshipController.RecordSupervisorEvaluation() -> InternshipService.RecordSupervisorEvaluationAsync() -> IInternshipRepository.RecordSupervisorEvaluationAsync().
        /// Validation Details: SupervisorEvaluationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the record; -6, -24 and -32 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.RecordSupervisorEvaluationAsync().
        /// Response Details: Success with "Supervisor Evaluation Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The placement and the evaluation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RecordSupervisorEvaluationAsync(SupervisorEvaluationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(await repository.RecordSupervisorEvaluationAsync(input), ErrorCodes.Success, SeminaryMessages.SupervisorEvaluationRecorded);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(RecordSupervisorEvaluationAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks the final supervisor evaluation reviewed.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark Reviewed (Administration group).
        /// Request Flow: InternshipController.ReviewPlacement() -> InternshipService.ReviewAsync() -> IInternshipRepository.ReviewAsync().
        /// Validation Details: PlacementReviewDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the review; -6, -24, -32 and -40 are refusals.
        /// Repository Interaction: Calls IInternshipRepository.ReviewAsync().
        /// Response Details: Success with "Marked As Reviewed."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The placement, the comment and whether to attach.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReviewAsync(PlacementReviewDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = InternshipStatusMap.Describe(await repository.ReviewAsync(input), ErrorCodes.Success, SeminaryMessages.PlacementReviewed);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.InternshipsFailed, nameof(ReviewAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
