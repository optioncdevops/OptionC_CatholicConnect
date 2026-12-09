namespace CatholicConnect.Institution.Application.Services.Institution
{
    /// <summary>
    /// Business-logic implementation of IInstitutionService for the Institution microservice (Institution Profile, decision IN22, Institutions phase IN3).
    /// Service Responsibility:
    /// - Reads and saves the institution of the token through IInstitutionRepository, stores a new logo under a server-chosen name in InstitutionFilePaths.LogoFolder (below the
    ///   service's ApplicationFilePath:Doc_BasePath) before the save, removes the replaced, removed or unused logo afterwards, serves the logo only through its row, and owns
    ///   every ResultArgs.
    /// </summary>
    public class InstitutionService(IInstitutionRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<InstitutionService> logger): IInstitutionService
    {
        #region GET Methods

        /// <summary>
        /// Returns the institution of the token: the owner fields (read only), the institution's own fields and the supporting parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institution Profile page.
        /// Request Flow: InstitutionController.GetInstitutionProfile() -> InstitutionService.GetProfileAsync() -> IInstitutionRepository.GetProfileAsync().
        /// Validation Details: The token must carry an account and an institution; FeatureAccessFilter (Institution Profile) checked the right.
        /// Business Logic: A deleted institution answers NotFound.
        /// Repository Interaction: Calls IInstitutionRepository.GetProfileAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an InstitutionDetailResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing an InstitutionDetailResult.</returns>
        public async Task<ResultArgs> GetProfileAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var profile = await repository.GetProfileAsync();
                    result.StatusCode = profile is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = profile is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = profile;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionProfileLogMessages.GetProfileFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the countries and states of the profile form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Country and State selects of the Institution Profile form.
        /// Request Flow: InstitutionController.GetInstitutionOptions() -> InstitutionService.GetOptionsAsync() -> IInstitutionRepository.GetOptionsAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: The shared reference lists dbo.Country / dbo.State, active rows.
        /// Repository Interaction: Calls IInstitutionRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an InstitutionOptionsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing an InstitutionOptionsResult.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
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
                AppLogger.LogError(logger, ex, InstitutionProfileLogMessages.GetProfileFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of the institution as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the Institution Profile page; the browser never receives a path and the folder is never a web folder.
        /// Request Flow: InstitutionController.GetInstitutionLogo() -> InstitutionService.GetLogoAsync() -> IInstitutionRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: The stored name comes from the institution's row, never from the request; the content type follows the stored extension (PNG or JPEG, checked at upload).
        /// Repository Interaction: Calls IInstitutionRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound (no logo, or the file is missing: logged); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetLogoAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    string? fileName = await repository.GetLogoFileNameAsync();
                    byte[]? content = string.IsNullOrEmpty(fileName) ? null : await fileHandler.GetFileAsync(InstitutionFilePaths.LogoFolder, fileName);
                    if (!string.IsNullOrEmpty(fileName) && content is null)
                    {
                        AppLogger.LogWarning(logger, null, InstitutionProfileLogMessages.LogoFileMissing, userContext.InstitutionId);
                    }

                    if (string.IsNullOrEmpty(fileName) || content is null)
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
                            ContentType = string.Equals(Path.GetExtension(fileName), CongregationLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? CongregationLimits.PngContentType : CongregationLimits.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionProfileLogMessages.GetLogoFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the institution's own fields and its logo (new, kept or removed).
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Institution Profile form.
        /// Request Flow: InstitutionController.UpdateInstitutionProfile() -> InstitutionService.UpdateProfileAsync() -> IFileHandlerService.SaveFileAsAsync() and IInstitutionRepository.UpdateProfileAsync().
        /// Validation Details: InstitutionDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Institution Profile; the token must carry an account and an
        /// institution; the logo is checked again here (a file that is not PNG or JPEG by extension and first bytes is BadRequest and never stored).
        /// Business Logic: Only the institution fields of IN22 reach the procedure; the owner fields cannot be sent. A new logo is stored as "{GUID}{extension}" before the save;
        /// after a successful save the replaced or removed logo is deleted, after a refusal or a failure the new file is deleted (a cleanup failure is logged and never changes the answer).
        /// Repository Interaction: Calls IInstitutionRepository.UpdateProfileAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; UnprocessableEntity (country, state); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The institution fields and the logo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateProfileAsync(InstitutionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? logoName = null;
            string? staleFile = null;
            try
            {
                string? logoType = null;
                if (input.Logo is { Length: > 0 } logo)
                {
                    byte[] header = new byte[CongregationLimits.SignatureLength];
                    using var stream = logo.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    logoType = CongregationLimits.DocumentContentType(logo.FileName, header.AsSpan(0, read));
                }

                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.Logo is not null && (logoType is null || logoType == CongregationLimits.PdfContentType))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = InstitutionProfileMessages.LogoInvalidType;
                }
                else
                {
                    if (input.Logo is not null)
                    {
                        logoName = await fileHandler.SaveFileAsAsync(input.Logo, InstitutionFilePaths.LogoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Logo.FileName).ToLowerInvariant()}");
                    }

                    var saved = await repository.UpdateProfileAsync(input, logoName);
                    var outcome = (InstitutionProfileOutcome)saved.Result;
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        InstitutionProfileOutcome.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        InstitutionProfileOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        InstitutionProfileOutcome.CountryInvalid => (ErrorCodes.UnprocessableEntity, InstitutionProfileMessages.CountryInvalid),
                        InstitutionProfileOutcome.StateNotInCountry => (ErrorCodes.UnprocessableEntity, InstitutionProfileMessages.StateNotInCountry),
                        InstitutionProfileOutcome.StateRequired => (ErrorCodes.UnprocessableEntity, InstitutionProfileMessages.StateRequired),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = outcome == InstitutionProfileOutcome.Done ? saved.PreviousLogoFileName : logoName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionProfileLogMessages.UpdateProfileFailed, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = logoName;
            }

            if (!string.IsNullOrEmpty(staleFile))
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(InstitutionFilePaths.LogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, InstitutionProfileLogMessages.LogoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods
    }
}
