namespace CatholicConnect.Parish.Application.Services.ParishSetting
{
    /// <summary>
    /// Business-logic implementation of IParishSettingService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the General Settings page, stores and removes the banner files under the service file root, maps the typed
    ///   procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish and the user are the signed-in user's.
    /// </summary>
    public class ParishSettingService(IParishSettingRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ParishSettingService> logger): IParishSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the settings and the banners of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the General Settings page.
        /// Request Flow: ParishSettingController.GetSetting() -> ParishSettingService.GetSettingAsync() -> IParishSettingRepository.GetSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IParishSettingRepository.GetSettingAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the settings; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings and banners.</returns>
        public async Task<ResultArgs> GetSettingAsync()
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
                    var detail = await repository.GetSettingAsync();
                    result.StatusCode = detail is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = detail is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSettingFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one banner of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banners on the General Settings page (and later the dashboard); the browser never receives a path.
        /// Request Flow: ParishSettingController.GetBanner() -> ParishSettingService.GetBannerAsync() -> IParishSettingRepository.GetBannerFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a banner of another parish, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IParishSettingRepository.GetBannerFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetBannerAsync(int bannerId)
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
                    var file = await repository.GetBannerFileAsync(bannerId);
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.BannerFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.BannerFileMissing, bannerId, userContext.ParishId);
                    }

                    if (file is null || content is null)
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
                            ContentType = string.Equals(Path.GetExtension(file.StoredFileName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetBannerFailed, bannerId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded banner image and records it for the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner upload of the General Settings page.
        /// Request Flow: ParishSettingController.SaveBanner() -> ParishSettingService.AddBannerAsync() -> IFileHandlerService.SaveFileAsAsync() and IParishSettingRepository.AddBannerAsync().
        /// Validation Details: BannerDTOValidator ran before the action (PNG or JPEG, at most 2 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the banner folder, then records it; the file of a refused or failed insert is removed.
        /// Repository Interaction: Calls IParishSettingRepository.AddBannerAsync().
        /// Response Details: Created with the new id and "Saved Successfully."; UnAuthorized; NotFound; Conflict when the parish already has the most banners allowed; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddBannerAsync(BannerDTO input)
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
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.BannerRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, ParishFilePaths.BannerFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.AddBannerAsync(Path.GetFileName(input.Image.FileName), storedName);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ParishSettingSaveStatus)saved.Result switch
                    {
                        ParishSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSettingSaveStatus.TooManyBanners => (ErrorCodes.Conflict, ParishMessages.BannerLimitReached),
                        ParishSettingSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    staleFile = saved.Result > 0 ? null : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveBannerFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.BannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.BannerCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the General Settings form.
        /// Request Flow: ParishSettingController.SaveSetting() -> ParishSettingService.SaveSettingAsync() -> IParishSettingRepository.SaveSettingAsync().
        /// Validation Details: ParishSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound for a deleted parish.
        /// Repository Interaction: Calls IParishSettingRepository.SaveSettingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSettingAsync(ParishSettingDTO input)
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
                    var saved = await repository.SaveSettingAsync(input);
                    (result.StatusCode, result.StatusMessage) = (ParishSettingSaveStatus)saved.Result switch
                    {
                        ParishSettingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ParishSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSettingFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a banner of the parish and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a banner on the General Settings page.
        /// Request Flow: ParishSettingController.DeleteBanner() -> ParishSettingService.DeleteBannerAsync() -> IParishSettingRepository.DeleteBannerAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Deletes the row first, then the file it named; a file that cannot be removed is logged and does not fail the delete.
        /// Repository Interaction: Calls IParishSettingRepository.DeleteBannerAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteBannerAsync(int bannerId)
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
                else
                {
                    var deleted = await repository.DeleteBannerAsync(bannerId);
                    (result.StatusCode, result.StatusMessage) = (ParishSettingSaveStatus)deleted.Result switch
                    {
                        ParishSettingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ParishSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (ParishSettingSaveStatus)deleted.Result == ParishSettingSaveStatus.Done ? deleted.StoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteBannerFailed, bannerId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.BannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.BannerCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
