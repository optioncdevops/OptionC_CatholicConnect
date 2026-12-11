namespace CatholicConnect.DPCommon.Application.Services.Institution
{
    /// <summary>
    /// Business-logic implementation of IInstitutionService for the DPCommon library (the institution register of the Diocese portal, phase IN0).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Institutions pages, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the
    ///   diocese and the user come from the token.
    /// - After an institution with an Admin is created, hands it to IInstitutionInvitationService (the Admin's Institution portal account and invitation, phase IN2).
    /// </summary>
    public class InstitutionService(IInstitutionRepository repository, IInstitutionInvitationService invitationService, UserContextData userContext, ILogger<InstitutionService> logger): IInstitutionService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institutions of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions list (server-side paging, search, sort and filters).
        /// Request Flow: InstitutionController.GetInstitutions() -> InstitutionService.GetListAsync() -> IInstitutionRepository.GetListAsync().
        /// Validation Details: InstitutionQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; every owner kind of the diocese is listed (decision IN6).
        /// Repository Interaction: Calls IInstitutionRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort, owner kind, type and status filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(InstitutionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one institution of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institution Details page and the Edit Institution form.
        /// Request Flow: InstitutionController.GetInstitution() -> InstitutionService.GetByIdAsync() -> IInstitutionRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: An institution of another diocese answers NotFound.
        /// Repository Interaction: Calls IInstitutionRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the institution; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs containing the institution.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var institution = await repository.GetByIdAsync(id);
                    result.StatusCode = institution is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = institution is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = institution;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the institution forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type and Parish selects of the form and the filters of the list.
        /// Request Flow: InstitutionController.GetInstitutionOptions() -> InstitutionService.GetOptionsAsync() -> IInstitutionRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: None beyond the scope.
        /// Repository Interaction: Calls IInstitutionRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the live institutions of the diocese whose name is the same as or similar to a name.
        /// </summary>
        /// <remarks>
        /// Purpose: The similar-name warning under the Name field of the institution form (decision IN26).
        /// Request Flow: InstitutionController.GetSimilarInstitutions() -> InstitutionService.GetSimilarAsync() -> IInstitutionRepository.GetSimilarAsync().
        /// Validation Details: InstitutionSimilarQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A warning only; an exact name is refused on save (-99).
        /// Repository Interaction: Calls IInstitutionRepository.GetSimilarAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the institutions; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The name and the institution being edited.</param>
        /// <returns>ResultArgs containing the institutions.</returns>
        public async Task<ResultArgs> GetSimilarAsync(InstitutionSimilarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetSimilarAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetSimilarInstitutionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the current Admins of an institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Administrators tab of the Institution Details page.
        /// Request Flow: InstitutionController.GetInstitutionAdministrators() -> InstitutionService.GetAdministratorsAsync() -> IInstitutionRepository.GetAdministratorsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: An institution of another diocese gives an empty list.
        /// Repository Interaction: Calls IInstitutionRepository.GetAdministratorsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the Admins; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs containing the Admins.</returns>
        public async Task<ResultArgs> GetAdministratorsAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetAdministratorsAsync(id);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionAdministratorsFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institution with its starter job roles and its first Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Institution page.
        /// Request Flow: InstitutionController.SaveInstitution() -> InstitutionService.AddAsync() -> IInstitutionRepository.AddAsync().
        /// Validation Details: InstitutionDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A new identifier is Created; -3 here means the owner kind is not 1 or 4; other refusals are mapped by MapRefusal. When the form named an Admin
        /// e-mail, the saved institution is handed to IInstitutionInvitationService.InviteAdminAsync (decision IN8, phase IN2): it never throws and never changes the answer.
        /// Repository Interaction: Calls IInstitutionRepository.AddAsync(); IInstitutionInvitationService.InviteAdminAsync() after a successful save with an Admin.
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The owner fields and the first Admin.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(InstitutionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.AddAsync(input);
                    if (saved > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved;
                        if (!string.IsNullOrWhiteSpace(input.AdminEmail))
                        {
                            await invitationService.InviteAdminAsync(saved);
                        }
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = (InstitutionOutcome)saved == InstitutionOutcome.NotOwned ? (ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionOwnerInvalid) : MapRefusal((InstitutionOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveInstitutionFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the owner fields of an institution the diocese owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Institution page.
        /// Request Flow: InstitutionController.UpdateInstitution() -> InstitutionService.UpdateAsync() -> IInstitutionRepository.UpdateAsync().
        /// Validation Details: InstitutionUpdateDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Updated; a refusal is mapped by MapRefusal (an institution of a parish or congregation is Forbidden, decision IN6).
        /// Repository Interaction: Calls IInstitutionRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The institution and its owner fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(InstitutionUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (InstitutionOutcome)await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == InstitutionOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateInstitutionFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Closes an institution the diocese owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Close Institution dialog (decision IN21).
        /// Request Flow: InstitutionController.CloseInstitution() -> InstitutionService.CloseAsync() -> IInstitutionRepository.CloseAsync().
        /// Validation Details: InstitutionCloseDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is "Closed Successfully."; -9 means already closed; other refusals are mapped by MapRefusal.
        /// Repository Interaction: Calls IInstitutionRepository.CloseAsync().
        /// Response Details: Success with "Closed Successfully."; UnAuthorized; BadRequest; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The institution, the date and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CloseAsync(InstitutionCloseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (InstitutionOutcome)await repository.CloseAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == InstitutionOutcome.Done ? (ErrorCodes.Success, DPCommonMessages.InstitutionClosed) : outcome == InstitutionOutcome.CloseStateInvalid ? (ErrorCodes.Conflict, DPCommonMessages.InstitutionAlreadyClosed) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.CloseInstitutionFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Reopens a closed institution the diocese owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reopen action of the Institution Details page.
        /// Request Flow: InstitutionController.ReopenInstitution() -> InstitutionService.ReopenAsync() -> IInstitutionRepository.ReopenAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: 1 is "Reopened Successfully."; -9 means not closed; other refusals are mapped by MapRefusal.
        /// Repository Interaction: Calls IInstitutionRepository.ReopenAsync().
        /// Response Details: Success with "Reopened Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReopenAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (InstitutionOutcome)await repository.ReopenAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == InstitutionOutcome.Done ? (ErrorCodes.Success, DPCommonMessages.InstitutionReopened) : outcome == InstitutionOutcome.CloseStateInvalid ? (ErrorCodes.Conflict, DPCommonMessages.InstitutionNotClosed) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.ReopenInstitutionFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an institution the diocese owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Institutions list.
        /// Request Flow: InstitutionController.DeleteInstitution() -> InstitutionService.DeleteAsync() -> IInstitutionRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: An institution with current staff other than its Admin is Conflict (-4); NotFound and NotOwned are mapped by MapRefusal; any other result is "Failed To Delete Record."
        /// Repository Interaction: Calls IInstitutionRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (InstitutionOutcome)await repository.DeleteAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == InstitutionOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : outcome is InstitutionOutcome.NotFound or InstitutionOutcome.NotOwned or InstitutionOutcome.HasStaff ? MapRefusal(outcome) : (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteInstitutionFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the institution procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(InstitutionOutcome outcome)
        {
            return outcome switch
            {
                InstitutionOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                InstitutionOutcome.NotOwned => (ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned),
                InstitutionOutcome.HasStaff => (ErrorCodes.Conflict, DPCommonMessages.InstitutionHasStaff),
                InstitutionOutcome.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionParishInvalid),
                InstitutionOutcome.TypeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionTypeInvalid),
                InstitutionOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.InstitutionClosedBeforeEstablished),
                InstitutionOutcome.RecognitionMissing => (ErrorCodes.BadRequest, DPCommonMessages.InstitutionRecognitionRequired),
                InstitutionOutcome.AdminNameMissing => (ErrorCodes.BadRequest, DPCommonMessages.InstitutionAdminNameRequired),
                InstitutionOutcome.NameExists => (ErrorCodes.Conflict, DPCommonMessages.InstitutionNameExists),
                InstitutionOutcome.CongregationNotPresent => (ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionCongregationNotPresent),
                InstitutionOutcome.CloseStateInvalid => (ErrorCodes.Conflict, DPCommonMessages.InstitutionAlreadyClosed),
                InstitutionOutcome.NoPortalAccess => (ErrorCodes.Conflict, DPCommonMessages.InstitutionAdminNoAccess),
                InstitutionOutcome.AdminIsStaff => (ErrorCodes.Conflict, DPCommonMessages.InstitutionAdminIsStaff),
                InstitutionOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
