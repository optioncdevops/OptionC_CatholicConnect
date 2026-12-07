namespace CatholicConnect.DPCommon.Application.Services.Institution
{
    /// <summary>
    /// Business-logic implementation of IInstitutionParishService for the DPCommon library (the supporting parishes of an institution, decision IN12).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Supporting Parishes tab, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures.
    /// </summary>
    public class InstitutionParishService(IInstitutionParishRepository repository, UserContextData userContext, ILogger<InstitutionParishService> logger): IInstitutionParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns the supporting parishes of an institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Supporting Parishes tab of the Institution Details page.
        /// Request Flow: InstitutionParishController.GetSupportingParishes() -> InstitutionParishService.GetListAsync() -> IInstitutionParishRepository.GetListAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: An institution of another diocese gives an empty list.
        /// Repository Interaction: Calls IInstitutionParishRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the links; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="institutionId">The institution identifier.</param>
        /// <returns>ResultArgs containing the links.</returns>
        public async Task<ResultArgs> GetListAsync(int institutionId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(institutionId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetSupportingParishesFailed, institutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a supporting parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Supporting Parish dialog.
        /// Request Flow: InstitutionParishController.SaveSupportingParish() -> InstitutionParishService.AddAsync() -> IInstitutionParishRepository.AddAsync().
        /// Validation Details: InstitutionParishDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A new identifier is Created; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls IInstitutionParishRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The institution, the parish, the start date and the notes.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(InstitutionParishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.AddAsync(input);
                    if (saved > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((InstitutionParishOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveSupportingParishFailed, input.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Ends the support of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The End Support dialog of the Supporting Parishes tab.
        /// Request Flow: InstitutionParishController.EndSupportingParish() -> InstitutionParishService.EndAsync() -> IInstitutionParishRepository.EndAsync().
        /// Validation Details: InstitutionParishEndDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is "Ended Successfully."; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls IInstitutionParishRepository.EndAsync().
        /// Response Details: Success with "Ended Successfully."; UnAuthorized; BadRequest; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The link and the end date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> EndAsync(InstitutionParishEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (InstitutionParishOutcome)await repository.EndAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == InstitutionParishOutcome.Done ? (ErrorCodes.Success, DPCommonMessages.SupportEnded) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.EndSupportingParishFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a supporting parish entered by mistake.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Supporting Parishes tab.
        /// Request Flow: InstitutionParishController.DeleteSupportingParish() -> InstitutionParishService.DeleteAsync() -> IInstitutionParishRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: 1 is "Deleted Successfully."; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls IInstitutionParishRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The link identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (InstitutionParishOutcome)await repository.DeleteAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == InstitutionParishOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : outcome is InstitutionParishOutcome.NotFound or InstitutionParishOutcome.NotOwned ? MapRefusal(outcome) : (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteSupportingParishFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the supporting parish procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(InstitutionParishOutcome outcome)
        {
            return outcome switch
            {
                InstitutionParishOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                InstitutionParishOutcome.NotOwned => (ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned),
                InstitutionParishOutcome.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionParishInvalid),
                InstitutionParishOutcome.OwnerParish => (ErrorCodes.UnprocessableEntity, DPCommonMessages.SupportingParishIsOwner),
                InstitutionParishOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.SupportEndedBeforeStarted),
                InstitutionParishOutcome.LinkExists => (ErrorCodes.Conflict, DPCommonMessages.SupportingParishExists),
                InstitutionParishOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
