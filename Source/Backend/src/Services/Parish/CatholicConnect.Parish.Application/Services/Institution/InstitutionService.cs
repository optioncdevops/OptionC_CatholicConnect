namespace CatholicConnect.Parish.Application.Services.Institution
{
    /// <summary>
    /// Business-logic implementation of IInstitutionService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Institutions screens, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the parish is the signed-in user's, never a value of the request.
    /// </summary>
    public class InstitutionService(IInstitutionRepository repository, UserContextData userContext, ILogger<InstitutionService> logger): IInstitutionService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institutions of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid (server-side paging, search and sort).
        /// Request Flow: InstitutionController.GetInstitutions() -> InstitutionService.GetInstitutionListAsync() -> IInstitutionRepository.GetInstitutionListAsync().
        /// Validation Details: InstitutionQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, search and sort on as given.
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetInstitutionListAsync(InstitutionQueryDTO query)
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
                    result.ResultData = await repository.GetInstitutionListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetInstitutionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: InstitutionController.GetInstitution() -> InstitutionService.GetInstitutionByIdAsync() -> IInstitutionRepository.GetInstitutionByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An institution of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the institution.</returns>
        public async Task<ResultArgs> GetInstitutionByIdAsync(int id)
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
                    var institution = await repository.GetInstitutionByIdAsync(id);
                    result.StatusCode = institution is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = institution is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = institution;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetInstitutionFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the institution form and of the office bearer dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country, State, Role and Member Type selects and the defaults of a new form.
        /// Request Flow: InstitutionController.GetInstitutionOptions() -> InstitutionService.GetOptionsAsync() -> IInstitutionRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IInstitutionRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetInstitutionOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institution to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: InstitutionController.SaveInstitution() -> InstitutionService.AddInstitutionAsync() -> IInstitutionRepository.AddInstitutionAsync().
        /// Validation Details: InstitutionDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id, Conflict for a used code or e-mail, UnprocessableEntity for the state, NotFound when
        /// the parish is gone). The legacy saved through an anonymous API.
        /// Repository Interaction: Calls IInstitutionRepository.AddInstitutionAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddInstitutionAsync(InstitutionDTO input)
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
                else
                {
                    var saved = await repository.AddInstitutionAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((InstitutionSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveInstitutionFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: InstitutionController.UpdateInstitution() -> InstitutionService.UpdateInstitutionAsync() -> IInstitutionRepository.UpdateInstitutionAsync().
        /// Validation Details: InstitutionUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as for an add, and NotFound for an institution of another parish.
        /// Repository Interaction: Calls IInstitutionRepository.UpdateInstitutionAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateInstitutionAsync(InstitutionUpdateDTO input)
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
                else
                {
                    var saved = await repository.UpdateInstitutionAsync(input);
                    (result.StatusCode, result.StatusMessage) = (InstitutionSaveStatus)saved.Result == InstitutionSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((InstitutionSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateInstitutionFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an institution of the parish with its office bearers.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: InstitutionController.DeleteInstitution() -> InstitutionService.DeleteInstitutionAsync() -> IInstitutionRepository.DeleteInstitutionAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An institution of another parish is not found; the office bearers go with the institution in one transaction (the legacy left them behind
        /// and deleted by a bare id through an anonymous API).
        /// Repository Interaction: Calls IInstitutionRepository.DeleteInstitutionAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteInstitutionAsync(int id)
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
                    var deleted = await repository.DeleteInstitutionAsync(id);
                    bool done = (InstitutionSaveStatus)deleted.Result == InstitutionSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteInstitutionFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the institution procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(InstitutionSaveStatus status, string fallback)
        {
            return status switch
            {
                InstitutionSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.InstitutionCodeExists),
                InstitutionSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.InstitutionEmailExists),
                InstitutionSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                InstitutionSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                InstitutionSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                InstitutionSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
