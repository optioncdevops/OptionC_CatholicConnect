namespace CatholicConnect.Parish.Application.Services.Baptism
{
    /// <summary>
    /// Business-logic implementation of IBaptismService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the baptism register, maps the typed procedure outcomes to catalog messages and explicit status codes, reads the parish logo
    ///   of a certificate under the service file root, and logs failures; the parish and the caller are the token's, never values of the request.
    /// </summary>
    public class BaptismService(IBaptismRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<BaptismService> logger): IBaptismService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the baptism register.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid (server-side paging, search, sort and date range).
        /// Request Flow: BaptismController.GetBaptisms() -> BaptismService.GetBaptismListAsync() -> IBaptismRepository.GetBaptismListAsync().
        /// Validation Details: SacramentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; a caller of role 10 sees the own family's entries only (the legacy showed the whole parish to a read-only
        /// staff user and filtered parishioners by an id sent from the browser).
        /// Repository Interaction: Calls IBaptismRepository.GetBaptismListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetBaptismListAsync(SacramentQueryDTO query)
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
                    result.ResultData = await repository.GetBaptismListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaptismsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: BaptismController.GetBaptism() -> BaptismService.GetBaptismByIdAsync() -> IBaptismRepository.GetBaptismByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An entry of another parish (or of another family for a caller of role 10) answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IBaptismRepository.GetBaptismByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        public async Task<ResultArgs> GetBaptismByIdAsync(int id)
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
                    var baptism = await repository.GetBaptismByIdAsync(id);
                    result.StatusCode = baptism is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = baptism is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = baptism;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaptismFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the defaults of the baptism form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Baptism Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: BaptismController.GetBaptismOptions() -> BaptismService.GetOptionsAsync() -> IBaptismRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish's own code setting (the legacy eucharist form read parish 7's).
        /// Repository Interaction: Calls IBaptismRepository.GetOptionsAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaptismOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the data of a baptism certificate with the parish header and logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page (decision P29: printed by the browser; the legacy rendered an anonymous PDF into a public folder).
        /// Request Flow: BaptismController.GetBaptismCertificate() -> BaptismService.GetCertificateAsync() -> IBaptismRepository.GetCertificateAsync() and
        /// IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the entry with the scope of the edit form; adds the parish logo read under the service file root (a missing file is logged and the
        /// certificate printed without it) and the issue date; nothing is stored.
        /// Repository Interaction: Calls IBaptismRepository.GetCertificateAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBaptismCertificateFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: BaptismController.SaveBaptism() -> BaptismService.AddBaptismAsync() -> IBaptismRepository.AddBaptismAsync().
        /// Validation Details: BaptismDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id; Conflict for a used code or a member who already has a baptism; UnprocessableEntity
        /// for a missing typed code or a member not of the parish; NotFound when the parish is gone). The code comes from the counter when the parish has automatic codes.
        /// Repository Interaction: Calls IBaptismRepository.AddBaptismAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddBaptismAsync(BaptismDTO input)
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
                    var saved = await repository.AddBaptismAsync(input);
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveBaptismFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: BaptismController.UpdateBaptism() -> BaptismService.UpdateBaptismAsync() -> IBaptismRepository.UpdateBaptismAsync().
        /// Validation Details: BaptismUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as for an add, NotFound for an entry of another parish, and Conflict when the entry would leave a member who
        /// has a later sacrament entry (P31); the code never changes.
        /// Repository Interaction: Calls IBaptismRepository.UpdateBaptismAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateBaptismAsync(BaptismUpdateDTO input)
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
                    var saved = await repository.UpdateBaptismAsync(input);
                    (result.StatusCode, result.StatusMessage) = (SacramentSaveStatus)saved.Result == SacramentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((SacramentSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateBaptismFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: BaptismController.DeleteBaptism() -> BaptismService.DeleteBaptismAsync() -> IBaptismRepository.DeleteBaptismAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An entry of another parish is not found (the legacy deleted any entry by a bare id through an anonymous API); the baptism of a member with a
        /// live eucharist, confirmation or matrimony entry stays (Conflict, P31).
        /// Repository Interaction: Calls IBaptismRepository.DeleteBaptismAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteBaptismAsync(int id)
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
                    var deleted = await repository.DeleteBaptismAsync(id);
                    (result.StatusCode, result.StatusMessage) = (SacramentSaveStatus)deleted.Result == SacramentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess)
                        : MapRefusal((SacramentSaveStatus)deleted.Result, ErrorMessages.DeleteFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteBaptismFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the baptism procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(SacramentSaveStatus status, string fallback)
        {
            return status switch
            {
                SacramentSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.BaptismCodeExists),
                SacramentSaveStatus.MemberTaken => (ErrorCodes.Conflict, ParishMessages.BaptismMemberTaken),
                SacramentSaveStatus.BaptismInUse => (ErrorCodes.Conflict, ParishMessages.BaptismInUse),
                SacramentSaveStatus.BaptismRequired => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.SameMember => (ErrorCodes.InternalServerError, fallback),
                SacramentSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.BaptismCodeRequired),
                SacramentSaveStatus.MemberInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid),
                SacramentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SacramentSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
