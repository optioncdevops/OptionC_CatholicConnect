namespace CatholicConnect.DPCommon.Application.Services.OwnerSeminary
{
    /// <summary>
    /// Business-logic implementation of IOwnerSeminaryService for the DPCommon library (Diocese Portal and Congregation Portal > Seminaries).
    /// Service Responsibility:
    /// - Refuses a caller that is neither a diocese nor a congregation user, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures (never
    ///   the Administrator's password). The owner itself is never taken from the request: the repository reads it from the token.
    /// </summary>
    public class OwnerSeminaryService(IOwnerSeminaryRepository repository, UserContextData userContext, ILogger<OwnerSeminaryService> logger): IOwnerSeminaryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's seminaries (and, for a diocese, those standing in it, read only).
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminaries list.
        /// Request Flow: SeminaryController.GetSeminaries() -> OwnerSeminaryService.GetListAsync() -> IOwnerSeminaryRepository.GetListAsync().
        /// Validation Details: OwnerSeminaryQueryDTOValidator ran before the action; the caller must be a user of a diocese or a congregation.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IOwnerSeminaryRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(OwnerSeminaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.OwnerSeminaryFailed, nameof(GetListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one seminary the caller owns or that stands in the caller's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Seminary form and the seminary details.
        /// Request Flow: SeminaryController.GetSeminary() -> OwnerSeminaryService.GetByIdAsync() -> IOwnerSeminaryRepository.GetByIdAsync().
        /// Validation Details: The caller must be a user of a diocese or a congregation.
        /// Business Logic: A seminary of another owner (and not standing in the caller's diocese) answers NotFound.
        /// Repository Interaction: Calls IOwnerSeminaryRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the seminary; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The seminary.</param>
        /// <returns>ResultArgs containing the seminary.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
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
                    var seminary = await repository.GetByIdAsync(id);
                    result.StatusCode = seminary is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = seminary is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = seminary;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.OwnerSeminaryFailed, nameof(GetByIdAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Add and Edit Seminary form: dioceses, states and countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Located In Diocese, State and Country selects.
        /// Request Flow: SeminaryController.GetSeminaryOptions() -> OwnerSeminaryService.GetOptionsAsync() -> IOwnerSeminaryRepository.GetOptionsAsync().
        /// Validation Details: The caller must be a user of a diocese or a congregation.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IOwnerSeminaryRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing an OwnerSeminaryOptionsResult.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.OwnerSeminaryFailed, nameof(GetOptionsAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary owned by the caller with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Seminary (URD 8.1): the seminary is active as soon as it is saved and its Administrator can sign in to the Seminary Portal.
        /// Request Flow: SeminaryController.SaveSeminary() -> OwnerSeminaryService.AddAsync() -> IOwnerSeminaryRepository.AddAsync().
        /// Validation Details: OwnerSeminaryDTOValidator ran before the action; the caller must be a user of a diocese or a congregation.
        /// Business Logic: -1 answers Conflict "A Seminary With This Name Already Exists.", -2 Conflict "This Administrator Email Is Already Used By A Seminary Account.", -3
        /// UnprocessableEntity with the stage rule; a positive value is the new id.
        /// Repository Interaction: Calls IOwnerSeminaryRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminary and its Administrator.</param>
        /// <returns>ResultArgs containing the new id.</returns>
        public async Task<ResultArgs> AddAsync(OwnerSeminaryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.AddAsync(input);
                switch (outcome)
                {
                    case OwnerSeminaryLimits.ResultNameExists:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DPCommonMessages.SeminaryNameExists;
                        break;
                    case OwnerSeminaryLimits.ResultAdminEmailExists:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DPCommonMessages.SeminaryAdminEmailExists;
                        break;
                    case OwnerSeminaryLimits.ResultStagesInvalid:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DPCommonMessages.SeminaryStagesInvalid;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Created : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? ErrorMessages.SavedSuccessfully : ErrorMessages.SaveFailed;
                        result.ResultData = outcome > 0 ? outcome : null;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.OwnerSeminaryFailed, nameof(AddAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a seminary the caller owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Seminary.
        /// Request Flow: SeminaryController.UpdateSeminary() -> OwnerSeminaryService.UpdateAsync() -> IOwnerSeminaryRepository.UpdateAsync().
        /// Validation Details: OwnerSeminaryUpdateDTOValidator ran before the action; the caller must be a user of a diocese or a congregation.
        /// Business Logic: -4 answers NotFound, -1 Conflict (name), -3 UnprocessableEntity (stages); 1 is the update.
        /// Repository Interaction: Calls IOwnerSeminaryRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; NotFound; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(OwnerSeminaryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.UpdateAsync(input);
                switch (outcome)
                {
                    case OwnerSeminaryLimits.ResultNotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case OwnerSeminaryLimits.ResultNameExists:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DPCommonMessages.SeminaryNameExists;
                        break;
                    case OwnerSeminaryLimits.ResultStagesInvalid:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DPCommonMessages.SeminaryStagesInvalid;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.OwnerSeminaryFailed, nameof(UpdateAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Activates or deactivates a seminary the caller owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list (URD 7.1: a seminary with enrollments is never deleted).
        /// Request Flow: SeminaryController.SetSeminaryStatus() -> OwnerSeminaryService.SetStatusAsync() -> IOwnerSeminaryRepository.SetStatusAsync().
        /// Validation Details: OwnerSeminaryStatusDTOValidator ran before the action; the caller must be a user of a diocese or a congregation.
        /// Business Logic: -4 answers NotFound; 1 is the change.
        /// Repository Interaction: Calls IOwnerSeminaryRepository.SetStatusAsync().
        /// Response Details: Success with "Updated Successfully."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetStatusAsync(OwnerSeminaryStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SetStatusAsync(input);
                result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                result.StatusMessage = outcome > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.OwnerSeminaryFailed, nameof(SetStatusAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
