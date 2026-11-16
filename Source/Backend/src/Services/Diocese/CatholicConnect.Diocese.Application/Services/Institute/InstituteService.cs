namespace CatholicConnect.Diocese.Application.Services.Institute
{
    /// <summary>
    /// Business-logic implementation of IInstituteService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the institute screens, maps the procedure results to messages and logs failures.
    /// </summary>
    public class InstituteService(IInstituteRepository repository, UserContextData userContext, ILogger<InstituteService> logger): IInstituteService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's institutes.
        /// </summary>
        /// <remarks>
        /// Purpose: The institute list.
        /// Request Flow: InstituteController.GetInstitutes() -> InstituteService.GetInstituteListAsync() -> IInstituteRepository.GetInstituteListAsync().
        /// Validation Details: InstituteQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IInstituteRepository.GetInstituteListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetInstituteListAsync(InstituteQueryDTO query)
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
                    result.ResultData = await repository.GetInstituteListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetInstitutesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the institute edit form.
        /// Request Flow: InstituteController.GetInstitute() -> InstituteService.GetInstituteByIdAsync() -> IInstituteRepository.GetInstituteByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An institute of another diocese, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IInstituteRepository.GetInstituteByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>ResultArgs containing the institute.</returns>
        public async Task<ResultArgs> GetInstituteByIdAsync(int id)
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
                    var institute = await repository.GetInstituteByIdAsync(id);
                    result.StatusCode = institute is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = institute is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = institute;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetInstituteFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institute to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: InstituteController.SaveInstitute() -> InstituteService.AddInstituteAsync() -> IInstituteRepository.AddInstituteAsync().
        /// Validation Details: InstituteDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a duplicate code or name is Conflict with its message.
        /// Repository Interaction: Calls IInstituteRepository.AddInstituteAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new institute.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddInstituteAsync(InstituteDTO input)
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
                    int saved = await repository.AddInstituteAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (InstituteSaveStatus)saved switch
                    {
                        InstituteSaveStatus.CodeExists => (ErrorCodes.Conflict, DioceseMessages.InstituteCodeExists),
                        InstituteSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.InstituteNameExists),
                        InstituteSaveStatus.NotFound or InstituteSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveInstituteFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: InstituteController.UpdateInstitute() -> InstituteService.UpdateInstituteAsync() -> IInstituteRepository.UpdateInstituteAsync().
        /// Validation Details: InstituteUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate code or name is Conflict.
        /// Repository Interaction: Calls IInstituteRepository.UpdateInstituteAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateInstituteAsync(InstituteUpdateDTO input)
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
                    var status = await repository.UpdateInstituteAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        InstituteSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        InstituteSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        InstituteSaveStatus.CodeExists => (ErrorCodes.Conflict, DioceseMessages.InstituteCodeExists),
                        InstituteSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.InstituteNameExists),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateInstituteFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an institute of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: InstituteController.DeleteInstitute() -> InstituteService.DeleteInstituteAsync() -> IInstituteRepository.DeleteInstituteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found.".
        /// Repository Interaction: Calls IInstituteRepository.DeleteInstituteAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteInstituteAsync(int id)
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
                    var status = await repository.DeleteInstituteAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        InstituteSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        InstituteSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        InstituteSaveStatus.CodeExists or InstituteSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteInstituteFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
