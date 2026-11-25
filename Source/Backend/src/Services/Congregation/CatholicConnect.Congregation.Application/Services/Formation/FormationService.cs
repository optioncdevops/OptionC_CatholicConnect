namespace CatholicConnect.Congregation.Application.Services.Formation
{
    /// <summary>
    /// Business-logic implementation of IFormationService for the Congregation microservice (Congregation portal, RC7): the members in formation and the formation rows the
    /// portal writes itself.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the formation; the scope is the token's; a Local Superior reaches the current residents of the house.
    /// </summary>
    public class FormationService(IFormationRepository repository, UserContextData userContext, ILogger<FormationService> logger): IFormationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in formation in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation page of the portal.
        /// Request Flow: FormationController.GetFormation() -> FormationService.GetFormationListAsync() -> IFormationRepository.GetListAsync().
        /// Validation Details: FormationQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The in-formation rule of RC3 (the procedure).
        /// Repository Interaction: Calls IFormationRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetFormationListAsync(FormationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalListFailed, nameof(GetFormationListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the formation rows of a member in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation tab of the Member Details page.
        /// Request Flow: FormationController.GetMemberFormation() -> FormationService.GetMemberFormationAsync() -> IFormationRepository.GetMemberHistoryAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A member outside the scope answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IFormationRepository.GetMemberHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member and its rows.</returns>
        public async Task<ResultArgs> GetMemberFormationAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var found = await repository.GetMemberHistoryAsync(id);
                    result.StatusCode = found is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = found is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = found;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalItemFailed, nameof(GetMemberFormationAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active formation stages of the congregation's type.
        /// </summary>
        /// <remarks>
        /// Purpose: The stage select and filter.
        /// Request Flow: FormationController.GetFormationStageOptions() -> FormationService.GetStageOptionsAsync() -> IFormationRepository.GetStageOptionsAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: Men's or women's stages by the token's congregation.
        /// Repository Interaction: Calls IFormationRepository.GetStageOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the stages.</returns>
        public async Task<ResultArgs> GetStageOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetStageOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalListFailed, nameof(GetStageOptionsAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a formation row of a member in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The formation dialog of the Member Details page.
        /// Request Flow: FormationController.SaveMemberFormation() -> FormationService.SaveMemberFormationAsync() -> IFormationRepository.SaveRowAsync().
        /// Validation Details: FormationRowDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A pastor's formation is read only; the stage must be of the congregation's type; a new row is Created, a changed row Updated.
        /// Repository Interaction: Calls IFormationRepository.SaveRowAsync().
        /// Response Details: Created with "Saved Successfully." or Success with "Updated Successfully." and the row id; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member, the row (null for a new one) and its fields.</param>
        /// <returns>ResultArgs with the row id.</returns>
        public async Task<ResultArgs> SaveMemberFormationAsync(FormationRowDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.SaveRowAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (input.Id.HasValue ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.Created, ErrorMessages.SavedSuccessfully)) : MapRefusal((FormationOutcome)saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(SaveMemberFormationAsync), input.MemberId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a formation row of a member in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the formation rows.
        /// Request Flow: FormationController.DeleteMemberFormation() -> FormationService.DeleteMemberFormationAsync() -> IFormationRepository.DeleteRowAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A row of a member outside the scope answers NotFound.
        /// Repository Interaction: Calls IFormationRepository.DeleteRowAsync().
        /// Response Details: Success with "Deleted Successfully."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The formation row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMemberFormationAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (FormationOutcome)await repository.DeleteRowAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == FormationOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(DeleteMemberFormationAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refusal of a formation row write (FormationOutcome) to the status code and the catalog message the portal shows.
        /// </summary>
        /// <param name="outcome">The outcome of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(FormationOutcome outcome)
        {
            return outcome switch
            {
                FormationOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                FormationOutcome.PastorReadOnly => (ErrorCodes.UnprocessableEntity, CongregationMessages.FormationPastorReadOnly),
                FormationOutcome.StageInvalid => (ErrorCodes.UnprocessableEntity, CongregationMessages.FormationStageInvalid),
                FormationOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.FormationDateOrder),
                FormationOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
