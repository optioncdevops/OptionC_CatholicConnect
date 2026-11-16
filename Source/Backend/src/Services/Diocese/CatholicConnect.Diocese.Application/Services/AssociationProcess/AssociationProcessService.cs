namespace CatholicConnect.Diocese.Application.Services.AssociationProcess
{
    /// <summary>
    /// Business-logic implementation of IAssociationProcessService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the association process tab, maps the procedure codes to messages and logs failures.
    /// </summary>
    public class AssociationProcessService(IAssociationProcessRepository repository, UserContextData userContext, ILogger<AssociationProcessService> logger): IAssociationProcessService
    {
        #region GET Methods

        /// <summary>
        /// Returns the processes of an association.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the process tab of an association.
        /// Request Flow: Controller GET -> AssociationProcessService.GetProcessesAsync() -> IAssociationProcessRepository.GetProcessesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The active process comes first; an association of another diocese gives an empty list.
        /// Repository Interaction: Calls IAssociationProcessRepository.GetProcessesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="associationId">The association identifier.</param>
        /// <returns>ResultArgs containing the processes.</returns>
        public async Task<ResultArgs> GetProcessesAsync(int associationId)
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
                    result.ResultData = await repository.GetProcessesAsync(associationId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetAssociationProcessesFailed, associationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a process to an association.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add process form.
        /// Request Flow: Controller POST -> AssociationProcessService.AddProcessAsync() -> IAssociationProcessRepository.AddProcessAsync().
        /// Validation Details: AssociationProcessDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created); a duplicate title is Conflict; an unknown association is NotFound.
        /// Repository Interaction: Calls IAssociationProcessRepository.AddProcessAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new process.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddProcessAsync(AssociationProcessDTO input)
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
                    int saved = await repository.AddProcessAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (AssociationProcessSaveStatus)saved switch
                    {
                        AssociationProcessSaveStatus.TitleExists => (ErrorCodes.Conflict, DioceseMessages.ProcessTitleExists),
                        AssociationProcessSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AssociationProcessSaveStatus.ProcessActive or AssociationProcessSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveAssociationProcessFailed, input.AssociationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the title and the description of a process.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit process form.
        /// Request Flow: Controller PUT -> AssociationProcessService.UpdateProcessAsync() -> IAssociationProcessRepository.UpdateProcessAsync().
        /// Validation Details: AssociationProcessUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate title is Conflict.
        /// Repository Interaction: Calls IAssociationProcessRepository.UpdateProcessAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateProcessAsync(AssociationProcessUpdateDTO input)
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
                    var status = (AssociationProcessSaveStatus)await repository.UpdateProcessAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        AssociationProcessSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AssociationProcessSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AssociationProcessSaveStatus.TitleExists => (ErrorCodes.Conflict, DioceseMessages.ProcessTitleExists),
                        AssociationProcessSaveStatus.ProcessActive => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateAssociationProcessFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes a process the active one of its association.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active button of a process.
        /// Request Flow: Controller PUT -> AssociationProcessService.ActivateProcessAsync() -> IAssociationProcessRepository.SetActiveAsync().
        /// Validation Details: AssociationProcessSwitchDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The other processes of the association are switched off in the same transaction.
        /// Repository Interaction: Calls IAssociationProcessRepository.SetActiveAsync() with active true.
        /// Response Details: Success with "Activated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The association and the process.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ActivateProcessAsync(AssociationProcessSwitchDTO input)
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
                    var status = (AssociationProcessSaveStatus)await repository.SetActiveAsync(input, true);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        AssociationProcessSaveStatus.Done => (ErrorCodes.Success, DioceseMessages.ProcessActivated),
                        AssociationProcessSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AssociationProcessSaveStatus.TitleExists or AssociationProcessSaveStatus.ProcessActive => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SwitchAssociationProcessFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Switches a process off, leaving the association with no active process.
        /// </summary>
        /// <remarks>
        /// Purpose: The In Active button of a process.
        /// Request Flow: Controller PUT -> AssociationProcessService.DeactivateProcessAsync() -> IAssociationProcessRepository.SetActiveAsync().
        /// Validation Details: AssociationProcessSwitchDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the scope check.
        /// Repository Interaction: Calls IAssociationProcessRepository.SetActiveAsync() with active false.
        /// Response Details: Success with "Deactivated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The association and the process.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeactivateProcessAsync(AssociationProcessSwitchDTO input)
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
                    var status = (AssociationProcessSaveStatus)await repository.SetActiveAsync(input, false);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        AssociationProcessSaveStatus.Done => (ErrorCodes.Success, DioceseMessages.ProcessDeactivated),
                        AssociationProcessSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AssociationProcessSaveStatus.TitleExists or AssociationProcessSaveStatus.ProcessActive => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SwitchAssociationProcessFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a process that is not the active one.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a process card.
        /// Request Flow: Controller DELETE -> AssociationProcessService.DeleteProcessAsync() -> IAssociationProcessRepository.DeleteProcessAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; the active process is refused; NotFound is "No Record Found.".
        /// Repository Interaction: Calls IAssociationProcessRepository.DeleteProcessAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="associationId">The association identifier.</param>
        /// <param name="id">The process identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteProcessAsync(int associationId, int id)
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
                    var status = (AssociationProcessSaveStatus)await repository.DeleteProcessAsync(associationId, id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        AssociationProcessSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        AssociationProcessSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AssociationProcessSaveStatus.ProcessActive => (ErrorCodes.UnprocessableEntity, DioceseMessages.ProcessActiveCannotDelete),
                        AssociationProcessSaveStatus.TitleExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteAssociationProcessFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
