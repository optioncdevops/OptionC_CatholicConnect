namespace CatholicConnect.Parish.Application.Services.Eucharist
{
    /// <summary>
    /// Business-logic implementation of IEucharistService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the holy eucharist register, maps the typed procedure outcomes to catalog messages and explicit status codes, reads the parish logo
    ///   of a certificate under the service file root, and logs failures; the parish and the caller are the token's, never values of the request.
    /// </summary>
    public class EucharistService(IEucharistRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<EucharistService> logger): IEucharistService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the holy eucharist register.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid (server-side paging, search, sort and date range).
        /// Request Flow: EucharistController.GetEucharists() -> EucharistService.GetEucharistListAsync() -> IEucharistRepository.GetEucharistListAsync().
        /// Validation Details: SacramentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; a caller of role 10 sees the own family's entries only (the legacy showed the whole parish to a read-only
        /// staff user and filtered parishioners by an id sent from the browser).
        /// Repository Interaction: Calls IEucharistRepository.GetEucharistListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetEucharistListAsync(SacramentQueryDTO query)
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
                    result.ResultData = await repository.GetEucharistListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetEucharistsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: EucharistController.GetEucharist() -> EucharistService.GetEucharistByIdAsync() -> IEucharistRepository.GetEucharistByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An entry of another parish (or of another family for a caller of role 10) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IEucharistRepository.GetEucharistByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        public async Task<ResultArgs> GetEucharistByIdAsync(int id)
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
                    var entry = await repository.GetEucharistByIdAsync(id);
                    result.StatusCode = entry is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = entry is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = entry;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetEucharistFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the defaults of the holy eucharist form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Eucharist Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: EucharistController.GetEucharistOptions() -> EucharistService.GetOptionsAsync() -> IEucharistRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish's own code setting and register prefix (the legacy form read the setting of parish 7).
        /// Repository Interaction: Calls IEucharistRepository.GetOptionsAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetEucharistOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the data of a holy eucharist certificate with the parish header and logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page (decision P29: printed by the browser; the legacy rendered an anonymous PDF into a public folder).
        /// Request Flow: EucharistController.GetEucharistCertificate() -> EucharistService.GetCertificateAsync() -> IEucharistRepository.GetCertificateAsync() and
        /// IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the entry with the scope of the edit form; adds the parish logo read under the service file root (a missing file is logged and the
        /// certificate printed without it) and the issue date; nothing is stored.
        /// Repository Interaction: Calls IEucharistRepository.GetCertificateAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetEucharistCertificateFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: EucharistController.SaveEucharist() -> EucharistService.AddEucharistAsync() -> IEucharistRepository.AddEucharistAsync().
        /// Validation Details: EucharistDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id; Conflict for a used code or a member who already has a holy eucharist entry;
        /// UnprocessableEntity for a missing typed code, a member not of the parish or a member with no baptism (P31); NotFound when the parish is gone). The code
        /// comes from the counter when the parish has automatic codes.
        /// Repository Interaction: Calls IEucharistRepository.AddEucharistAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddEucharistAsync(EucharistDTO input)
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
                    var saved = await repository.AddEucharistAsync(input);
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveEucharistFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: EucharistController.UpdateEucharist() -> EucharistService.UpdateEucharistAsync() -> IEucharistRepository.UpdateEucharistAsync().
        /// Validation Details: EucharistUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as for an add (the baptism rule is checked only when the member changes), and NotFound for an entry of another
        /// parish; the code never changes.
        /// Repository Interaction: Calls IEucharistRepository.UpdateEucharistAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateEucharistAsync(EucharistUpdateDTO input)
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
                    var saved = await repository.UpdateEucharistAsync(input);
                    (result.StatusCode, result.StatusMessage) = (SacramentSaveStatus)saved.Result == SacramentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((SacramentSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateEucharistFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: EucharistController.DeleteEucharist() -> EucharistService.DeleteEucharistAsync() -> IEucharistRepository.DeleteEucharistAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An entry of another parish is not found (the legacy deleted any entry of any parish by a bare id).
        /// Repository Interaction: Calls IEucharistRepository.DeleteEucharistAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteEucharistAsync(int id)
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
                    var deleted = await repository.DeleteEucharistAsync(id);
                    (result.StatusCode, result.StatusMessage) = (SacramentSaveStatus)deleted.Result == SacramentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess)
                        : MapRefusal((SacramentSaveStatus)deleted.Result, ErrorMessages.DeleteFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteEucharistFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the holy eucharist procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(SacramentSaveStatus status, string fallback)
        {
            return status switch
            {
                SacramentSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.EucharistCodeExists),
                SacramentSaveStatus.MemberTaken => (ErrorCodes.Conflict, ParishMessages.EucharistMemberTaken),
                SacramentSaveStatus.BaptismRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.BaptismRequired),
                SacramentSaveStatus.BaptismInUse => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.SameMember => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.EucharistCodeRequired),
                SacramentSaveStatus.MemberInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid),
                SacramentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SacramentSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
