namespace CatholicConnect.Parish.Application.Services.MissionParish
{
    /// <summary>
    /// Business-logic implementation of IMissionParishService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Mission Parishes screens, maps the typed procedure outcomes to catalog messages and explicit status codes,
    ///   and logs failures; the main parish is the signed-in user's, never a value of the request.
    /// </summary>
    public class MissionParishService(IMissionParishRepository repository, UserContextData userContext, ILogger<MissionParishService> logger): IMissionParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the mission parishes of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid (server-side paging, search and sort).
        /// Request Flow: MissionParishController.GetMissionParishes() -> MissionParishService.GetMissionParishListAsync() -> IMissionParishRepository.GetMissionParishListAsync().
        /// Validation Details: MissionParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMissionParishListAsync(MissionParishQueryDTO query)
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
                    result.ResultData = await repository.GetMissionParishListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMissionParishesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: MissionParishController.GetMissionParish() -> MissionParishService.GetMissionParishByIdAsync() -> IMissionParishRepository.GetMissionParishByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A mission parish of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>ResultArgs containing the mission parish.</returns>
        public async Task<ResultArgs> GetMissionParishByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var mission = await repository.GetMissionParishByIdAsync(id);
                    result.StatusCode = mission is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = mission is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = mission;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMissionParishFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists and the code setting of the form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects and decide whether the Id field is shown.
        /// Request Flow: MissionParishController.GetOptions() -> MissionParishService.GetOptionsAsync() -> IMissionParishRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IMissionParishRepository.GetOptionsAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMissionParishOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: MissionParishController.SaveMissionParish() -> MissionParishService.AddMissionParishAsync() -> IMissionParishRepository.AddMissionParishAsync().
        /// Validation Details: MissionParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a code or e-mail in use, UnprocessableEntity for a missing code, the parish or the state.
        /// Repository Interaction: Calls IMissionParishRepository.AddMissionParishAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddMissionParishAsync(MissionParishDTO input)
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
                    input.History = ConversionHelper.ToSafeRichText(input.History);
                    var saved = await repository.AddMissionParishAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (MissionParishSaveStatus)saved.Result switch
                    {
                        MissionParishSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.ParishCodeExists),
                        MissionParishSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.ParishEmailExists),
                        MissionParishSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.ParishCodeRequired),
                        MissionParishSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MainParishInvalid),
                        MissionParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                        MissionParishSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                        MissionParishSaveStatus.InUse or MissionParishSaveStatus.NotFound or MissionParishSaveStatus.Done or MissionParishSaveStatus.HasFamilies or MissionParishSaveStatus.HasInstitutions => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMissionParishFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: MissionParishController.UpdateMissionParish() -> MissionParishService.UpdateMissionParishAsync() -> IMissionParishRepository.UpdateMissionParishAsync().
        /// Validation Details: MissionParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for an e-mail in use, UnprocessableEntity for the state.
        /// Repository Interaction: Calls IMissionParishRepository.UpdateMissionParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMissionParishAsync(MissionParishUpdateDTO input)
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
                    input.History = ConversionHelper.ToSafeRichText(input.History);
                    var saved = await repository.UpdateMissionParishAsync(input);
                    (result.StatusCode, result.StatusMessage) = (MissionParishSaveStatus)saved.Result switch
                    {
                        MissionParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        MissionParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        MissionParishSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.ParishEmailExists),
                        MissionParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                        MissionParishSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                        MissionParishSaveStatus.CodeExists or MissionParishSaveStatus.CodeRequired or MissionParishSaveStatus.ParishInvalid or MissionParishSaveStatus.InUse or MissionParishSaveStatus.HasFamilies or MissionParishSaveStatus.HasInstitutions => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateMissionParishFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: MissionParishController.DeleteMissionParish() -> MissionParishService.DeleteMissionParishAsync() -> IMissionParishRepository.DeleteMissionParishAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully.", NotFound, Conflict while users are attached.
        /// Repository Interaction: Calls IMissionParishRepository.DeleteMissionParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMissionParishAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var deleted = await repository.DeleteMissionParishAsync(id);
                    (result.StatusCode, result.StatusMessage) = (MissionParishSaveStatus)deleted.Result switch
                    {
                        MissionParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        MissionParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        MissionParishSaveStatus.HasFamilies => (ErrorCodes.Conflict, ParishMessages.MissionParishHasFamilies),
                        MissionParishSaveStatus.HasInstitutions => (ErrorCodes.Conflict, ParishMessages.MissionParishHasInstitutions),
                        MissionParishSaveStatus.InUse => (ErrorCodes.Conflict, ParishMessages.MissionParishInUse),
                        MissionParishSaveStatus.CodeExists or MissionParishSaveStatus.EmailExists or MissionParishSaveStatus.StateRequired or MissionParishSaveStatus.StateNotInCountry or MissionParishSaveStatus.ParishInvalid or MissionParishSaveStatus.CodeRequired => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMissionParishFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
