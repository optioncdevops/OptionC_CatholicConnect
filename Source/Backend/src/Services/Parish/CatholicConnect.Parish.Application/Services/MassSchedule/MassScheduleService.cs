namespace CatholicConnect.Parish.Application.Services.MassSchedule
{
    /// <summary>
    /// Business-logic implementation of IMassScheduleService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the mass schedule and its places, maps the typed procedure outcomes to catalog messages and explicit status codes, and
    ///   logs failures; the parish and the user are the token's, a church is the parish or one of its mission parishes (P47; the legacy controller was anonymous
    ///   and took any parish id from the URL, MS-1).
    /// </summary>
    public class MassScheduleService(IMassScheduleRepository repository, UserContextData userContext, ILogger<MassScheduleService> logger): IMassScheduleService
    {
        #region GET Methods

        /// <summary>
        /// Returns the parish and its mission parishes with their schedule counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The first grid of the Mass Schedule page.
        /// Request Flow: MassScheduleController.GetMassChurches() -> MassScheduleService.GetChurchesAsync() -> IMassScheduleRepository.GetChurchesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None beyond the scope of the parish.
        /// Repository Interaction: Calls IMassScheduleRepository.GetChurchesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the churches; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the churches.</returns>
        public async Task<ResultArgs> GetChurchesAsync()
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
                    result.ResultData = await repository.GetChurchesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassScheduleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the schedule of one church, one row per time.
        /// </summary>
        /// <remarks>
        /// Purpose: The schedule grid and the read-only view of a church.
        /// Request Flow: MassScheduleController.GetMassSchedule() -> MassScheduleService.GetScheduleAsync() -> IMassScheduleRepository.GetScheduleAsync().
        /// Validation Details: A non-positive church gives an empty list without a database call; the request must carry a user.
        /// Business Logic: A church that is not the parish or one of its mission parishes has no rows.
        /// Repository Interaction: Calls IMassScheduleRepository.GetScheduleAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the rows; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="churchId">The parish or one of its mission parishes.</param>
        /// <returns>ResultArgs containing the rows.</returns>
        public async Task<ResultArgs> GetScheduleAsync(int churchId)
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
                    result.ResultData = churchId > 0 ? await repository.GetScheduleAsync(churchId) : new List<MassScheduleRowResult>();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassScheduleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one schedule with its days and times.
        /// </summary>
        /// <remarks>
        /// Purpose: The schedule dialog in edit mode.
        /// Request Flow: MassScheduleController.GetMassScheduleEntry() -> MassScheduleService.GetMassScheduleAsync() -> IMassScheduleRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A schedule of another parish is not found.
        /// Repository Interaction: Calls IMassScheduleRepository.GetByIdAsync().
        /// Response Details: Success with the schedule; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>ResultArgs containing the schedule.</returns>
        public async Task<ResultArgs> GetMassScheduleAsync(int id)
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
                    var schedule = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = schedule;
                    (result.StatusCode, result.StatusMessage) = schedule is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassScheduleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the schedule form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type, Days, Place and Language selects.
        /// Request Flow: MassScheduleController.GetMassScheduleOptions() -> MassScheduleService.GetOptionsAsync() -> IMassScheduleRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The places are the parish's.
        /// Repository Interaction: Calls IMassScheduleRepository.GetOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError (logged).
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassScheduleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the places of the parish with their usage.
        /// </summary>
        /// <remarks>
        /// Purpose: The Schedule Location grid.
        /// Request Flow: MassScheduleController.GetMassPlaces() -> MassScheduleService.GetPlacesAsync() -> IMassScheduleRepository.GetPlacesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The live places of the parish with InUse.
        /// Repository Interaction: Calls IMassScheduleRepository.GetPlacesAsync().
        /// Response Details: Success with the places; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the places.</returns>
        public async Task<ResultArgs> GetPlacesAsync()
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
                    result.ResultData = await repository.GetPlacesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMassScheduleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a schedule.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule dialog in add mode.
        /// Request Flow: MassScheduleController.SaveMassSchedule() -> MassScheduleService.AddMassScheduleAsync() -> IMassScheduleRepository.AddAsync().
        /// Validation Details: MassScheduleDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IMassScheduleRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the church and the type.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddMassScheduleAsync(MassScheduleDTO input)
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
                    var saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((MassScheduleSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMassScheduleFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds (Id 0) or renames a place.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Schedule Location dialog.
        /// Request Flow: MassScheduleController.SaveMassPlace() -> MassScheduleService.SavePlaceAsync() -> IMassScheduleRepository.SavePlaceAsync().
        /// Validation Details: MassPlaceDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An add answers Created with the new id, a rename Success; the name is unique in the parish.
        /// Repository Interaction: Calls IMassScheduleRepository.SavePlaceAsync().
        /// Response Details: Created / Success; UnAuthorized; NotFound; Conflict "Place Name Already Exists."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The place.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SavePlaceAsync(MassPlaceDTO input)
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
                    var saved = await repository.SavePlaceAsync(input);
                    var status = (MassScheduleSaveStatus)saved.Result;
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 && input.Id <= 0
                        ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully)
                        : status == MassScheduleSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : status == MassScheduleSaveStatus.Exists ? (ErrorCodes.Conflict, ParishMessages.MassPlaceExists) : MapRefusal(status);
                    result.ResultData = saved.Result > 0 && input.Id <= 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMassScheduleFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule dialog in edit mode.
        /// Request Flow: MassScheduleController.UpdateMassSchedule() -> MassScheduleService.UpdateMassScheduleAsync() -> IMassScheduleRepository.UpdateAsync().
        /// Validation Details: MassScheduleUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); the church and the type are the row's.
        /// Repository Interaction: Calls IMassScheduleRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMassScheduleAsync(MassScheduleUpdateDTO input)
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
                    var status = (MassScheduleSaveStatus)(await repository.UpdateAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == MassScheduleSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMassScheduleFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a schedule.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the schedule grid.
        /// Request Flow: MassScheduleController.DeleteMassSchedule() -> MassScheduleService.DeleteMassScheduleAsync() -> IMassScheduleRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Only a schedule of the parish or its mission parishes is deleted.
        /// Repository Interaction: Calls IMassScheduleRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMassScheduleAsync(int id)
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
                    var status = id > 0 ? (MassScheduleSaveStatus)(await repository.DeleteAsync(id)).Result : MassScheduleSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == MassScheduleSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMassScheduleFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deletes a place.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Schedule Location grid.
        /// Request Flow: MassScheduleController.DeleteMassPlace() -> MassScheduleService.DeletePlaceAsync() -> IMassScheduleRepository.DeletePlaceAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Refused while a live schedule uses the place (MS-4).
        /// Repository Interaction: Calls IMassScheduleRepository.DeletePlaceAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The place identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePlaceAsync(int id)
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
                    var status = id > 0 ? (MassScheduleSaveStatus)(await repository.DeletePlaceAsync(id)).Result : MassScheduleSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == MassScheduleSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMassScheduleFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_MassSchedule_Manage or Parish.usp_MassPlace_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(MassScheduleSaveStatus status)
        {
            return status switch
            {
                MassScheduleSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MassScheduleSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.MassScheduleExists),
                MassScheduleSaveStatus.PlaceInUse => (ErrorCodes.Conflict, ParishMessages.MassPlaceInUse),
                MassScheduleSaveStatus.NoTime => (ErrorCodes.UnprocessableEntity, ParishMessages.MassScheduleNoTime),
                MassScheduleSaveStatus.LanguageInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MassScheduleLanguageInvalid),
                MassScheduleSaveStatus.DaysInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MassScheduleDaysInvalid),
                MassScheduleSaveStatus.PlaceInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MassSchedulePlaceInvalid),
                MassScheduleSaveStatus.DateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.MassScheduleDateRequired),
                MassScheduleSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
