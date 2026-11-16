namespace CatholicConnect.Diocese.Application.Services.Profile
{
    /// <summary>
    /// Business-logic implementation of IProfileService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the My Profile page, stores and removes the photo through IFileHandlerService (under the service file root only, in the folder of the pastor pages
    ///   for a pastor role and of the staff page for every other account, so a photo set here shows on that form and the reverse), maps the typed procedure outcomes to catalog messages and
    ///   explicit status codes, and logs failures; the user and the diocese are the signed-in user's, never a value of the request.
    /// </summary>
    public class ProfileService(IProfileRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ProfileService> logger): IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the page: the account, the contact details and whether a photo is stored.
        /// Request Flow: ProfileController.GetProfile() -> ProfileService.GetProfileAsync() -> IProfileRepository.GetProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The user and the diocese come from the token, never from the request.
        /// Repository Interaction: Calls IProfileRepository.GetProfileAsync().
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
                    result.StatusCode = profile is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = profile is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = profile;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects.
        /// Request Flow: ProfileController.GetOptions() -> ProfileService.GetOptionsAsync() -> IProfileRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Two bounded lookup lists returned whole.
        /// Repository Interaction: Calls IProfileRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetProfileOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the page.
        /// Request Flow: ProfileController.GetPhoto() -> ProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only, in the folder of the pastor pages for a pastor role and of the staff page for every other account; a user without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetPhotoAsync()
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
                    var file = await repository.GetPhotoFileAsync();
                    string? fileName = file?.PhotoFileName;
                    string folder = file?.RoleId is PriestLimits.BishopRoleId or PriestLimits.PastorRoleId or PriestLimits.AssociatePastorRoleId or PriestLimits.AssistantPastorRoleId ? DioceseFilePaths.PriestPhotoFolder : DioceseFilePaths.StaffPhotoFolder;
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(folder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.ProfilePhotoFileMissing, userContext.UserId);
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
                            ContentType = string.Equals(Path.GetExtension(fileName), DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DioceseFilePaths.PngContentType : DioceseFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetProfilePhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded photo and records it for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the page.
        /// Request Flow: ProfileController.UploadPhoto() -> ProfileService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IProfileRepository.SetPhotoAsync().
        /// Validation Details: ProfilePhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the folder of the account's role (the same folder the pastor or staff form uses), records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileAsync() and IProfileRepository.SetPhotoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadPhotoAsync(ProfilePhotoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            string folder = DioceseFilePaths.StaffPhotoFolder;
            try
            {
                if (userContext.UserId <= 0 || input.Image is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.ImageRequired;
                }
                else
                {
                    var file = await repository.GetPhotoFileAsync();
                    if (file is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        folder = file.RoleId is PriestLimits.BishopRoleId or PriestLimits.PastorRoleId or PriestLimits.AssociatePastorRoleId or PriestLimits.AssistantPastorRoleId ? DioceseFilePaths.PriestPhotoFolder : DioceseFilePaths.StaffPhotoFolder;
                        storedName = await fileHandler.SaveFileAsAsync(input.Image, folder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                        var saved = await repository.SetPhotoAsync(storedName);
                        (result.StatusCode, result.StatusMessage) = (ProfileSaveStatus)saved.Result switch
                        {
                            ProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                            ProfileSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            ProfileSaveStatus.CountryInvalid or ProfileSaveStatus.StateNotInCountry or ProfileSaveStatus.StateRequired or ProfileSaveStatus.MailingCountryInvalid or ProfileSaveStatus.MailingStateNotInCountry or ProfileSaveStatus.MailingStateRequired => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                        staleFile = (ProfileSaveStatus)saved.Result == ProfileSaveStatus.Done ? saved.PreviousPhotoFileName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UploadProfilePhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(folder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.ProfilePhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Contact Details dialog.
        /// Request Flow: ProfileController.UpdateContact() -> ProfileService.UpdateContactAsync() -> IProfileRepository.UpdateContactAsync().
        /// Validation Details: ContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, or UnprocessableEntity for a country that is not valid, a state that is not in the country or a state that is required.
        /// Repository Interaction: Calls IProfileRepository.UpdateContactAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The contact details.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateContactAsync(ContactDTO input)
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
                    var saved = await repository.UpdateContactAsync(input);
                    (result.StatusCode, result.StatusMessage) = (ProfileSaveStatus)saved.Result switch
                    {
                        ProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ProfileSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ProfileSaveStatus.CountryInvalid or ProfileSaveStatus.MailingCountryInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.ProfileCountryInvalid),
                        ProfileSaveStatus.StateNotInCountry or ProfileSaveStatus.MailingStateNotInCountry => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry),
                        ProfileSaveStatus.StateRequired or ProfileSaveStatus.MailingStateRequired => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateRequired),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateContactFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo button.
        /// Request Flow: ProfileController.RemovePhoto() -> ProfileService.RemovePhotoAsync() -> IProfileRepository.GetPhotoFileAsync(), RemovePhotoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name and removes the file; a user without a photo answers NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileAsync() and IProfileRepository.RemovePhotoAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemovePhotoAsync()
        {
            var result = new ResultArgs();
            string? staleFile = null;
            string folder = DioceseFilePaths.StaffPhotoFolder;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var file = await repository.GetPhotoFileAsync();
                    if (file?.RoleId is PriestLimits.BishopRoleId or PriestLimits.PastorRoleId or PriestLimits.AssociatePastorRoleId or PriestLimits.AssistantPastorRoleId)
                    {
                        folder = DioceseFilePaths.PriestPhotoFolder;
                    }

                    var removed = await repository.RemovePhotoAsync();
                    (result.StatusCode, result.StatusMessage) = (ProfileSaveStatus)removed.Result switch
                    {
                        ProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ProfileSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ProfileSaveStatus.CountryInvalid or ProfileSaveStatus.StateNotInCountry or ProfileSaveStatus.StateRequired or ProfileSaveStatus.MailingCountryInvalid or ProfileSaveStatus.MailingStateNotInCountry or ProfileSaveStatus.MailingStateRequired => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (ProfileSaveStatus)removed.Result == ProfileSaveStatus.Done ? removed.PreviousPhotoFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.RemoveProfilePhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(folder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.ProfilePhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
