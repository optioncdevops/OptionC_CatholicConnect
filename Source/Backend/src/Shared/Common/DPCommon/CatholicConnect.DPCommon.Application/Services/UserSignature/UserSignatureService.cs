namespace CatholicConnect.DPCommon.Application.Services.UserSignature
{
    /// <summary>
    /// Implements IUserSignatureService for the Diocese and Parish services: the signature image of a sign-in account, stored under a server-chosen name in
    /// Users/Signatures of the shared Diocese/Parish file folder (decision P28) and named by dbo.UserDetails.SignatureFileName. A Member never has a signature.
    /// Application Responsibility:
    /// - The only try/catch of the feature, the outcomes and messages (backend-api-standards rule 0.27), the file save and clean-up through IFileHandlerService.
    /// </summary>
    public class UserSignatureService(IUserSignatureRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<UserSignatureService> logger): IUserSignatureService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signature of an account in the scope as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the signature on My Profile or on the Staff form; the browser never receives a file path.
        /// Request Flow: ProfileController.GetMySignature() / StaffController.GetStaffSignature() -> UserSignatureService.GetSignatureAsync() -> IUserSignatureRepository.GetFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user; a diocese or parish scope needs an account id; a Member has no own signature.
        /// Business Logic: Reads the file under the shared file root only; an account outside the scope, an account without a signature, or a missing file
        /// (logged as a warning) answers NotFound.
        /// Repository Interaction: Calls IUserSignatureRepository.GetFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; BadRequest; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetSignatureAsync(UserSignatureScope scope, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (scope == UserSignatureScope.Own && userContext.RoleId == UserSignatureLimits.MemberRoleId)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DPCommonMessages.SignatureNotForMembers;
                }
                else if (scope != UserSignatureScope.Own && id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DPCommonMessages.SignatureUserInvalid;
                }
                else
                {
                    string? fileName = (await repository.GetFileNameAsync(scope, id))?.SignatureFileName;
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.UserSignatureFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.UserSignatureMissing, fileName, scope == UserSignatureScope.Own ? userContext.UserId : id);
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
                            ContentType = string.Equals(Path.GetExtension(fileName), UserSignatureLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DPCommonFilePaths.PngContentType : DPCommonFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetUserSignatureFailed, id, scope, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Stores the signature of an account in the scope, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature upload of My Profile and of the Staff forms.
        /// Request Flow: ProfileController.UploadMySignature() / StaffController.SaveStaffSignature() -> UserSignatureService.SaveSignatureAsync() -> IFileHandlerService.SaveFileAsAsync() and IUserSignatureRepository.SetFileNameAsync().
        /// Validation Details: UserSignatureImageDTOValidator or UserSignatureDTOValidator ran before the action (PNG or JPEG by signature and extension, at most 1 MB);
        /// the request must carry a user; a Member has no own signature.
        /// Business Logic: Stores the file under a server-chosen name before the save, then removes the replaced file, or the new file when the account is not
        /// found in the scope (or the save failed).
        /// Repository Interaction: Calls IUserSignatureRepository.SetFileNameAsync().
        /// Response Details: Success with "Signature Uploaded Successfully."; UnAuthorized; BadRequest; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSignatureAsync(UserSignatureScope scope, int id, UserSignatureImageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (scope == UserSignatureScope.Own && userContext.RoleId == UserSignatureLimits.MemberRoleId)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DPCommonMessages.SignatureNotForMembers;
                }
                else if (input.Image is not { Length: > 0 } || (scope != UserSignatureScope.Own && id <= 0))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = input.Image is not { Length: > 0 } ? DPCommonMessages.SignatureRequired : DPCommonMessages.SignatureUserInvalid;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, DPCommonFilePaths.UserSignatureFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SetFileNameAsync(scope, id, storedName);
                    bool done = saved.Result == (int)DefaultNumber.One;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? DPCommonMessages.SignatureUploaded : ErrorMessages.NoRecordFound;
                    staleFile = done ? saved.PreviousFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveUserSignatureFailed, id, scope, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DPCommonFilePaths.UserSignatureFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DPCommonLogMessages.UserSignatureCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the signature of an account in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Signature button of My Profile and of the Staff forms.
        /// Request Flow: ProfileController.RemoveMySignature() / StaffController.DeleteStaffSignature() -> UserSignatureService.DeleteSignatureAsync() -> IUserSignatureRepository.ClearFileNameAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user; a diocese or parish scope needs an account id; a Member has no own signature.
        /// Business Logic: Clears the name and removes the file; an account outside the scope, or one without a signature, answers NotFound.
        /// Repository Interaction: Calls IUserSignatureRepository.ClearFileNameAsync().
        /// Response Details: Success with "Signature Removed Successfully."; UnAuthorized; BadRequest; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSignatureAsync(UserSignatureScope scope, int id)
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
                else if (scope == UserSignatureScope.Own && userContext.RoleId == UserSignatureLimits.MemberRoleId)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DPCommonMessages.SignatureNotForMembers;
                }
                else if (scope != UserSignatureScope.Own && id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DPCommonMessages.SignatureUserInvalid;
                }
                else
                {
                    var removed = await repository.ClearFileNameAsync(scope, id);
                    bool done = removed.Result == (int)DefaultNumber.One && removed.PreviousFileName is not null;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? DPCommonMessages.SignatureRemoved : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.PreviousFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.RemoveUserSignatureFailed, id, scope, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DPCommonFilePaths.UserSignatureFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DPCommonLogMessages.UserSignatureCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
