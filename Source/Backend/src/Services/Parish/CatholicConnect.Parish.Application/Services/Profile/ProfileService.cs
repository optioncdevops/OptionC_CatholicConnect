namespace CatholicConnect.Parish.Application.Services.Profile
{
    /// <summary>
    /// Business-logic implementation of IProfileService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the My Profile page, stores and removes the photo files under the service file root, maps the typed procedure
    ///   outcomes to catalog messages and explicit status codes, and logs failures; the user is always the signed-in one (never a value of the request).
    /// </summary>
    public class ProfileService(IProfileRepository repository, IMemberProfileRepository memberProfileRepository, IFileHandlerService fileHandler, ISmtpMailService mailService, UserContextData userContext, ICfrArcAlertsClient arcAlertsClient, ILogger<ProfileService> logger): IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Profile page.
        /// Request Flow: ProfileController.GetProfile() -> ProfileService.GetProfileAsync() -> IProfileRepository.GetProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted user answers NotFound with "No Record Found.".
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects.
        /// Request Flow: ProfileController.GetOptions() -> ProfileService.GetOptionsAsync() -> IProfileRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded reference lists returned whole.
        /// Repository Interaction: Calls IProfileRepository.GetOptionsAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetProfileOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of the signed-in user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the My Profile page; the browser never receives a path.
        /// Request Flow: ProfileController.GetPhoto() -> ProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a user without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileNameAsync().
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
                    string? fileName = await repository.GetPhotoFileNameAsync();
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.PhotoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.PhotoFileMissing, userContext.UserId);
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo the page header shows for the signed-in user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the uploaded photo next to the name in the header for every role; the browser never receives a path.
        /// Request Flow: ProfileController.GetAccountPhoto() -> ProfileService.GetAccountPhotoAsync() -> IMemberProfileRepository.GetPhotoFileNameAsync(), IProfileRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parishioner (ParishRoleIds.Member) uploads the photo of the member record and the staff the photo of the account, so the member photo comes first for
        /// a parishioner and the account photo first for every other role; the other one is used when the first is not there.
        /// Repository Interaction: Calls IMemberProfileRepository.GetPhotoFileNameAsync() (the own member) and IProfileRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound (neither photo); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetAccountPhotoAsync()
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
                    (string Folder, string? FileName) member = (ParishFilePaths.MemberPhotoFolder, await memberProfileRepository.GetPhotoFileNameAsync(null));
                    (string Folder, string? FileName) account = (ParishFilePaths.PhotoFolder, await repository.GetPhotoFileNameAsync());
                    (string Folder, string? FileName)[] candidates = userContext.RoleId == ParishRoleIds.Member ? [member, account] : [account, member];
                    FileDownloadResult? photo = null;
                    foreach (var (folder, fileName) in candidates)
                    {
                        byte[]? content = photo is not null || fileName is null ? null : await fileHandler.GetFileAsync(folder, fileName);
                        if (content is not null)
                        {
                            photo = new FileDownloadResult
                            {
                                Content = content,
                                ContentType = string.Equals(Path.GetExtension(fileName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                            };
                        }
                    }

                    result.StatusCode = photo is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = photo is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = photo;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAccountPhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded photo for the signed-in user, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile.
        /// Request Flow: ProfileController.UploadPhoto() -> ProfileService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IProfileRepository.SetPhotoAsync().
        /// Validation Details: ProfilePhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the photo folder, records it, then removes the previous file; the file of a failed save is removed.
        /// Repository Interaction: Calls IProfileRepository.SetPhotoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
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
                    storedName = await fileHandler.SaveFileAsAsync(input.Photo, ParishFilePaths.PhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Photo.FileName).ToLowerInvariant()}");
                    var saved = await repository.SetPhotoAsync(storedName);
                    (result.StatusCode, result.StatusMessage) = (ProfileSaveStatus)saved.Result switch
                    {
                        ProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ProfileSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ProfileSaveStatus.MailingCountryInvalid or ProfileSaveStatus.MailingStateNotInCountry or ProfileSaveStatus.MailingStateRequired or ProfileSaveStatus.PhysicalCountryInvalid or ProfileSaveStatus.PhysicalStateNotInCountry or ProfileSaveStatus.PhysicalStateRequired => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (ProfileSaveStatus)saved.Result == ProfileSaveStatus.Done ? saved.PreviousPhotoFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UploadPhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.PhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.PhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Mails a one-time code to the new sign-in e-mail of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send OTP button of the Change Email dialog.
        /// Request Flow: ProfileController.SendEmailChangeCode() -> ProfileService.SendEmailChangeCodeAsync() -> IProfileRepository.SaveEmailChangeCodeAsync() and ISmtpMailService.
        /// Validation Details: SendEmailChangeCodeDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Six random digits (CommonMethods.GenerateOtp) are stored by the procedure as a hash of user, e-mail and code (valid ProfileLimits.EmailCodeMinutes),
        /// then mailed to the NEW e-mail (ParishMailContents.EmailChangeCodeBody, the first name HTML-encoded); the code is never returned or logged. The procedure refuses
        /// an e-mail another account uses (Conflict), the e-mail already stored and a resend within ProfileLimits.EmailCodeResendSeconds (UnprocessableEntity). When the
        /// mail service does not send, the answer says so (CustomMessage) and the miss is logged without the address.
        /// Repository Interaction: Calls IProfileRepository.GetProfileAsync() and SaveEmailChangeCodeAsync().
        /// Response Details: Success with "A Verification Code Has Been Sent To Your New Email."; CustomMessage; UnAuthorized; NotFound; Conflict; UnprocessableEntity;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The new e-mail.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SendEmailChangeCodeAsync(SendEmailChangeCodeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var profile = userContext.UserId <= 0 ? null : await repository.GetProfileAsync();
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (profile is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    string code = CommonMethods.GenerateOtp(ProfileLimits.EmailCodeLength);
                    var saved = await repository.SaveEmailChangeCodeAsync(input, code);
                    if ((ProfileEmailStatus)saved.Result == ProfileEmailStatus.Done)
                    {
                        string body = string.Format(CultureInfo.InvariantCulture, ParishMailContents.EmailChangeCodeBody, WebUtility.HtmlEncode(profile.FirstName), code, ProfileLimits.EmailCodeMinutes);
                        bool sent = await mailService.SendMailAsync(ParishMailContents.EmailChangeCodeSubject, body, input.Email.Trim());
                        if (!sent)
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.EmailChangeCodeNotSent, userContext.UserId);
                        }

                        result.StatusCode = sent ? ErrorCodes.Success : ErrorCodes.CustomMessage;
                        result.StatusMessage = sent ? ParishMessages.EmailCodeSent : ParishMessages.EmailCodeNotSent;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = (ProfileEmailStatus)saved.Result switch
                        {
                            ProfileEmailStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            ProfileEmailStatus.Unchanged => (ErrorCodes.UnprocessableEntity, ParishMessages.EmailUnchanged),
                            ProfileEmailStatus.EmailInUse => (ErrorCodes.Conflict, ParishMessages.LoginEmailExists),
                            ProfileEmailStatus.ResendTooSoon => (ErrorCodes.UnprocessableEntity, ParishMessages.EmailCodeResendTooSoon),
                            ProfileEmailStatus.Done or ProfileEmailStatus.CodeExpired or ProfileEmailStatus.CodeWrong or ProfileEmailStatus.TooManyTries => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SendEmailChangeCodeFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Contact Details dialog.
        /// Request Flow: ProfileController.UpdateContact() -> ProfileService.UpdateContactAsync() -> IProfileRepository.UpdateContactAsync().
        /// Validation Details: ContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, UnprocessableEntity for a country or state that is not valid.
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
                        ProfileSaveStatus.MailingCountryInvalid or ProfileSaveStatus.PhysicalCountryInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.CountryInvalid),
                        ProfileSaveStatus.MailingStateNotInCountry or ProfileSaveStatus.PhysicalStateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                        ProfileSaveStatus.MailingStateRequired or ProfileSaveStatus.PhysicalStateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateContactFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the sign-in e-mail of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Email dialog.
        /// Request Flow: ProfileController.ChangeEmail() -> ProfileService.ChangeEmailAsync() -> IProfileRepository.ChangeEmailAsync().
        /// Validation Details: ChangeEmailDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success, NotFound, UnprocessableEntity for a code that is expired (or sent to another e-mail), wrong or
        /// exhausted (five wrong codes an hour), Conflict for an e-mail another account took meanwhile. The CFR user worker (script 606) pushes the new e-mail and
        /// Arc Alerts is told as before; the session keeps working until it ends.
        /// Repository Interaction: Calls IProfileRepository.GetProfileAsync() and ChangeEmailAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The new e-mail and the code.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangeEmailAsync(ChangeEmailDTO input)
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
                    var before = await repository.GetProfileAsync();
                    var saved = await repository.ChangeEmailAsync(input);
                    (result.StatusCode, result.StatusMessage) = (ProfileEmailStatus)saved.Result switch
                    {
                        ProfileEmailStatus.Done => (ErrorCodes.Success, ParishMessages.EmailChanged),
                        ProfileEmailStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ProfileEmailStatus.CodeExpired => (ErrorCodes.UnprocessableEntity, ParishMessages.EmailCodeExpired),
                        ProfileEmailStatus.CodeWrong => (ErrorCodes.UnprocessableEntity, ParishMessages.EmailCodeWrong),
                        ProfileEmailStatus.TooManyTries => (ErrorCodes.UnprocessableEntity, ParishMessages.EmailCodeTooManyTries),
                        ProfileEmailStatus.EmailInUse => (ErrorCodes.Conflict, ParishMessages.LoginEmailExists),
                        ProfileEmailStatus.ResendTooSoon or ProfileEmailStatus.Unchanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if (result.StatusCode == ErrorCodes.Success && userContext.ParishId > 0)
                    {
                        try
                        {
                            var sync = await arcAlertsClient.SaveContactAsync(new CfrArcAlertsContactDTO { ProductParishId = userContext.ParishId, ProductUserId = userContext.UserId, Email = before?.Email, Phone = before?.Mobile, NewEmail = input.Email.Trim() });
                            if (sync.Succeeded)
                            {
                                result.StatusMessage = ParishMessages.EmailChanged + " " + ParishMessages.ArcAlertsAlsoUpdated;
                            }
                            else if (sync.Data?.HasArcAlerts != false)
                            {
                                AppLogger.LogWarning(logger, null, ParishLogMessages.ArcAlertsSyncRefused, userContext.UserId, userContext.ParishId, sync.Message);
                                result.StatusMessage = ParishMessages.EmailChanged + " " + ParishMessages.ArcAlertsNotUpdated + (sync.Message.Length > 0 ? sync.Message : ParishMessages.ArcAlertsUnavailable);
                            }
                        }
                        catch (Exception arcEx) when (arcEx is HttpRequestException or InvalidOperationException or TaskCanceledException)
                        {
                            AppLogger.LogWarning(logger, arcEx, ParishLogMessages.ArcAlertsSyncFailed, "contact", userContext.UserId, userContext.ParishId);
                            result.StatusMessage = ParishMessages.EmailChanged + " " + ParishMessages.ArcAlertsNotUpdated + ParishMessages.ArcAlertsUnavailable;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeEmailFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves only the mobile number of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Number dialog.
        /// Request Flow: ProfileController.UpdateMobile() -> ProfileService.UpdateMobileAsync() -> IProfileRepository.UpdateMobileAsync().
        /// Validation Details: MobileDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound; the addresses are not touched.
        /// Repository Interaction: Calls IProfileRepository.UpdateMobileAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The mobile number.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMobileAsync(MobileDTO input)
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
                    var before = await repository.GetProfileAsync();
                    var saved = await repository.UpdateMobileAsync(input);
                    bool done = (ProfileSaveStatus)saved.Result == ProfileSaveStatus.Done;
                    bool missing = (ProfileSaveStatus)saved.Result == ProfileSaveStatus.NotFound;
                    result.StatusCode = done ? ErrorCodes.Success : missing ? ErrorCodes.NotFound : ErrorCodes.InternalServerError;
                    result.StatusMessage = done ? ErrorMessages.UpdatedSuccessfully : missing ? ErrorMessages.NoRecordFound : ErrorMessages.SaveFailed;
                    if (result.StatusCode == ErrorCodes.Success && userContext.ParishId > 0 && done)
                    {
                        try
                        {
                            var sync = await arcAlertsClient.SaveContactAsync(new CfrArcAlertsContactDTO { ProductParishId = userContext.ParishId, ProductUserId = userContext.UserId, Email = before?.Email, Phone = before?.Mobile, NewPhone = input.Mobile.Trim() });
                            if (sync.Succeeded)
                            {
                                result.StatusMessage = ParishMessages.ContactSavedWithArcAlerts;
                            }
                            else if (sync.Data?.HasArcAlerts != false)
                            {
                                AppLogger.LogWarning(logger, null, ParishLogMessages.ArcAlertsSyncRefused, userContext.UserId, userContext.ParishId, sync.Message);
                                result.StatusMessage = ParishMessages.ContactSavedArcAlertsFailed + (sync.Message.Length > 0 ? sync.Message : ParishMessages.ArcAlertsUnavailable);
                            }
                        }
                        catch (Exception arcEx) when (arcEx is HttpRequestException or InvalidOperationException or TaskCanceledException)
                        {
                            AppLogger.LogWarning(logger, arcEx, ParishLogMessages.ArcAlertsSyncFailed, "contact", userContext.UserId, userContext.ParishId);
                            result.StatusMessage = ParishMessages.ContactSavedArcAlertsFailed + ParishMessages.ArcAlertsUnavailable;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateMobileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of the signed-in user and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove photo action of My Profile.
        /// Request Flow: ProfileController.RemovePhoto() -> ProfileService.RemovePhotoAsync() -> IProfileRepository.RemovePhotoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the row first, then the file it named; a file that cannot be removed is logged and does not fail the action.
        /// Repository Interaction: Calls IProfileRepository.RemovePhotoAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound when there is no photo; InternalServerError (logged).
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
                    var removed = await repository.RemovePhotoAsync();
                    (result.StatusCode, result.StatusMessage) = (ProfileSaveStatus)removed.Result switch
                    {
                        ProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        ProfileSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ProfileSaveStatus.MailingCountryInvalid or ProfileSaveStatus.MailingStateNotInCountry or ProfileSaveStatus.MailingStateRequired or ProfileSaveStatus.PhysicalCountryInvalid or ProfileSaveStatus.PhysicalStateNotInCountry or ProfileSaveStatus.PhysicalStateRequired => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (ProfileSaveStatus)removed.Result == ProfileSaveStatus.Done ? removed.PreviousPhotoFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.RemovePhotoFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.PhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.PhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
