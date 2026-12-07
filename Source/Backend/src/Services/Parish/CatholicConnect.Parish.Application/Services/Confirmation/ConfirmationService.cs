namespace CatholicConnect.Parish.Application.Services.Confirmation
{
    /// <summary>
    /// Business-logic implementation of IConfirmationService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the confirmation register, maps the typed procedure outcomes to catalog messages and explicit status codes, reads the parish logo
    ///   of a certificate under the service file root, and logs failures; the parish and the caller are the token's, never values of the request.
    /// </summary>
    public class ConfirmationService(IConfirmationRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ConfirmationService> logger): IConfirmationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the confirmation register.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid (server-side paging, search, sort and date range).
        /// Request Flow: ConfirmationController.GetConfirmations() -> ConfirmationService.GetConfirmationListAsync() -> IConfirmationRepository.GetConfirmationListAsync().
        /// Validation Details: SacramentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; a caller of role 10 sees the own family's entries only (the legacy showed the whole parish to a read-only
        /// staff user and filtered parishioners by an id sent from the browser).
        /// Repository Interaction: Calls IConfirmationRepository.GetConfirmationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetConfirmationListAsync(SacramentQueryDTO query)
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
                    result.ResultData = await repository.GetConfirmationListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConfirmationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ConfirmationController.GetConfirmation() -> ConfirmationService.GetConfirmationByIdAsync() -> IConfirmationRepository.GetConfirmationByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An entry of another parish (or of another family for a caller of role 10) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IConfirmationRepository.GetConfirmationByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        public async Task<ResultArgs> GetConfirmationByIdAsync(int id)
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
                    var entry = await repository.GetConfirmationByIdAsync(id);
                    result.StatusCode = entry is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = entry is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = entry;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConfirmationFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the defaults of the confirmation form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Confirmation Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: ConfirmationController.GetConfirmationOptions() -> ConfirmationService.GetOptionsAsync() -> IConfirmationRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish's own code setting and register prefix (the legacy confirmation code was checked against every parish).
        /// Repository Interaction: Calls IConfirmationRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the defaults; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the defaults.</returns>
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConfirmationOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the data of a confirmation certificate with the parish header and logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page (decision P29: printed by the browser; the legacy rendered an anonymous PDF into a public folder).
        /// Request Flow: ConfirmationController.GetConfirmationCertificate() -> ConfirmationService.GetCertificateAsync() -> IConfirmationRepository.GetCertificateAsync() and
        /// IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the entry with the scope of the edit form; adds the parish logo read under the service file root (a missing file is logged and the
        /// certificate printed without it) and the issue date; nothing is stored.
        /// Repository Interaction: Calls IConfirmationRepository.GetCertificateAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the certificate data; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the certificate data.</returns>
        public async Task<ResultArgs> GetCertificateAsync(int id)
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
                    var certificate = await repository.GetCertificateAsync(id);
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        if (!await fileHandler.AttachLogoAsync(certificate.Parish))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
                        }

                        if (!await fileHandler.AttachPastorSignatureAsync(certificate.Parish))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.PastorSignatureFileMissing, userContext.ParishId);
                        }

                        certificate.IssuedOn = DateTime.UtcNow.Date;
                        result.ResultData = certificate;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConfirmationCertificateFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: ConfirmationController.SaveConfirmation() -> ConfirmationService.AddConfirmationAsync() -> IConfirmationRepository.AddConfirmationAsync().
        /// Validation Details: ConfirmationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id; Conflict for a used code or a member who already has a confirmation entry;
        /// UnprocessableEntity for a missing typed code, a member not of the parish or a member with no baptism (P31); NotFound when the parish is gone). The code
        /// comes from the counter when the parish has automatic codes.
        /// Repository Interaction: Calls IConfirmationRepository.AddConfirmationAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddConfirmationAsync(ConfirmationDTO input)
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
                    var saved = await repository.AddConfirmationAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((SacramentSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveConfirmationFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: ConfirmationController.UpdateConfirmation() -> ConfirmationService.UpdateConfirmationAsync() -> IConfirmationRepository.UpdateConfirmationAsync().
        /// Validation Details: ConfirmationUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as for an add (the baptism rule is checked only when the member changes), and NotFound for an entry of another
        /// parish; the code never changes.
        /// Repository Interaction: Calls IConfirmationRepository.UpdateConfirmationAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateConfirmationAsync(ConfirmationUpdateDTO input)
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
                    var saved = await repository.UpdateConfirmationAsync(input);
                    (result.StatusCode, result.StatusMessage) = (SacramentSaveStatus)saved.Result == SacramentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((SacramentSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateConfirmationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ConfirmationController.DeleteConfirmation() -> ConfirmationService.DeleteConfirmationAsync() -> IConfirmationRepository.DeleteConfirmationAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An entry of another parish is not found (the legacy deleted any entry by a bare id through an anonymous API).
        /// Repository Interaction: Calls IConfirmationRepository.DeleteConfirmationAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteConfirmationAsync(int id)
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
                    var deleted = await repository.DeleteConfirmationAsync(id);
                    (result.StatusCode, result.StatusMessage) = (SacramentSaveStatus)deleted.Result == SacramentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess)
                        : MapRefusal((SacramentSaveStatus)deleted.Result, ErrorMessages.DeleteFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteConfirmationFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the confirmation procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(SacramentSaveStatus status, string fallback)
        {
            return status switch
            {
                SacramentSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.ConfirmationCodeExists),
                SacramentSaveStatus.MemberTaken => (ErrorCodes.Conflict, ParishMessages.ConfirmationMemberTaken),
                SacramentSaveStatus.BaptismRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.BaptismRequired),
                SacramentSaveStatus.BaptismInUse => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.SameMember => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.ConfirmationCodeRequired),
                SacramentSaveStatus.MemberInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid),
                SacramentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SacramentSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
