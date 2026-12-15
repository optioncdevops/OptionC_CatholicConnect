namespace CatholicConnect.Parish.Application.Services.MemberProfile
{
    /// <summary>
    /// Business-logic implementation of IMemberProfileService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of My Profile for a member; the member is always the one linked to the signed-in account, never an identifier of the
    ///   request. Changes are allowed while General Settings allows them (AllowMemberContactUpdate), which the procedure checks; the photo files live in the
    ///   member photo folder of the Parish portal folder.
    /// </summary>
    public class MemberProfileService(IMemberProfileRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<MemberProfileService> logger): IMemberProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the member linked to the signed-in account and the members of the family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill My Profile for a member.
        /// Request Flow: MemberProfileController.GetMyMemberProfile() -> MemberProfileService.GetOwnProfileAsync() -> IMemberProfileRepository.GetOwnProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An account that is not linked to a live, not archived member of the parish has no member profile: NotFound with
        /// ParishMessages.MemberPortalNotAMember (the page then shows the account profile only).
        /// Repository Interaction: Calls IMemberProfileRepository.GetOwnProfileAsync().
        /// Response Details: Success with "Data retrieved successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the member profile.</returns>
        public async Task<ResultArgs> GetOwnProfileAsync()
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
                    var profile = await repository.GetOwnProfileAsync();
                    if (profile is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ParishMessages.MemberPortalNotAMember;
                    }
                    else
                    {
                        result.ResultData = profile;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMemberProfileFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of the signed-in member or of a member of the same family as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photos of My Profile and of the Family Members lists of the Member Portal; the browser never receives a file path.
        /// Request Flow: MemberProfileController.GetMyMemberPhoto() -> MemberProfileService.GetPhotoAsync() -> IMemberProfileRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The procedure answers no file for a member of another family; a member without a photo, or a missing file, answers NotFound. Reads
        /// the file under the member photo folder only.
        /// Repository Interaction: Calls IMemberProfileRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="memberId">The member, or null for the signed-in member.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetPhotoAsync(int? memberId)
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
                    string? fileName = await repository.GetPhotoFileNameAsync(memberId);
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.MemberPhotoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.MemberProfilePhotoMissing, fileName, userContext.UserId);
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMemberProfilePhotoFailed, memberId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded photo for the signed-in member, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile for a member (the photo is never required).
        /// Request Flow: MemberProfileController.UploadMyMemberPhoto() -> MemberProfileService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IMemberProfileRepository.SetOwnPhotoAsync().
        /// Validation Details: ProfilePhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the member photo folder, records it, then removes the previous file; the file of a
        /// refused or failed save is removed. Refused (Forbidden) while General Settings does not allow members to update their contact.
        /// Repository Interaction: Calls IMemberProfileRepository.SetOwnPhotoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded photo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadPhotoAsync(ProfilePhotoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.Photo is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.PhotoRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Photo, ParishFilePaths.MemberPhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Photo.FileName).ToLowerInvariant()}");
                    var saved = await repository.SetOwnPhotoAsync(storedName);
                    (result.StatusCode, result.StatusMessage) = (MemberProfileSaveStatus)saved.Result switch
                    {
                        MemberProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        MemberProfileSaveStatus.NoMember => (ErrorCodes.NotFound, ParishMessages.MemberPortalNotAMember),
                        MemberProfileSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ParishMessages.MemberContactUpdateNotAllowed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (MemberProfileSaveStatus)saved.Result == MemberProfileSaveStatus.Done ? saved.PreviousPhotoFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UploadMemberProfilePhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.MemberPhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.MemberPhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the signed-in member's own mobile and e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Contact dialog of My Profile for a member.
        /// Request Flow: MemberProfileController.UpdateMyMemberContact() -> MemberProfileService.UpdateOwnContactAsync() -> IMemberProfileRepository.UpdateOwnContactAsync().
        /// Validation Details: MemberProfileContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success, NotFound for an account without a member, Forbidden while General Settings does not allow members
        /// to update their contact. The sign-in e-mail never changes here.
        /// Repository Interaction: Calls IMemberProfileRepository.UpdateOwnContactAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The mobile and e-mail.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateOwnContactAsync(MemberProfileContactDTO input)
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
                    var saved = await repository.UpdateOwnContactAsync(input);
                    (result.StatusCode, result.StatusMessage) = (MemberProfileSaveStatus)saved.Result switch
                    {
                        MemberProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        MemberProfileSaveStatus.NoMember => (ErrorCodes.NotFound, ParishMessages.MemberPortalNotAMember),
                        MemberProfileSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ParishMessages.MemberContactUpdateNotAllowed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateMemberContactFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the signed-in member's own photo and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo action of My Profile for a member.
        /// Request Flow: MemberProfileController.RemoveMyMemberPhoto() -> MemberProfileService.RemovePhotoAsync() -> IMemberProfileRepository.SetOwnPhotoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the row first, then the file it named; a file that cannot be removed is logged and does not fail the action. Refused
        /// (Forbidden) while General Settings does not allow members to update their contact; NotFound when there was no photo.
        /// Repository Interaction: Calls IMemberProfileRepository.SetOwnPhotoAsync() with no file.
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemovePhotoAsync()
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
                    var removed = await repository.SetOwnPhotoAsync(null);
                    (result.StatusCode, result.StatusMessage) = (MemberProfileSaveStatus)removed.Result switch
                    {
                        MemberProfileSaveStatus.Done when removed.PreviousPhotoFileName is not null => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        MemberProfileSaveStatus.Done => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        MemberProfileSaveStatus.NoMember => (ErrorCodes.NotFound, ParishMessages.MemberPortalNotAMember),
                        MemberProfileSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ParishMessages.MemberContactUpdateNotAllowed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (MemberProfileSaveStatus)removed.Result == MemberProfileSaveStatus.Done ? removed.PreviousPhotoFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.RemoveMemberProfilePhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.MemberPhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.MemberPhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
