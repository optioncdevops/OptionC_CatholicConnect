namespace CatholicConnect.Diocese.Application.Services.Parish
{
    /// <summary>
    /// Business-logic implementation of IParishService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the parish screens, hashes the administrator password, maps the procedure results and logs failures.
    /// </summary>
    public class ParishService(IParishRepository repository, UserContextData userContext, ILegacySyncQueueService legacySyncQueue, ILogger<ParishService> logger): IParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish list and the parish grid of a vicariate.
        /// Request Flow: ParishController.GetParishes() -> ParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync().
        /// Validation Details: ParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and the filter on as given.
        /// Repository Interaction: Calls IParishRepository.GetParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishListAsync(ParishQueryDTO query)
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
                    result.ResultData = await repository.GetParishListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one parish of the diocese with its mission parishes, administrator and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish edit form and the parish profile.
        /// Request Flow: ParishController.GetParish() -> ParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish outside the diocese answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IParishRepository.GetParishByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing the parish details.</returns>
        public async Task<ResultArgs> GetParishByIdAsync(int id)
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
                    var parish = await repository.GetParishByIdAsync(id);
                    result.StatusCode = parish is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = parish is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = parish;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the lists of the parish form.
        /// Request Flow: ParishController.GetParishOptions() -> ParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Empty lists are a normal answer.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetParishOptionsAsync()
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
                    result.ResultData = await repository.GetParishOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish with its administrator account and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ParishController.SaveParish() -> ParishService.AddParishAsync() -> IParishRepository.AddParishAsync().
        /// Validation Details: ParishDTOValidator ran before the action (the administrator password is required and strong); the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). Passes the administrator password to the procedure, which encrypts it in SQL Server (never returned). A positive
        /// result is the new id (Created, "Saved Successfully."); duplicates are Conflict; a missing code, an invalid vicariate, state, pastor or
        /// clergy is UnprocessableEntity, each with its message.
        /// Repository Interaction: Calls IParishRepository.AddParishAsync(); after a save, ILegacySyncQueueService.EnqueueAsync(LegacySyncKind.Parish) (owner decisions O16 to O18: the background worker creates the parish in the legacy school system; queueing never changes this answer).
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new parish.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddParishAsync(ParishDTO input)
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
                    int saved = await repository.AddParishAsync(input, input.AdminPassword ?? string.Empty);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ParishSaveStatus)saved switch
                    {
                        ParishSaveStatus.CodeExists => (ErrorCodes.Conflict, DioceseMessages.ParishCodeExists),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishEmailExists),
                        ParishSaveStatus.AdminEmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishAdminEmailExists),
                        ParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry),
                        ParishSaveStatus.InvalidParent => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishVicariateInvalid),
                        ParishSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishCodeRequired),
                        ParishSaveStatus.InvalidClergy => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishClergyInvalid),
                        ParishSaveStatus.AdminPasswordRequired or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.NotFound or ParishSaveStatus.Done or ParishSaveStatus.HasFamilies => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                    if (saved > 0)
                    {
                        _ = await legacySyncQueue.EnqueueAsync(LegacySyncKind.Parish, saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveParishFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish of the diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ParishController.UpdateParish() -> ParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync().
        /// Validation Details: ParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). A new administrator password is passed on and encrypted by the procedure, an empty one keeps the current password. Done is "Updated Successfully.";
        /// NotFound is "No Record Found."; duplicates are Conflict; an invalid vicariate or state, or a new administrator without a password, is
        /// UnprocessableEntity.
        /// Repository Interaction: Calls IParishRepository.UpdateParishAsync(); after an update, ILegacySyncQueueService.EnqueueAsync(LegacySyncKind.Parish) (owner decisions O16 to O18: the background worker updates the legacy parish, or creates it when not linked yet; queueing never changes this answer).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateParishAsync(ParishUpdateDTO input)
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
                    var status = await repository.UpdateParishAsync(input, string.IsNullOrEmpty(input.AdminPassword) ? null : input.AdminPassword);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishEmailExists),
                        ParishSaveStatus.AdminEmailExists => (ErrorCodes.Conflict, DioceseMessages.ParishAdminEmailExists),
                        ParishSaveStatus.AdminPasswordRequired => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishAdminPasswordRequired),
                        ParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry),
                        ParishSaveStatus.InvalidParent => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishVicariateInvalid),
                        ParishSaveStatus.CodeExists or ParishSaveStatus.CodeRequired or ParishSaveStatus.InvalidClergy or ParishSaveStatus.HasMissionParishes or ParishSaveStatus.HasFamilies => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if (status == ParishSaveStatus.Done)
                    {
                        _ = await legacySyncQueue.EnqueueAsync(LegacySyncKind.Parish, input.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateParishFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish of the diocese (soft delete) and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ParishController.DeleteParish() -> ParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; a parish with mission parishes is Conflict with
        /// "This Parish Has Mission Parishes And Cannot Be Deleted.".
        /// Repository Interaction: Calls IParishRepository.DeleteParishAsync(); after a delete, ILegacySyncQueueService.EnqueueAsync(LegacySyncKind.ParishDelete) (owner decisions O16 to O18: the background worker soft-deletes the legacy parish; queueing never changes this answer).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteParishAsync(int id)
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
                    var status = await repository.DeleteParishAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.HasFamilies => (ErrorCodes.Conflict, DioceseMessages.ParishHasFamilies),
                        ParishSaveStatus.HasMissionParishes => (ErrorCodes.Conflict, DioceseMessages.ParishHasMissionParishes),
                        ParishSaveStatus.CodeExists or ParishSaveStatus.EmailExists or ParishSaveStatus.AdminEmailExists or ParishSaveStatus.AdminPasswordRequired or ParishSaveStatus.StateNotInCountry or ParishSaveStatus.InvalidParent or ParishSaveStatus.CodeRequired or ParishSaveStatus.InvalidClergy => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    if (status == ParishSaveStatus.Done)
                    {
                        _ = await legacySyncQueue.EnqueueAsync(LegacySyncKind.ParishDelete, id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteParishFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
