namespace CatholicConnect.ParishAcutis.Application.Services.Seminary
{
    /// <summary>
    /// Business-logic implementation of ISeminaryService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Acutis Seminaries page, maps the Seminary.usp_AcutisSeminary_Manage outcomes (AcutisSeminaryLimits) to the catalog messages and
    ///   logs failures; the signed-in user comes from UserContextData.
    /// </summary>
    public class SeminaryService(ISeminaryRepository repository, UserContextData userContext, ILogger<SeminaryService> logger): ISeminaryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the seminaries of every owner.
        /// </summary>
        /// <remarks>
        /// Purpose: The Acutis Seminaries list (server-side paging, search, sort, owner type and status filters).
        /// Request Flow: SeminaryController.GetSeminaries() -> SeminaryService.GetSeminaryListAsync() -> ISeminaryRepository.GetSeminaryListAsync().
        /// Validation Details: AcutisSeminaryQueryDTOValidator ran before the action; a request without a user answers UnAuthorized before any data is read.
        /// Business Logic: Passes the query on as given (the validator owns the limits).
        /// Repository Interaction: Calls ISeminaryRepository.GetSeminaryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSeminaryListAsync(AcutisSeminaryQueryDTO query)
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
                    result.ResultData = await repository.GetSeminaryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetSeminariesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one seminary with its stages and ownership transfers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Seminary form and the seminary details.
        /// Request Flow: SeminaryController.GetSeminary() -> SeminaryService.GetSeminaryByIdAsync() -> ISeminaryRepository.GetSeminaryByIdAsync().
        /// Validation Details: A request without a user answers UnAuthorized; an identifier that is not positive answers BadRequest without reading data.
        /// Business Logic: A deleted or unknown seminary answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISeminaryRepository.GetSeminaryByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; BadRequest; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The seminary identifier.</param>
        /// <returns>ResultArgs containing the seminary.</returns>
        public async Task<ResultArgs> GetSeminaryByIdAsync(int id)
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
                    var seminary = await repository.GetSeminaryByIdAsync(id);
                    result.StatusCode = seminary is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = seminary is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = seminary;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetSeminaryFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Add, Edit and Transfer Ownership forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The owner, province, Located In Diocese, State and Country selects.
        /// Request Flow: SeminaryController.GetSeminaryOptions() -> SeminaryService.GetSeminaryOptionsAsync() -> ISeminaryRepository.GetSeminaryOptionsAsync().
        /// Validation Details: A request without a user answers UnAuthorized before any data is read.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls ISeminaryRepository.GetSeminaryOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetSeminaryOptionsAsync()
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
                    result.ResultData = await repository.GetSeminaryOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetSeminaryOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary for the owner chosen on the form, with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Seminary form.
        /// Request Flow: SeminaryController.SaveSeminary() -> SeminaryService.AddSeminaryAsync() -> ISeminaryRepository.AddSeminaryAsync().
        /// Validation Details: AcutisSeminaryDTOValidator ran before the action; a request without a user answers UnAuthorized before any data is written.
        /// Business Logic: Maps the procedure outcome: a positive id is Created with "Saved Successfully." and the id; -1 Conflict (name in use); -2 Conflict (Administrator
        /// e-mail in use); -3 UnprocessableEntity (stages do not fit the type); -6 UnprocessableEntity (owner not valid); anything else InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISeminaryRepository.AddSeminaryAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged on exception).
        /// </remarks>
        /// <param name="input">The owner, the seminary and its Administrator.</param>
        /// <returns>ResultArgs with the outcome and the new id.</returns>
        public async Task<ResultArgs> AddSeminaryAsync(AcutisSeminaryDTO input)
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
                    int outcome = await repository.AddSeminaryAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : outcome switch
                    {
                        AcutisSeminaryLimits.ResultNameExists => (ErrorCodes.Conflict, ParishAcutisMessages.SeminaryNameExists),
                        AcutisSeminaryLimits.ResultAdminEmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.SeminaryAdminEmailExists),
                        AcutisSeminaryLimits.ResultStagesInvalid => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryStagesInvalid),
                        AcutisSeminaryLimits.ResultOwnerInvalid => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryOwnerInvalid),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = outcome > 0 ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveSeminaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Edit Seminary form.
        /// Request Flow: SeminaryController.UpdateSeminary() -> SeminaryService.UpdateSeminaryAsync() -> ISeminaryRepository.UpdateSeminaryAsync().
        /// Validation Details: AcutisSeminaryUpdateDTOValidator ran before the action; a request without a user answers UnAuthorized before any data is written.
        /// Business Logic: Maps the procedure outcome: 1 Success with "Updated Successfully."; -1 Conflict (name in use); -3 UnprocessableEntity (stages do not fit); -4 NotFound;
        /// anything else InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISeminaryRepository.UpdateSeminaryAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged on exception).
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSeminaryAsync(AcutisSeminaryUpdateDTO input)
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
                    int outcome = await repository.UpdateSeminaryAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        AcutisSeminaryLimits.ResultDone => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AcutisSeminaryLimits.ResultNameExists => (ErrorCodes.Conflict, ParishAcutisMessages.SeminaryNameExists),
                        AcutisSeminaryLimits.ResultStagesInvalid => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryStagesInvalid),
                        AcutisSeminaryLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AcutisSeminaryLimits.ResultReligiousOwner => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryReligiousOwner),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateSeminaryFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Activates or deactivates a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list.
        /// Request Flow: SeminaryController.SetSeminaryStatus() -> SeminaryService.SetSeminaryStatusAsync() -> ISeminaryRepository.SetSeminaryStatusAsync().
        /// Validation Details: AcutisSeminaryStatusDTOValidator ran before the action; a request without a user answers UnAuthorized before any data is written.
        /// Business Logic: Maps the procedure outcome: 1 Success with "Updated Successfully."; -4 NotFound; anything else InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISeminaryRepository.SetSeminaryStatusAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged on exception).
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetSeminaryStatusAsync(AcutisSeminaryStatusDTO input)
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
                    int outcome = await repository.SetSeminaryStatusAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        AcutisSeminaryLimits.ResultDone => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AcutisSeminaryLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SetSeminaryStatusFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Moves a seminary to a new owner and records the transfer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Transfer Ownership form.
        /// Request Flow: SeminaryController.TransferSeminaryOwnership() -> SeminaryService.TransferSeminaryOwnershipAsync() -> ISeminaryRepository.TransferSeminaryOwnershipAsync().
        /// Validation Details: AcutisSeminaryTransferDTOValidator ran before the action; a request without a user answers UnAuthorized before any data is written.
        /// Business Logic: Maps the procedure outcome: 1 Success with "Updated Successfully."; -4 NotFound; -5 Conflict (already this owner); -6 UnprocessableEntity (owner not
        /// valid); anything else InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISeminaryRepository.TransferSeminaryOwnershipAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged on exception).
        /// </remarks>
        /// <param name="input">The seminary, the new owner, the reason and the effective date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> TransferSeminaryOwnershipAsync(AcutisSeminaryTransferDTO input)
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
                    int outcome = await repository.TransferSeminaryOwnershipAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        AcutisSeminaryLimits.ResultDone => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AcutisSeminaryLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AcutisSeminaryLimits.ResultSameOwner => (ErrorCodes.Conflict, ParishAcutisMessages.SeminarySameOwner),
                        AcutisSeminaryLimits.ResultOwnerInvalid => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryOwnerInvalid),
                        AcutisSeminaryLimits.ResultReligiousOwner => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryReligiousOwner),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.TransferSeminaryOwnershipFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
