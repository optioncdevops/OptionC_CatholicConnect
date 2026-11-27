namespace CatholicConnect.Diocese.Application.Services.Staff
{
    /// <summary>
    /// Business-logic implementation of IStaffService for the Diocese microservice.
    /// Service Responsibility:
    /// - Applies the staff rules, maps every procedure code to a status and a catalog message, keeps the photo files under ApplicationFilePath:Doc_BasePath, and owns the ResultArgs responses and
    ///   the logging; the diocese and the user are the signed-in user's.
    /// </summary>
    public class StaffService(IStaffRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<StaffService> logger): IStaffService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's staff directory: every diocese-portal account (the administrator and the staff) with the role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff Details list.
        /// Request Flow: StaffController.GetStaffMembers() -> StaffService.GetStaffListAsync() -> IStaffRepository.GetStaffListAsync().
        /// Validation Details: StaffQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given.
        /// Repository Interaction: Calls IStaffRepository.GetStaffListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetStaffListAsync(StaffQueryDTO query)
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
                    result.ResultData = await repository.GetStaffListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetStaffMembersFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one staff member with the role ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Staff form.
        /// Request Flow: StaffController.GetStaff() -> StaffService.GetStaffByIdAsync() -> IStaffRepository.GetStaffByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A staff member of another diocese answers NotFound; the password is never part of the answer.
        /// Repository Interaction: Calls IStaffRepository.GetStaffByIdAsync().
        /// Response Details: Success with the staff member; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>ResultArgs containing the staff member.</returns>
        public async Task<ResultArgs> GetStaffByIdAsync(int id)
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
                    var detail = await repository.GetStaffByIdAsync(id);
                    result.StatusCode = detail is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = detail is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetStaffFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Add and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: StaffController.GetStaffOptions() -> StaffService.GetStaffOptionsAsync() -> IStaffRepository.GetStaffOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStaffRepository.GetStaffOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetStaffOptionsAsync()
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
                    result.ResultData = await repository.GetStaffOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetStaffOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the form.
        /// Request Flow: StaffController.GetStaffPhoto() -> StaffService.GetPhotoAsync() -> IStaffRepository.GetPhotoNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under ApplicationFilePath:Doc_BasePath by the stored name; a recorded name whose file is missing is logged and answered NotFound.
        /// Repository Interaction: Calls IStaffRepository.GetPhotoNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>ResultArgs containing the image.</returns>
        public async Task<ResultArgs> GetPhotoAsync(int id)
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
                    var names = await repository.GetPhotoNameAsync(id);
                    string? name = names?.PhotoFileName;
                    byte[]? content = name is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.StaffPhotoFolder, name);
                    if (name is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.StaffPhotoMissing, name, id);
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.StaffPhotoFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Add Staff form.
        /// Request Flow: StaffController.SaveStaff() -> StaffService.AddStaffAsync() -> IStaffRepository.AddStaffAsync().
        /// Validation Details: StaffDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the roles, the code, the e-mails, the parish and the state; a positive answer is the new id, a negative one is mapped by StaffStatusMap.
        /// Repository Interaction: Calls IStaffRepository.AddStaffAsync().
        /// Response Details: Created with the new id; Conflict for a duplicate; UnprocessableEntity for an invalid role, parish or state; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member to add.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddStaffAsync(StaffDTO input)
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
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddStaffAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : StaffStatusMap.Describe((StaffSaveStatus)saved, ErrorMessages.SavedSuccessfully);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveStaffFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Edit Staff form.
        /// Request Flow: StaffController.UpdateStaff() -> StaffService.UpdateStaffAsync() -> IStaffRepository.UpdateStaffAsync().
        /// Validation Details: StaffUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An empty password keeps the current one; the code and the photo are not changed; the procedure refuses to lock or disable the caller's own account.
        /// Repository Interaction: Calls IStaffRepository.UpdateStaffAsync().
        /// Response Details: Success; NotFound; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member to update.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input)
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
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var status = await repository.UpdateStaffAsync(input);
                    (result.StatusCode, result.StatusMessage) = StaffStatusMap.Describe(status, ErrorMessages.UpdatedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateStaffFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload on the form.
        /// Request Flow: StaffController.SaveStaffPhoto() -> StaffService.SavePhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IStaffRepository.SavePhotoNameAsync().
        /// Validation Details: StaffPhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user and an image.
        /// Business Logic: Saves the file under a server-chosen name in ApplicationFilePath:Doc_BasePath, records the name and removes the file it replaces (or the new file when the staff member is not found).
        /// Repository Interaction: Calls IStaffRepository.SavePhotoNameAsync().
        /// Response Details: Success; BadRequest when no image came; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SavePhotoAsync(StaffPhotoDTO input)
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
                    storedName = await fileHandler.SaveFileAsAsync(input.Image, DioceseFilePaths.StaffPhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}");
                    var saved = await repository.SavePhotoNameAsync(input.Id, storedName);
                    (result.StatusCode, result.StatusMessage) = saved.Result == (int)StaffSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = saved.Result == (int)StaffSaveStatus.Done ? saved.PreviousFileName : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.StaffPhotoFailed, input.Id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.StaffPhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.StaffPhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of the Staff Details list.
        /// Request Flow: StaffController.DeleteStaff() -> StaffService.DeleteStaffAsync() -> IStaffRepository.DeleteStaffAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The staff member, the person and the account are soft deleted; the procedure refuses the caller's own account.
        /// Repository Interaction: Calls IStaffRepository.DeleteStaffAsync().
        /// Response Details: Success; NotFound; Conflict for the caller's own account; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteStaffAsync(int id)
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
                    var status = await repository.DeleteStaffAsync(id);
                    (result.StatusCode, result.StatusMessage) = StaffStatusMap.Describe(status, ErrorMessages.DeleteSuccess);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteStaffFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo delete on the form.
        /// Request Flow: StaffController.DeleteStaffPhoto() -> StaffService.DeletePhotoAsync() -> IStaffRepository.ClearPhotoNameAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name, then removes the file; a file that cannot be removed is logged, not reported.
        /// Repository Interaction: Calls IStaffRepository.ClearPhotoNameAsync().
        /// Response Details: Success; NotFound when there is nothing to remove; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePhotoAsync(int id)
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
                    var cleared = await repository.ClearPhotoNameAsync(id);
                    bool removed = cleared.Result == (int)StaffSaveStatus.Done && cleared.PreviousFileName is not null;
                    (result.StatusCode, result.StatusMessage) = removed ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    staleFile = removed ? cleared.PreviousFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.StaffPhotoFailed, id, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.StaffPhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.StaffPhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
