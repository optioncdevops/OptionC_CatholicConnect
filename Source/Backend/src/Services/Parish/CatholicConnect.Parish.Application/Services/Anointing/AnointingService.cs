namespace CatholicConnect.Parish.Application.Services.Anointing
{
    /// <summary>
    /// Business-logic implementation of IAnointingService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the anointing of the sick register, maps the typed procedure outcomes to catalog messages and explicit status codes and logs failures;
    ///   the parish and the caller are the token's, never values of the request.
    /// </summary>
    public class AnointingService(IAnointingRepository repository, UserContextData userContext, ILogger<AnointingService> logger): IAnointingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the anointing of the sick register.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid (server-side paging, search, sort and date range).
        /// Request Flow: AnointingController.GetAnointings() -> AnointingService.GetAnointingListAsync() -> IAnointingRepository.GetAnointingListAsync().
        /// Validation Details: SacramentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; a caller of role 10 sees the own family's entries only (the legacy showed the whole parish to a read-only
        /// staff user and filtered parishioners by an id sent from the browser).
        /// Repository Interaction: Calls IAnointingRepository.GetAnointingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAnointingListAsync(SacramentQueryDTO query)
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
                    result.ResultData = await repository.GetAnointingListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAnointingsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one anointing of the sick entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: AnointingController.GetAnointing() -> AnointingService.GetAnointingByIdAsync() -> IAnointingRepository.GetAnointingByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An entry of another parish (or of another family for a caller of role 10) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IAnointingRepository.GetAnointingByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        public async Task<ResultArgs> GetAnointingByIdAsync(int id)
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
                    var entry = await repository.GetAnointingByIdAsync(id);
                    result.StatusCode = entry is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = entry is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = entry;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAnointingFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the defaults of the anointing of the sick form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Anointing Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: AnointingController.GetAnointingOptions() -> AnointingService.GetOptionsAsync() -> IAnointingRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish's own code setting and register prefix (the legacy counted the rows).
        /// Repository Interaction: Calls IAnointingRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the defaults; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the defaults.</returns>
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAnointingOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an anointing of the sick entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: AnointingController.SaveAnointing() -> AnointingService.AddAnointingAsync() -> IAnointingRepository.AddAnointingAsync().
        /// Validation Details: AnointingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id; Conflict for a used code or a member already anointed on that date; UnprocessableEntity
        /// for a missing typed code or a member not of the parish; NotFound when the parish is gone). No baptism is required. The code comes from the counter when the
        /// parish has automatic codes.
        /// Repository Interaction: Calls IAnointingRepository.AddAnointingAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAnointingAsync(AnointingDTO input)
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
                    var saved = await repository.AddAnointingAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((SacramentSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveAnointingFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an anointing of the sick entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: AnointingController.UpdateAnointing() -> AnointingService.UpdateAnointingAsync() -> IAnointingRepository.UpdateAnointingAsync().
        /// Validation Details: AnointingUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as for an add (the one-per-date rule excludes the row itself), and NotFound for an entry of another
        /// parish; the code never changes.
        /// Repository Interaction: Calls IAnointingRepository.UpdateAnointingAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAnointingAsync(AnointingUpdateDTO input)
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
                    var saved = await repository.UpdateAnointingAsync(input);
                    (result.StatusCode, result.StatusMessage) = (SacramentSaveStatus)saved.Result == SacramentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((SacramentSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateAnointingFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an anointing of the sick entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: AnointingController.DeleteAnointing() -> AnointingService.DeleteAnointingAsync() -> IAnointingRepository.DeleteAnointingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An entry of another parish is not found (the legacy deleted any entry of any parish by a bare id).
        /// Repository Interaction: Calls IAnointingRepository.DeleteAnointingAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAnointingAsync(int id)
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
                    var deleted = await repository.DeleteAnointingAsync(id);
                    (result.StatusCode, result.StatusMessage) = (SacramentSaveStatus)deleted.Result == SacramentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess)
                        : MapRefusal((SacramentSaveStatus)deleted.Result, ErrorMessages.DeleteFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteAnointingFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the anointing of the sick procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(SacramentSaveStatus status, string fallback)
        {
            return status switch
            {
                SacramentSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.AnointingCodeExists),
                SacramentSaveStatus.MemberTaken => (ErrorCodes.Conflict, ParishMessages.AnointingMemberTaken),
                SacramentSaveStatus.BaptismRequired => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.BaptismInUse => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.SameMember => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.AnointingCodeRequired),
                SacramentSaveStatus.MemberInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid),
                SacramentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SacramentSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
