namespace CatholicConnect.Parish.Application.Services.ParishProgram
{
    /// <summary>
    /// Business-logic implementation of IParishProgramService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the programs, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the
    ///   parish and the user are the token's (the legacy deleted a program by bare id with the parish filter commented out).
    /// </summary>
    public class ParishProgramService(IParishProgramRepository repository, UserContextData userContext, ILogger<ParishProgramService> logger): IParishProgramService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the programs.
        /// </summary>
        /// <remarks>
        /// Purpose: The Programs grid.
        /// Request Flow: ParishProgramController.GetPrograms() -> ParishProgramService.GetProgramsAsync() -> IParishProgramRepository.GetListAsync().
        /// Validation Details: ParishProgramQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IParishProgramRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetProgramsAsync(ParishProgramQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetProgramsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one program.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: ParishProgramController.GetProgram() -> ParishProgramService.GetProgramAsync() -> IParishProgramRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A program of another parish is not found.
        /// Repository Interaction: Calls IParishProgramRepository.GetByIdAsync().
        /// Response Details: Success with the program; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>ResultArgs containing the program.</returns>
        public async Task<ResultArgs> GetProgramAsync(int id)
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
                    var program = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = program;
                    (result.StatusCode, result.StatusMessage) = program is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetProgramsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a program.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ParishProgramController.SaveProgram() -> ParishProgramService.AddProgramAsync() -> IParishProgramRepository.AddAsync().
        /// Validation Details: ParishProgramDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IParishProgramRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddProgramAsync(ParishProgramDTO input)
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
                        (result.StatusCode, result.StatusMessage) = MapRefusal((ParishProgramSaveStatus)saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveProgramFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a program.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ParishProgramController.UpdateProgram() -> ParishProgramService.UpdateProgramAsync() -> IParishProgramRepository.UpdateAsync().
        /// Validation Details: ParishProgramUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IParishProgramRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateProgramAsync(ParishProgramUpdateDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (ParishProgramSaveStatus)saved.Result == ParishProgramSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((ParishProgramSaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveProgramFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a program.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ParishProgramController.DeleteProgram() -> ParishProgramService.DeleteProgramAsync() -> IParishProgramRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); only a program of the parish is deleted.
        /// Repository Interaction: Calls IParishProgramRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteProgramAsync(int id)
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
                    var status = id > 0 ? (ParishProgramSaveStatus)(await repository.DeleteAsync(id)).Result : ParishProgramSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == ParishProgramSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteProgramFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_ParishProgram_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(ParishProgramSaveStatus status)
        {
            return status switch
            {
                ParishProgramSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                ParishProgramSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.ProgramNameExists),
                ParishProgramSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
