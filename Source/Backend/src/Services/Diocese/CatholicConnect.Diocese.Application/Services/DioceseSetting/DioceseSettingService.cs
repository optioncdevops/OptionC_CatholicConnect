namespace CatholicConnect.Diocese.Application.Services.DioceseSetting
{
    /// <summary>
    /// Business-logic implementation of IDioceseSettingService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the General Settings page, stores and removes the banner, logo and signature files under the service file root, maps the
    ///   typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the diocese and the user are the signed-in user's.
    /// </summary>
    public class DioceseSettingService(IDioceseSettingRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<DioceseSettingService> logger): IDioceseSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the settings and the banners of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the General Settings page.
        /// Request Flow: DioceseSettingController.GetSetting() -> DioceseSettingService.GetSettingAsync() -> IDioceseSettingRepository.GetSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted diocese answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IDioceseSettingRepository.GetSettingAsync().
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetSettingFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the branding of the signed-in user's diocese: the logo image and the banner list.
        /// </summary>
        /// <remarks>
        /// Purpose: Let every page of the portal show the diocese logo (header, report prints) and banners (dashboard) without the General Settings right.
        /// Request Flow: DioceseBrandingController.GetBranding() -> DioceseSettingService.GetBrandingAsync() -> IDioceseSettingRepository.GetSettingAsync(), GetImageFilesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted diocese answers NotFound with "No Record Found.". The logo file is read from DioceseFilePaths.LogoFolder only when the diocese has
        /// one (HasLogo); a logo whose file is missing is logged (ImageFileMissing) and left out, so the header and prints simply show no logo. The banner list is the
        /// one of the settings (ids, names and positions, no stored file name).
        /// Repository Interaction: Calls IDioceseSettingRepository.GetSettingAsync() and, when the diocese has a logo, GetImageFilesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a DioceseBrandingResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the logo and the banners.</returns>
        public async Task<ResultArgs> GetBrandingAsync()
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
                    if (detail is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        string? name = detail.Setting.HasLogo ? (await repository.GetImageFilesAsync())?.LogoFileName : null;
                        byte[]? logo = name is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.LogoFolder, name);
                        if (name is not null && logo is null)
                        {
                            AppLogger.LogWarning(logger, null, DioceseLogMessages.ImageFileMissing, name, userContext.DioceseId);
                        }

                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new DioceseBrandingResult
                        {
                            Logo = logo,
                            LogoContentType = name is null || logo is null ? null : string.Equals(Path.GetExtension(name), DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DioceseFilePaths.PngContentType : DioceseFilePaths.JpegContentType,
                            Banners = detail.Banners
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetBrandingFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one banner of the diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banners on the General Settings page and on the dashboard; the browser never receives a path.
        /// Request Flow: DioceseSettingController.GetBanner() or DioceseBrandingController.GetBanner() -> DioceseSettingService.GetBannerAsync() -> IDioceseSettingRepository.GetBannerFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a banner of another diocese, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IDioceseSettingRepository.GetBannerFileAsync().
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
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.BannerFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.BannerFileMissing, bannerId, userContext.DioceseId);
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
                            ContentType = string.Equals(Path.GetExtension(file.StoredFileName), DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DioceseFilePaths.PngContentType : DioceseFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetBannerFailed, bannerId, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the diocese logo as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the General Settings page and, later, in the header.
        /// Request Flow: DioceseSettingController.GetLogo() -> DioceseSettingService.GetLogoAsync() -> IDioceseSettingRepository.GetImageFilesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a diocese without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IDioceseSettingRepository.GetImageFilesAsync().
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
                    var files = await repository.GetImageFilesAsync();
                    string? name = files?.LogoFileName;
                    byte[]? content = name is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.LogoFolder, name);
                    if (name is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.ImageFileMissing, name, userContext.DioceseId);
                    }

                    if (name is null || content is null)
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
                            ContentType = string.Equals(Path.GetExtension(name), DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DioceseFilePaths.PngContentType : DioceseFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetImageFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the digital signature as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the digital signature on the General Settings page.
        /// Request Flow: DioceseSettingController.GetSignature() -> DioceseSettingService.GetSignatureAsync() -> IDioceseSettingRepository.GetImageFilesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a diocese without a signature, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IDioceseSettingRepository.GetImageFilesAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetSignatureAsync()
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
                    var files = await repository.GetImageFilesAsync();
                    string? name = files?.SignatureFileName;
                    byte[]? content = name is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.SignatureFolder, name);
                    if (name is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.ImageFileMissing, name, userContext.DioceseId);
                    }

                    if (name is null || content is null)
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
                            ContentType = string.Equals(Path.GetExtension(name), DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DioceseFilePaths.PngContentType : DioceseFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetImageFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the time zone of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Time Zone field of General Settings.
        /// Request Flow: DioceseSettingController.GetTimeZone() -> DioceseSettingService.GetTimeZoneAsync() -> IDioceseSettingRepository.GetTimeZoneAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A diocese without a zone answers TimeZoneId null (nothing is assumed).
        /// Repository Interaction: Calls IDioceseSettingRepository.GetTimeZoneAsync().
        /// Response Details: ResultArgs with a DioceseTimeZoneResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the zone.</returns>
        public async Task<ResultArgs> GetTimeZoneAsync()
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
                    var zone = await repository.GetTimeZoneAsync();
                    if (zone is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = zone;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetTimeZoneFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded banner image and records it for the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner upload of the General Settings page.
        /// Request Flow: DioceseSettingController.SaveBanner() -> DioceseSettingService.AddBannerAsync() -> IFileHandlerService.SaveFileAsAsync() and IDioceseSettingRepository.AddBannerAsync().
        /// Validation Details: DioceseBannerDTOValidator ran before the action (PNG or JPEG, at most 2 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the banner folder, then records it; the file of a refused or failed insert is removed.
        /// Repository Interaction: Calls IDioceseSettingRepository.AddBannerAsync().
        /// Response Details: Created with the new id and "Saved Successfully."; UnAuthorized; NotFound; Conflict when the diocese already has the most banners allowed; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddBannerAsync(DioceseBannerDTO input)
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
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.ImageRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, DioceseFilePaths.BannerFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.AddBannerAsync(Path.GetFileName(input.Image.FileName), storedName);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (DioceseSettingSaveStatus)saved.Result switch
                    {
                        DioceseSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSettingSaveStatus.TooManyBanners => (ErrorCodes.Conflict, DioceseMessages.BannerLimitReached),
                        DioceseSettingSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    staleFile = saved.Result > 0 ? null : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveBannerFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.BannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.SettingFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the General Settings form.
        /// Request Flow: DioceseSettingController.SaveSetting() -> DioceseSettingService.SaveSettingAsync() -> IDioceseSettingRepository.SaveSettingAsync().
        /// Validation Details: DioceseSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound for a deleted diocese.
        /// Repository Interaction: Calls IDioceseSettingRepository.SaveSettingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSettingAsync(DioceseSettingDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (DioceseSettingSaveStatus)saved.Result switch
                    {
                        DioceseSettingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DioceseSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveSettingFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores an uploaded logo and records it for the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the General Settings page.
        /// Request Flow: DioceseSettingController.SaveLogo() -> DioceseSettingService.SaveLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and IDioceseSettingRepository.SaveLogoAsync().
        /// Validation Details: DioceseLogoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the logo folder, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IDioceseSettingRepository.SaveLogoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveLogoAsync(DioceseLogoDTO input)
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
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.ImageRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, DioceseFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SaveLogoAsync(storedName);
                    (result.StatusCode, result.StatusMessage) = (DioceseSettingSaveStatus)saved.Result switch
                    {
                        DioceseSettingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DioceseSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (DioceseSettingSaveStatus)saved.Result == DioceseSettingSaveStatus.Done ? saved.StoredFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveLogoFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.SettingFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Stores an uploaded digital signature and records it for the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The digital signature upload of the General Settings page.
        /// Request Flow: DioceseSettingController.SaveSignature() -> DioceseSettingService.SaveSignatureAsync() -> IFileHandlerService.SaveFileAsAsync() and IDioceseSettingRepository.SaveSignatureAsync().
        /// Validation Details: DioceseLogoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the signature folder, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IDioceseSettingRepository.SaveSignatureAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSignatureAsync(DioceseSignatureDTO input)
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
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.ImageRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, DioceseFilePaths.SignatureFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SaveSignatureAsync(storedName);
                    (result.StatusCode, result.StatusMessage) = (DioceseSettingSaveStatus)saved.Result switch
                    {
                        DioceseSettingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DioceseSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (DioceseSettingSaveStatus)saved.Result == DioceseSettingSaveStatus.Done ? saved.StoredFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveSignatureFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.SignatureFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.SettingFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Saves the time zone of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Time Zone field of General Settings.
        /// Request Flow: DioceseSettingController.SaveTimeZone() -> DioceseSettingService.SaveTimeZoneAsync() -> IDioceseSettingRepository.SaveTimeZoneAsync().
        /// Validation Details: The request must carry a user; the validator allows only the seven USA zones.
        /// Business Logic: Stores the IANA id; existing timestamps are never changed (they stay UTC).
        /// Repository Interaction: Calls IDioceseSettingRepository.SaveTimeZoneAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveTimeZoneAsync(DioceseTimeZoneDTO input)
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
                    var saved = await repository.SaveTimeZoneAsync(input);
                    (result.StatusCode, result.StatusMessage) = (DioceseSettingSaveStatus)saved.Result switch
                    {
                        DioceseSettingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DioceseSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveTimeZoneFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a banner of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a banner on the General Settings page.
        /// Request Flow: DioceseSettingController.DeleteBanner() -> DioceseSettingService.DeleteBannerAsync() -> IDioceseSettingRepository.DeleteBannerAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Deletes the row first, then the file it named; a file that cannot be removed is logged and does not fail the delete.
        /// Repository Interaction: Calls IDioceseSettingRepository.DeleteBannerAsync().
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
                    (result.StatusCode, result.StatusMessage) = (DioceseSettingSaveStatus)deleted.Result switch
                    {
                        DioceseSettingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        DioceseSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (DioceseSettingSaveStatus)deleted.Result == DioceseSettingSaveStatus.Done ? deleted.StoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteBannerFailed, bannerId, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.BannerFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.SettingFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Removes the logo of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove button of the logo card on the General Settings page.
        /// Request Flow: DioceseSettingController.DeleteLogo() -> DioceseSettingService.DeleteLogoAsync() -> IDioceseSettingRepository.DeleteLogoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears dbo.Diocese.LogoFileName first, then deletes the file it named from DioceseFilePaths.LogoFolder; a diocese without a logo answers NotFound; a file that cannot be removed is
        /// logged and does not fail the delete.
        /// Repository Interaction: Calls IDioceseSettingRepository.DeleteLogoAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteLogoAsync()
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
                    var deleted = await repository.DeleteLogoAsync();
                    bool removed = (DioceseSettingSaveStatus)deleted.Result == DioceseSettingSaveStatus.Done && deleted.StoredFileName is not null;
                    (result.StatusCode, result.StatusMessage) = (DioceseSettingSaveStatus)deleted.Result switch
                    {
                        DioceseSettingSaveStatus.Done when removed => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        DioceseSettingSaveStatus.Done or DioceseSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = removed ? deleted.StoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AdministrationLogMessages.DeleteLogoFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.SettingFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Removes the digital signature of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove button of the digital signature card on the General Settings page.
        /// Request Flow: DioceseSettingController.DeleteSignature() -> DioceseSettingService.DeleteSignatureAsync() -> IDioceseSettingRepository.DeleteSignatureAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears Diocese.DioceseSetting.SignatureFileName first, then deletes the file it named from DioceseFilePaths.SignatureFolder; a diocese without a digital signature answers NotFound; a file that cannot be removed is
        /// logged and does not fail the delete.
        /// Repository Interaction: Calls IDioceseSettingRepository.DeleteSignatureAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSignatureAsync()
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
                    var deleted = await repository.DeleteSignatureAsync();
                    bool removed = (DioceseSettingSaveStatus)deleted.Result == DioceseSettingSaveStatus.Done && deleted.StoredFileName is not null;
                    (result.StatusCode, result.StatusMessage) = (DioceseSettingSaveStatus)deleted.Result switch
                    {
                        DioceseSettingSaveStatus.Done when removed => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        DioceseSettingSaveStatus.Done or DioceseSettingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseSettingSaveStatus.TooManyBanners => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = removed ? deleted.StoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AdministrationLogMessages.DeleteSignatureFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.SignatureFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.SettingFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
