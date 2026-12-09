namespace CatholicConnect.Diocese.Application.Services.MissionParish
{
    /// <summary>
    /// Business-logic implementation of IMissionParishService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the mission parish screens, maps the procedure results to messages and logs failures.
    /// </summary>
    public class MissionParishService(IMissionParishRepository repository, UserContextData userContext, ILogger<MissionParishService> logger): IMissionParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's mission parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The mission parish list.
        /// Request Flow: MissionParishController.GetMissionParishes() -> MissionParishService.GetMissionParishListAsync() -> IMissionParishRepository.
        /// Validation Details: MissionParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and the filter on as given.
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMissionParishesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The mission parish edit form.
        /// Request Flow: MissionParishController.GetMissionParish() -> MissionParishService.GetMissionParishByIdAsync() -> IMissionParishRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: A mission parish outside the diocese answers NotFound with "No Record Found.".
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
                else
                {
                    var missionParish = await repository.GetMissionParishByIdAsync(id);
                    result.StatusCode = missionParish is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = missionParish is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = missionParish;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMissionParishFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the mission parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the lists of the mission parish form.
        /// Request Flow: MissionParishController.GetMissionParishOptions() -> MissionParishService.GetMissionParishOptionsAsync() -> IMissionParishRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: Empty lists are a normal answer.
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetMissionParishOptionsAsync()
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
                    result.ResultData = await repository.GetMissionParishOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMissionParishOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to a parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: MissionParishController.SaveMissionParish() -> MissionParishService.AddMissionParishAsync() -> IMissionParishRepository.
        /// Validation Details: MissionParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). A positive result is the new id (Created, "Saved Successfully."); duplicates are Conflict; a missing code, an invalid
        /// parish or state is UnprocessableEntity, each with its message.
        /// Repository Interaction: Calls IMissionParishRepository.AddMissionParishAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new mission parish.</param>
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
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddMissionParishAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ParishSaveStatus)saved switch
                    {
                        ParishSaveStatus.CodeExists => (ErrorCodes.Conflict, DioceseMessages.ParishCodeExists),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishEmailExists),
                        ParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry),
                        ParishSaveStatus.InvalidParent => (ErrorCodes.UnprocessableEntity, DioceseMessages.MainParishInvalid),
                        ParishSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishCodeRequired),
                        ParishSaveStatus.AdminEmailExists or ParishSaveStatus.AdminPasswordRequired or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.InvalidClergy or ParishSaveStatus.NotFound or ParishSaveStatus.Done or ParishSaveStatus.HasFamilies or ParishSaveStatus.HasInstitutions => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveMissionParishFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: MissionParishController.UpdateMissionParish() -> MissionParishService.UpdateMissionParishAsync() -> IMissionParishRepository.
        /// Validation Details: MissionParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate e-mail is Conflict; an invalid parish or
        /// state is UnprocessableEntity.
        /// Repository Interaction: Calls IMissionParishRepository.UpdateMissionParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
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
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var status = await repository.UpdateMissionParishAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishEmailExists),
                        ParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry),
                        ParishSaveStatus.InvalidParent => (ErrorCodes.UnprocessableEntity, DioceseMessages.MainParishInvalid),
                        ParishSaveStatus.CodeExists or ParishSaveStatus.AdminEmailExists or ParishSaveStatus.AdminPasswordRequired or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.CodeRequired or ParishSaveStatus.InvalidClergy or ParishSaveStatus.HasFamilies or ParishSaveStatus.HasInstitutions => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateMissionParishFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a mission parish of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: MissionParishController.DeleteMissionParish() -> MissionParishService.DeleteMissionParishAsync() -> IMissionParishRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found.".
        /// Repository Interaction: Calls IMissionParishRepository.DeleteMissionParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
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
                else
                {
                    var status = await repository.DeleteMissionParishAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.HasFamilies => (ErrorCodes.Conflict, DioceseMessages.MissionParishHasFamilies),
                        ParishSaveStatus.HasInstitutions => (ErrorCodes.Conflict, DioceseMessages.MissionParishHasInstitutions),
                        ParishSaveStatus.CodeExists or ParishSaveStatus.EmailExists or ParishSaveStatus.AdminEmailExists or ParishSaveStatus.AdminPasswordRequired or ParishSaveStatus.StateNotInCountry or ParishSaveStatus.InvalidParent or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.CodeRequired or ParishSaveStatus.InvalidClergy => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteMissionParishFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
