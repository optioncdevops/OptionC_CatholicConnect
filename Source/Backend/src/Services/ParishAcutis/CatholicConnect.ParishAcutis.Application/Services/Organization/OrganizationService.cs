namespace CatholicConnect.ParishAcutis.Application.Services.Organization
{
    /// <summary>
    /// Business-logic implementation of IOrganizationService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Organizations and Organization Access Rights screens (the Donor and Event organisations of optionccom_ed), maps the procedure
    ///   outcomes (OrganizationSaveOutcome) to the catalog messages (OrganizationMessages, Donor's texts), stores and removes the logo files under this service's file
    ///   root (OrganizationFilePaths.LogoFolder) and logs failures.
    /// </summary>
    public class OrganizationService(IOrganizationRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<OrganizationService> logger): IOrganizationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organizations list (server-side paging, search and sort).
        /// Request Flow: OrganizationController.GetOrganizations() -> IOrganizationService.GetOrganizationListAsync() -> IOrganizationRepository.GetOrganizationListAsync().
        /// Validation Details: OrganizationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given (the validator owns the limits).
        /// Repository Interaction: Calls IOrganizationRepository.GetOrganizationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetOrganizationListAsync(OrganizationQueryDTO query)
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
                    result.ResultData = await repository.GetOrganizationListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetOrganizationsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the organisation form.
        /// Request Flow: OrganizationController.GetOrganization() -> IOrganizationService.GetOrganizationByIdAsync() -> IOrganizationRepository.GetOrganizationByIdAsync().
        /// Validation Details: The request must carry a user; the id must be positive.
        /// Business Logic: An unknown organisation answers NotFound with "No Record Found."; HasLogo is filled from the stored logo file name (dbo.Organizations.Logo).
        /// Repository Interaction: Calls IOrganizationRepository.GetOrganizationByIdAsync(), then IOrganizationRepository.GetLogoFileNameAsync() for a known organisation.
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs containing the organisation.</returns>
        public async Task<ResultArgs> GetOrganizationByIdAsync(int organizationId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (organizationId <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var organization = await repository.GetOrganizationByIdAsync(organizationId);
                    organization?.HasLogo = await repository.GetLogoFileNameAsync(organizationId) is not null;
                    result.StatusCode = organization is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = organization is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = organization;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetOrganizationFailed, organizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the states and countries of the organisation form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the State and Country selects with the lists of optionccom_ed.
        /// Request Flow: OrganizationController.GetOrganizationOptions() -> IOrganizationService.GetOrganizationOptionsAsync() -> IOrganizationRepository.GetOrganizationOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IOrganizationRepository.GetOrganizationOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the two lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOrganizationOptionsAsync()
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
                    result.ResultData = await repository.GetOrganizationOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetOrganizationOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the organisations whose Donor licence has not ended, with their access.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization Access Rights list (server-side paging, search and sort).
        /// Request Flow: OrganizationAccessRightController.GetOrganizationAccessRights() -> IOrganizationService.GetAccessRightListAsync() -> IOrganizationRepository.GetAccessRightListAsync().
        /// Validation Details: OrganizationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IOrganizationRepository.GetAccessRightListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAccessRightListAsync(OrganizationQueryDTO query)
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
                    result.ResultData = await repository.GetAccessRightListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetOrganizationAccessRightsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns an organisation's logo for the organisation form (signed-in user).
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the organisation form.
        /// Request Flow: OrganizationController.GetOrganizationLogo() -> IOrganizationService.GetOrganizationLogoAsync() -> IOrganizationService.GetPublicOrganizationLogoAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The same file as the public read, behind the Organizations right.
        /// Repository Interaction: Through GetPublicOrganizationLogoAsync.
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetOrganizationLogoAsync(int organizationId)
        {
            if (userContext.UserId <= 0)
            {
                return new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };
            }

            return await GetPublicOrganizationLogoAsync(organizationId);
        }

        /// <summary>
        /// Returns an organisation's logo without a signed-in user, for Donor's server.
        /// </summary>
        /// <remarks>
        /// Purpose: Donor shows the logos uploaded in the Acutis portal on its Subscribe page; its server fetches them here.
        /// Request Flow: OrganizationLogoController.GetOrganizationLogoImage() -> IOrganizationService.GetPublicOrganizationLogoAsync() -> IOrganizationRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The id must be positive.
        /// Business Logic: Only the image is returned (PNG or JPEG by the stored name), never a path or a file name; a missing file is logged and answers NotFound.
        /// Repository Interaction: Calls IOrganizationRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetPublicOrganizationLogoAsync(int organizationId)
        {
            var result = new ResultArgs();
            try
            {
                if (organizationId <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    string? fileName = await repository.GetLogoFileNameAsync(organizationId);
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(OrganizationFilePaths.LogoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.OrganizationLogoFileMissing, organizationId);
                    }

                    if (fileName is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(fileName), UserLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? UserFilePaths.PngContentType : UserFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.OrganizationLogoFailed, organizationId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an organisation with its first Admin account.
        /// </summary>
        /// <remarks>
        /// Purpose: The add of the organisation form.
        /// Request Flow: OrganizationController.SaveOrganization() -> IOrganizationService.AddOrganizationAsync() -> IOrganizationRepository.AddOrganizationAsync().
        /// Validation Details: OrganizationCreateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Outcome 1 Created "Saved Successfully." with the new id; 3 Conflict (e-mail of another organisation); 12 UnprocessableEntity (state or country).
        /// Repository Interaction: Calls IOrganizationRepository.AddOrganizationAsync().
        /// Response Details: Created; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError (an unknown outcome, or an exception, logged).
        /// </remarks>
        /// <param name="input">The organisation, its e-mail and the Admin password.</param>
        /// <returns>ResultArgs containing the outcome and the new id.</returns>
        public async Task<ResultArgs> AddOrganizationAsync(OrganizationCreateDTO input)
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
                    var saved = await repository.AddOrganizationAsync(input);
                    switch ((OrganizationSaveOutcome)saved.Outcome)
                    {
                        case OrganizationSaveOutcome.Saved:
                            result.ResultData = saved;
                            result.StatusCode = ErrorCodes.Created;
                            result.StatusMessage = ErrorMessages.SavedSuccessfully;
                            break;
                        case OrganizationSaveOutcome.EmailInUse:
                            result.StatusCode = ErrorCodes.Conflict;
                            result.StatusMessage = OrganizationMessages.EmailInUse;
                            break;
                        case OrganizationSaveOutcome.LookupInvalid:
                            result.StatusCode = ErrorCodes.UnprocessableEntity;
                            result.StatusMessage = OrganizationMessages.LookupInvalid;
                            break;
                        case OrganizationSaveOutcome.NotFound:
                        default:
                            result.StatusCode = ErrorCodes.InternalServerError;
                            result.StatusMessage = ErrorMessages.SaveFailed;
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.AddOrganizationFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit of the organisation form.
        /// Request Flow: OrganizationController.UpdateOrganization() -> IOrganizationService.UpdateOrganizationAsync() -> IOrganizationRepository.UpdateOrganizationAsync().
        /// Validation Details: OrganizationUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Outcome 1 Success "Updated Successfully."; 2 NotFound "No Record Found."; 12 UnprocessableEntity (state or country).
        /// Repository Interaction: Calls IOrganizationRepository.UpdateOrganizationAsync().
        /// Response Details: Success; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (an unknown outcome, or an exception, logged).
        /// </remarks>
        /// <param name="input">The organisation identifier and its columns.</param>
        /// <returns>ResultArgs with the outcome message.</returns>
        public async Task<ResultArgs> UpdateOrganizationAsync(OrganizationUpdateDTO input)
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
                    var saved = await repository.UpdateOrganizationAsync(input);
                    switch ((OrganizationSaveOutcome)saved.Outcome)
                    {
                        case OrganizationSaveOutcome.Saved:
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                            break;
                        case OrganizationSaveOutcome.NotFound:
                            result.StatusCode = ErrorCodes.NotFound;
                            result.StatusMessage = ErrorMessages.NoRecordFound;
                            break;
                        case OrganizationSaveOutcome.LookupInvalid:
                            result.StatusCode = ErrorCodes.UnprocessableEntity;
                            result.StatusMessage = OrganizationMessages.LookupInvalid;
                            break;
                        case OrganizationSaveOutcome.EmailInUse:
                        default:
                            result.StatusCode = ErrorCodes.InternalServerError;
                            result.StatusMessage = ErrorMessages.SaveFailed;
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveOrganizationFailed, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the Donor and Event access of a page of organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the Organization Access Rights page.
        /// Request Flow: OrganizationAccessRightController.SaveOrganizationAccessRights() -> IOrganizationService.SaveAccessRightsAsync() -> IOrganizationRepository.SaveAccessRightsAsync().
        /// Validation Details: OrganizationAccessDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only organisations whose licence has not ended change; the answer carries the number changed.
        /// Repository Interaction: Calls IOrganizationRepository.SaveAccessRightsAsync().
        /// Response Details: Success "Updated Successfully." with the outcome; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows to save.</param>
        /// <returns>ResultArgs containing the outcome and the rows changed.</returns>
        public async Task<ResultArgs> SaveAccessRightsAsync(OrganizationAccessDTO input)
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
                    result.ResultData = await repository.SaveAccessRightsAsync(input);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveOrganizationAccessRightsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the organisation form.
        /// Request Flow: OrganizationController.SaveOrganizationLogo() -> IOrganizationService.SaveOrganizationLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and IOrganizationRepository.SetLogoAsync().
        /// Validation Details: OrganizationLogoDTOValidator ran before the action (PNG or JPEG by content, at most 1 MB); the request must carry a user.
        /// Business Logic: The file is saved under OrganizationFilePaths.LogoFolder with a server-chosen name; the replaced file is removed; on an unknown organisation or a
        /// failure the new file is removed again.
        /// Repository Interaction: Calls IOrganizationRepository.SetLogoAsync().
        /// Response Details: Success "Updated Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the image.</param>
        /// <returns>ResultArgs with the outcome message.</returns>
        public async Task<ResultArgs> SaveOrganizationLogoAsync(OrganizationLogoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.Image is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishAcutisMessages.LogoRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, OrganizationFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SetLogoAsync(input.OrganizationId, storedName);
                    bool done = (OrganizationSaveOutcome)saved.Outcome == OrganizationSaveOutcome.Saved;
                    (result.StatusCode, result.StatusMessage) = done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = done ? saved.PreviousFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.OrganizationLogoFailed, input.OrganizationId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(OrganizationFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.LogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Logo of the organisation form.
        /// Request Flow: OrganizationController.DeleteOrganizationLogo() -> IOrganizationService.DeleteOrganizationLogoAsync() -> IOrganizationRepository.ClearLogoAsync().
        /// Validation Details: The request must carry a user; the id must be positive.
        /// Business Logic: The record is removed, then the file; a failed file removal is logged and the answer stays Deleted.
        /// Repository Interaction: Calls IOrganizationRepository.ClearLogoAsync().
        /// Response Details: Success "Deleted Successfully."; UnAuthorized; BadRequest; NotFound (no logo); InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>ResultArgs with the outcome message.</returns>
        public async Task<ResultArgs> DeleteOrganizationLogoAsync(int organizationId)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (organizationId <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var cleared = await repository.ClearLogoAsync(organizationId);
                    bool removed = (OrganizationSaveOutcome)cleared.Outcome == OrganizationSaveOutcome.Saved && cleared.PreviousFileName is not null;
                    (result.StatusCode, result.StatusMessage) = removed ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = removed ? cleared.PreviousFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.OrganizationLogoFailed, organizationId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(OrganizationFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.LogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
