namespace CatholicConnect.Parish.Application.Services.ParishProfile
{
    /// <summary>
    /// Business-logic implementation of IParishProfileService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Parish profile pages, stores and removes the logo files under the service file root, maps the typed procedure
    ///   outcomes to catalog messages and explicit status codes, and logs failures; the parish is the signed-in user's.
    /// </summary>
    public class ParishProfileService(IParishProfileRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILegacySyncQueueService legacySyncQueue, ILogger<ParishProfileService> logger): IParishProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the parish of the signed-in user with its clergy, mission parishes office timings, mass schedule, ministries and staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish page and the edit form.
        /// Request Flow: ParishProfileController.GetProfile() -> ParishProfileService.GetProfileAsync() -> IParishProfileRepository.GetProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that is gone answers NotFound with "No Record Found.". The parish notes are internal to the parish staff: a parishioner of
        /// role 10 (ParishRoleIds.Member, Read Only on the Parish page since script 148) gets the profile with Notes blanked.
        /// Repository Interaction: Calls IParishProfileRepository.GetProfileAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the profile.</returns>
        public async Task<ResultArgs> GetProfileAsync()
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
                    var profile = await repository.GetProfileAsync();
                    if (profile is not null && userContext.RoleId == ParishRoleIds.Member)
                    {
                        profile.Parish.Notes = null;
                    }

                    result.StatusCode = profile is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = profile is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = profile;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishProfileFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate, Pastor, clergy, Country and State selects.
        /// Request Flow: ParishProfileController.GetOptions() -> ParishProfileService.GetOptionsAsync() -> IParishProfileRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IParishProfileRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the Parish page and the edit form; the browser never receives a path.
        /// Request Flow: ParishProfileController.GetLogo() -> ParishProfileService.GetLogoAsync() -> IParishProfileRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a parish without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IParishProfileRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetLogoAsync()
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
                    string? fileName = await repository.GetLogoFileNameAsync();
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.LogoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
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
                            ContentType = string.Equals(Path.GetExtension(fileName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetLogoFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the current pastor and clergy of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Our Pastors page.
        /// Request Flow: ParishProfileController.GetPastors() -> ParishProfileService.GetPastorsAsync() -> IParishProfileRepository.GetPastorsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded list returned whole; the history of past pastors is deferred.
        /// Repository Interaction: Calls IParishProfileRepository.GetPastorsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the clergy; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the clergy.</returns>
        public async Task<ResultArgs> GetPastorsAsync()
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
                    result.ResultData = await repository.GetPastorsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPastorsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the cluster of the parish with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only Cluster card of the Parish page.
        /// Request Flow: ParishProfileController.GetParishCluster() -> ParishProfileService.GetClusterAsync() -> IParishProfileRepository.GetClusterAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish in no cluster is a normal answer (Cluster null); clusters are kept by the Diocese portal.
        /// Repository Interaction: Calls IParishProfileRepository.GetClusterAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the card; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the cluster card.</returns>
        public async Task<ResultArgs> GetClusterAsync()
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
                    result.ResultData = await repository.GetClusterAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishClusterFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pastor history of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor History grid of the Parish page.
        /// Request Flow: ParishProfileController.GetPastorHistory() -> ParishProfileService.GetPastorHistoryAsync() -> IParishProfileRepository.GetPastorHistoryAsync().
        /// Validation Details: PastorHistoryQueryDTOValidator ran before the action; a request without a user is refused.
        /// Business Logic: Passes the paging values on as they arrive (the validator owns the ranges); the parish is UserContextData.ParishId.
        /// Repository Interaction: Calls IParishProfileRepository.GetPastorHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing a PagedResult of PastorHistoryResult.</returns>
        public async Task<ResultArgs> GetPastorHistoryAsync(PastorHistoryQueryDTO query)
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
                    result.ResultData = await repository.GetPastorHistoryAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPastorHistoryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the profile of the signed-in user's parish, with a new or removed logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: ParishProfileController.UpdateParish() -> ParishProfileService.UpdateParishAsync() -> IFileHandlerService.SaveFileAsAsync() and IParishProfileRepository.UpdateParishAsync().
        /// Validation Details: ParishProfileUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). Stores a new logo under a server-chosen name before the save, maps the procedure outcome (Success "Updated Successfully.", NotFound, Conflict for the e-mail,
        /// UnprocessableEntity for the vicariate, the state or the clergy: not valid, a person in two lists, the parish priest also in a list) and removes the previous logo after a successful replacement or removal, or the new file after a failure.
        /// After Done, the parish is queued for the background worker of the Diocese API, which writes the new values over its legacy parish (owner decisions
        /// O17 and O18; this API holds no legacy key); queueing never changes this answer.
        /// Repository Interaction: Calls IParishProfileRepository.UpdateParishAsync(); after an update, ILegacySyncQueueService.EnqueueAsync(LegacySyncKind.Parish).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateParishAsync(ParishProfileUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? logoName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.History = ConversionHelper.ToSafeRichText(input.History);
                    if (input.Logo is { Length: > 0 })
                    {
                        logoName = await fileHandler.SaveFileAsAsync(input.Logo, ParishFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Logo.FileName).ToLowerInvariant()}");
                    }

                    var saved = await repository.UpdateParishAsync(input, logoName);
                    (result.StatusCode, result.StatusMessage) = (ParishSaveStatus)saved.Result switch
                    {
                        ParishSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ParishSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.ParishEmailExists),
                        ParishSaveStatus.VicariateInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ParishVicariateInvalid),
                        ParishSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                        ParishSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                        ParishSaveStatus.ClergyInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ParishClergyInvalid),
                        ParishSaveStatus.ClergyInTwoLists => (ErrorCodes.UnprocessableEntity, ParishMessages.ClergyDuplicate),
                        ParishSaveStatus.ParishPriestInClergy => (ErrorCodes.UnprocessableEntity, ParishMessages.ParishPriestInClergy),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (ParishSaveStatus)saved.Result == ParishSaveStatus.Done ? saved.PreviousLogoFileName : logoName;
                    if ((ParishSaveStatus)saved.Result == ParishSaveStatus.Done)
                    {
                        _ = await legacySyncQueue.EnqueueAsync(LegacySyncKind.Parish, userContext.ParishId);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateParishProfileFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = logoName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.LogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods
    }
}
