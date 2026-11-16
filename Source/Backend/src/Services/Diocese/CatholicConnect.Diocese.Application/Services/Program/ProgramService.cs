namespace CatholicConnect.Diocese.Application.Services.Program
{
    /// <summary>
    /// Business-logic implementation of IProgramService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the program screens, maps the procedure results to messages and logs failures.
    /// </summary>
    public class ProgramService(IProgramRepository repository, UserContextData userContext, ILogger<ProgramService> logger): IProgramService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's programs.
        /// </summary>
        /// <remarks>
        /// Purpose: The program list.
        /// Request Flow: ProgramController.GetPrograms() -> ProgramService.GetProgramListAsync() -> IProgramRepository.GetProgramListAsync().
        /// Validation Details: ProgramQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IProgramRepository.GetProgramListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetProgramListAsync(ProgramQueryDTO query)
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
                    result.ResultData = await repository.GetProgramListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetProgramsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the program edit form.
        /// Request Flow: ProgramController.GetProgram() -> ProgramService.GetProgramByIdAsync() -> IProgramRepository.GetProgramByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A program of another diocese, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IProgramRepository.GetProgramByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>ResultArgs containing the program.</returns>
        public async Task<ResultArgs> GetProgramByIdAsync(int id)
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
                    var program = await repository.GetProgramByIdAsync(id);
                    result.StatusCode = program is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = program is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = program;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetProgramFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a program to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ProgramController.SaveProgram() -> ProgramService.AddProgramAsync() -> IProgramRepository.AddProgramAsync().
        /// Validation Details: ProgramDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a duplicate name is Conflict with its message.
        /// Repository Interaction: Calls IProgramRepository.AddProgramAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new program.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddProgramAsync(ProgramDTO input)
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
                    int saved = await repository.AddProgramAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ProgramSaveStatus)saved switch
                    {
                        ProgramSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.ProgramNameExists),
                        ProgramSaveStatus.HasActivities or ProgramSaveStatus.NotFound or ProgramSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveProgramFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ProgramController.UpdateProgram() -> ProgramService.UpdateProgramAsync() -> IProgramRepository.UpdateProgramAsync().
        /// Validation Details: ProgramUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate name is Conflict.
        /// Repository Interaction: Calls IProgramRepository.UpdateProgramAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateProgramAsync(ProgramUpdateDTO input)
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
                    var status = await repository.UpdateProgramAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ProgramSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ProgramSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ProgramSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.ProgramNameExists),
                        ProgramSaveStatus.HasActivities => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateProgramFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a program of the diocese (soft delete) unless it has live activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ProgramController.DeleteProgram() -> ProgramService.DeleteProgramAsync() -> IProgramRepository.DeleteProgramAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; live activities answer Conflict with their own message.
        /// Repository Interaction: Calls IProgramRepository.DeleteProgramAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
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
                    var status = await repository.DeleteProgramAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ProgramSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ProgramSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ProgramSaveStatus.HasActivities => (ErrorCodes.Conflict, DioceseMessages.ProgramHasActivities),
                        ProgramSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteProgramFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
