namespace CatholicConnect.Donor.Application.Services.Profile
{
    /// <summary>
    /// Business-logic implementation of IProfileService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IProfileRepository for the account of the token, maps the outcome codes (DirectoryOutcome) to a status and a catalog message,
    ///   stores and serves the photo through IFileHandlerService under ApplicationFilePath:Doc_BasePath, and owns every ResultArgs.
    /// </summary>
    public class ProfileService(IProfileRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ProfileService> logger): IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user's profile with My History.
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile (legacy getdonor-profile, which read any donor id sent by the browser).
        /// Request Flow: ProfileController.Get() -> ProfileService.GetAsync() -> IProfileRepository.GetAsync().
        /// Validation Details: None.
        /// Business Logic: The account of the token only; a deleted account is NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetAsync() (Donor.usp_Profile_Manage ActionId 4).
        /// Response Details: Success with "Data Retrieved Successfully." and a DonorProfileResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the profile.</returns>
        public async Task<ResultArgs> GetAsync()
        {
            var result = new ResultArgs();
            try
            {
                var profile = await repository.GetAsync();
                if (profile is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = profile;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the signed-in user's photo as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on My Profile; the browser never receives a path.
        /// Request Flow: ProfileController.GetPhoto() -> ProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: Reads the file from DonorFilePaths.ProfilePhotoFolder under the service file root; no photo or a file that is not in
        /// the folder (a legacy name) is NotFound; a missing file is logged. The media type follows the extension.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileNameAsync() (Donor.usp_Profile_Manage ActionId 4).
        /// Response Details: Success with a FileDownloadResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> GetPhotoAsync()
        {
            var result = new ResultArgs();
            try
            {
                var stored = await repository.GetPhotoFileNameAsync();
                string? fileName = stored?.FileName;
                byte[]? content = string.IsNullOrEmpty(fileName) ? null : await fileHandler.GetFileAsync(DonorFilePaths.ProfilePhotoFolder, fileName);
                if (!string.IsNullOrEmpty(fileName) && content is null)
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.PhotoFileMissing, userContext.UserId);
                }

                if (string.IsNullOrEmpty(fileName) || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    string extension = Path.GetExtension(fileName).ToLowerInvariant();
                    string contentType = DonorFilePaths.JpegContentType;
                    if (string.Equals(extension, ImageUploadLimits.PngExtension, StringComparison.Ordinal))
                    {
                        contentType = DonorFilePaths.PngContentType;
                    }
                    else if (string.Equals(extension, ImageUploadLimits.GifExtension, StringComparison.Ordinal))
                    {
                        contentType = DonorFilePaths.GifContentType;
                    }

                    result.ResultData = new FileDownloadResult { Content = content, ContentType = contentType };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the signed-in user's photo, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile (legacy UploadFiles, which kept the client's name and deleted a client-named file).
        /// Request Flow: ProfileController.UploadPhoto() -> ProfileService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IProfileRepository.SetPhotoAsync().
        /// Validation Details: ImageUploadDTOValidator ran before the action (PNG, JPEG or GIF by extension and content, at most 1 MB).
        /// Business Logic: Saves the file as {userId}_{guid}{ext} in DonorFilePaths.ProfilePhotoFolder, records it for the account of the token,
        /// then deletes the file it replaced; when the account is gone or the save fails, the new file is deleted instead.
        /// Repository Interaction: Calls IProfileRepository.SetPhotoAsync() (Donor.usp_Profile_Manage ActionId 6).
        /// Response Details: Success "Updated Successfully."; BadRequest "Image Is Required."; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadPhotoAsync(ImageUploadDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (input.File is not { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DonorMessages.ImageRequired;
                }
                else
                {
                    string wantedName = string.Format(CultureInfo.InvariantCulture, DonorFilePaths.StoredFileName, userContext.UserId, Guid.NewGuid(), Path.GetExtension(input.File.FileName).ToLowerInvariant());
                    storedName = await fileHandler.SaveFileAsAsync(input.File, DonorFilePaths.ProfilePhotoFolder, wantedName);
                    var saved = await repository.SetPhotoAsync(storedName);
                    if ((DirectoryOutcome)saved.Outcome == DirectoryOutcome.Done)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        staleFile = saved.PreviousFileName;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        staleFile = storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (!string.IsNullOrEmpty(staleFile))
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DonorFilePaths.ProfilePhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DonorLogMessages.FileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the signed-in user's profile.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of My Profile (legacy updatedonorprofile, which overwrote the e-mail and took the account id from the browser).
        /// Request Flow: ProfileController.Update() -> ProfileService.UpdateAsync() -> IProfileRepository.UpdateAsync().
        /// Validation Details: ProfileDTOValidator ran before the action.
        /// Business Logic: The account of the token only. Outcomes: Done Success; NotFound (the account is deleted) NotFound; LookupInvalid
        /// UnprocessableEntity; any other code InternalServerError. Gender 3 (Others) is kept (the legacy form lost it).
        /// Repository Interaction: Calls IProfileRepository.UpdateAsync() (Donor.usp_Profile_Manage ActionId 2).
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(ProfileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.UpdateAsync(input);
                switch ((DirectoryOutcome)saved.Outcome)
                {
                    case DirectoryOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        break;
                    case DirectoryOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DirectoryOutcome.LookupInvalid:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.LookupInvalid;
                        break;
                    case DirectoryOutcome.EmailInUse:
                    case DirectoryOutcome.AlreadyMember:
                    case DirectoryOutcome.Joined:
                    case DirectoryOutcome.Reactivated:
                    case DirectoryOutcome.NotADonor:
                    case DirectoryOutcome.NotPromotable:
                    case DirectoryOutcome.NotDemotable:
                    case DirectoryOutcome.CannotDemoteSelf:
                    case DirectoryOutcome.AccountUnavailable:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
