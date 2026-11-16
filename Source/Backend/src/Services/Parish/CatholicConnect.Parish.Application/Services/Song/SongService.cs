namespace CatholicConnect.Parish.Application.Services.Song
{
    /// <summary>
    /// Business-logic implementation of ISongService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the song library, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the parish and the user are the token's.
    /// </summary>
    public class SongService(ISongRepository repository, UserContextData userContext, ILogger<SongService> logger): ISongService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the songs.
        /// </summary>
        /// <remarks>
        /// Purpose: The Song Library grid.
        /// Request Flow: SongController.GetSongs() -> SongService.GetSongsAsync() -> ISongRepository.GetListAsync().
        /// Validation Details: SongQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ISongRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the category.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSongsAsync(SongQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSongsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one song.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: SongController.GetSong() -> SongService.GetSongAsync() -> ISongRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A song of another parish is not found.
        /// Repository Interaction: Calls ISongRepository.GetByIdAsync().
        /// Response Details: Success with the song; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The song identifier.</param>
        /// <returns>ResultArgs containing the song.</returns>
        public async Task<ResultArgs> GetSongAsync(int id)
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
                    var song = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = song;
                    (result.StatusCode, result.StatusMessage) = song is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSongsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the song categories of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category select of the form and the filter of the grid.
        /// Request Flow: SongController.GetSongOptions() -> SongService.GetOptionsAsync() -> ISongRepository.GetCategoriesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The categories of the parish, by name.
        /// Repository Interaction: Calls ISongRepository.GetCategoriesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the categories; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the categories.</returns>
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
                    result.ResultData = await repository.GetCategoriesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSongsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a song.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: SongController.SaveSong() -> SongService.AddSongAsync() -> ISongRepository.AddAsync().
        /// Validation Details: SongDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls ISongRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddSongAsync(SongDTO input)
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
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((WorshipContentSaveStatus)saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSongFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds a song category.
        /// </summary>
        /// <remarks>
        /// Purpose: The inline "add category" of the song form.
        /// Request Flow: SongController.SaveSongCategory() -> SongService.AddCategoryAsync() -> ISongRepository.AddCategoryAsync().
        /// Validation Details: SongCategoryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The name is unique in the parish (the same list as the Data Acquisition page).
        /// Repository Interaction: Calls ISongRepository.AddCategoryAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Conflict "This Category Already Exists."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The category name.</param>
        /// <returns>ResultArgs with the outcome and the new category identifier.</returns>
        public async Task<ResultArgs> AddCategoryAsync(SongCategoryDTO input)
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
                    var saved = await repository.AddCategoryAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0
                        ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully)
                        : (WorshipContentSaveStatus)saved.Result == WorshipContentSaveStatus.Exists ? (ErrorCodes.Conflict, ParishMessages.SongCategoryExists) : MapRefusal((WorshipContentSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSongFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a song.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: SongController.UpdateSong() -> SongService.UpdateSongAsync() -> ISongRepository.UpdateAsync().
        /// Validation Details: SongUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls ISongRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSongAsync(SongUpdateDTO input)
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
                    var saved = await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (WorshipContentSaveStatus)saved.Result == WorshipContentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((WorshipContentSaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSongFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a song.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: SongController.DeleteSong() -> SongService.DeleteSongAsync() -> ISongRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); only a song of the parish is deleted.
        /// Repository Interaction: Calls ISongRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict (in use); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The song identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSongAsync(int id)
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
                    var status = id > 0 ? (WorshipContentSaveStatus)(await repository.DeleteAsync(id)).Result : WorshipContentSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == WorshipContentSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteSongFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_Song_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(WorshipContentSaveStatus status)
        {
            return status switch
            {
                WorshipContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                WorshipContentSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.SongTitleExists),
                WorshipContentSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.SongCategoryInvalid),
                WorshipContentSaveStatus.InUse => (ErrorCodes.Conflict, ParishMessages.SongInUse),
                WorshipContentSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
