namespace CatholicConnect.Parish.Application.Services.FamilyHead
{
    /// <summary>
    /// Business-logic implementation of IFamilyHeadService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Change Head Of Family dialog, the head history and the Head Of Family Report, maps the typed procedure outcomes
    ///   to catalog messages and explicit status codes, and logs failures; the parish and the user who makes a change are the signed-in user's.
    /// </summary>
    public class FamilyHeadService(IFamilyHeadRepository repository, UserContextData userContext, ILogger<FamilyHeadService> logger): IFamilyHeadService
    {
        #region GET Methods

        /// <summary>
        /// Returns the members of a family of the parish who may become its head.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the New Head Of Family select of the Change Head Of Family dialog.
        /// Request Flow: FamilyHeadController.GetFamilyHeadCandidates() -> FamilyHeadService.GetCandidatesAsync() -> IFamilyHeadRepository.GetCandidatesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded list returned whole; a family of another parish has no rows, so an empty list is a success.
        /// Repository Interaction: Calls IFamilyHeadRepository.GetCandidatesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the members; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>ResultArgs containing the eligible members.</returns>
        public async Task<ResultArgs> GetCandidatesAsync(int familyId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetCandidatesAsync(familyId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyHeadCandidatesFailed, familyId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the head changes of a family of the parish, latest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Head Of Family History section of the Family History page.
        /// Request Flow: FamilyHeadController.GetFamilyHeadHistory() -> FamilyHeadService.GetHistoryAsync() -> IFamilyHeadRepository.GetHistoryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A family of another parish has no rows; an empty history is a success.
        /// Repository Interaction: Calls IFamilyHeadRepository.GetHistoryAsync().
        /// Response Details: Success with "Data retrieved successfully." and the head changes; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>ResultArgs containing the head changes.</returns>
        public async Task<ResultArgs> GetHistoryAsync(int familyId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetHistoryAsync(familyId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyHeadHistoryFailed, familyId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the families of the parish whose head is not valid.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Head Of Family Report, the data correction report of the families without a valid head.
        /// Request Flow: FamilyHeadController.GetFamilyHeadIssues() -> FamilyHeadService.GetIssuesAsync() -> IFamilyHeadRepository.GetIssuesAsync().
        /// Validation Details: FamilyHeadIssueQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Read only; nothing is assigned automatically. The paging, search and sort values are passed on as validated.
        /// Repository Interaction: Calls IFamilyHeadRepository.GetIssuesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and issue filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetIssuesAsync(FamilyHeadIssueQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetIssuesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyHeadIssuesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Makes an eligible member the head of a family of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Head Of Family dialog.
        /// Request Flow: FamilyHeadController.ChangeFamilyHead() -> FamilyHeadService.ChangeHeadAsync() -> IFamilyHeadRepository.ChangeHeadAsync().
        /// Validation Details: FamilyHeadChangeDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right
        /// the parish gave the role on Families.
        /// Business Logic: Maps the procedure outcome (Success "Updated successfully.", NotFound, UnprocessableEntity when the member is not eligible or is already
        /// the head); the eligibility rule is checked by the procedure under a lock of the family row, so it is authoritative whatever the browser sent.
        /// Repository Interaction: Calls IFamilyHeadRepository.ChangeHeadAsync().
        /// Response Details: Success; UnAuthorized; Forbidden (role 10); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The family, the new head, the effective date and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangeHeadAsync(FamilyHeadChangeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    // A parishioner never changes a head, not even with a right a parish granted on Families (request section 10; security review 2026-12-07).
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var changed = await repository.ChangeHeadAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyHeadChangeStatus)changed.Result switch
                    {
                        FamilyHeadChangeStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyHeadChangeStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyHeadChangeStatus.NotEligible => (ErrorCodes.UnprocessableEntity, ParishMessages.HeadNotEligible),
                        FamilyHeadChangeStatus.AlreadyHead => (ErrorCodes.UnprocessableEntity, ParishMessages.HeadAlreadySet),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeFamilyHeadFailed, input.FamilyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
