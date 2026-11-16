namespace CatholicConnect.Parish.Application.Services.Staff
{
    /// <summary>
    /// Business-logic implementation of IStaffService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Staff screens and of the staff part of Archive Users, stores and removes the staff photo files under the service file
    ///   root (the folder of the My Profile photos), maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the
    ///   parish, the caller and the caller's role are the signed-in user's and a password never appears in any answer.
    /// </summary>
    public class StaffService(IStaffRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<StaffService> logger): IStaffService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the live, not archived staff of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Staff grid (server-side paging, search and sort).
        /// Request Flow: StaffController.GetStaffList() -> StaffService.GetStaffListAsync() -> IStaffRepository.GetStaffListAsync().
        /// Validation Details: StaffQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, search and sort on as given; the parish administrator created by the diocese is not a staff row and is not listed.
        /// Repository Interaction: Calls IStaffRepository.GetStaffListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStaffListFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the archived staff of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the staff grid of Archive Users.
        /// Request Flow: StaffController.GetArchivedStaff() -> StaffService.GetArchivedListAsync() -> IStaffRepository.GetArchivedListAsync().
        /// Validation Details: StaffQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The archived rows only, latest archived first by default.
        /// Repository Interaction: Calls IStaffRepository.GetArchivedListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetArchivedListAsync(StaffQueryDTO query)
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
                    result.ResultData = await repository.GetArchivedListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetArchivedStaffFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one staff member of the parish with the roles held.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: StaffController.GetStaff() -> StaffService.GetStaffByIdAsync() -> IStaffRepository.GetStaffByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A staff member of another parish answers NotFound with "No Record Found."; the password is never part of the answer.
        /// Repository Interaction: Calls IStaffRepository.GetStaffByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs containing the staff member and the roles.</returns>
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
                    var staff = await repository.GetStaffByIdAsync(id);
                    result.StatusCode = staff is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = staff is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = staff;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStaffFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role, Prefix, Blood Group, Mission Parish, Country and State selects and the code setting.
        /// Request Flow: StaffController.GetStaffOptions() -> StaffService.GetOptionsAsync() -> IStaffRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole; the roles are the ones the signed-in user may give (decision P24).
        /// Repository Interaction: Calls IStaffRepository.GetOptionsAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStaffOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of a staff member of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the staff form; the browser never receives a file path.
        /// Request Flow: StaffController.GetStaffPhoto() -> StaffService.GetPhotoAsync() -> IStaffRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a staff member without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IStaffRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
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
                    string? fileName = await repository.GetPhotoFileNameAsync(id);
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.PhotoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.StaffPhotoMissing, id);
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStaffPhotoFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member of the parish with the sign-in account, the roles, the contact details and the photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: StaffController.SaveStaff() -> StaffService.AddStaffAsync() -> IFileHandlerService.SaveFileAsAsync() and IStaffRepository.AddStaffAsync().
        /// Validation Details: StaffDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores a new photo under a server-chosen name before the save, maps the procedure outcome (Created with the new id, Conflict for a used
        /// code or sign-in e-mail, UnprocessableEntity for a role the caller may not give, the address, the mission parish, a missing code or password) and removes
        /// the new file after a refusal. The legacy page let the browser choose any role and parish; both are decided on the server.
        /// Repository Interaction: Calls IStaffRepository.AddStaffAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddStaffAsync(StaffDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? photoName = null;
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
                    photoName = await StorePhotoAsync(input.Photo);
                    var saved = await repository.AddStaffAsync(input, photoName);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((StaffSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                        staleFile = photoName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStaffFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = photoName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a staff member of the parish, with a new or removed photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: StaffController.UpdateStaff() -> StaffService.UpdateStaffAsync() -> IFileHandlerService.SaveFileAsAsync() and IStaffRepository.UpdateStaffAsync().
        /// Validation Details: StaffUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores a new photo under a server-chosen name before the save, maps the procedure outcome (also UnprocessableEntity for the caller's own
        /// roles or status, and for an Admin account changed by a caller who is not Admin), and removes the previous photo after a successful
        /// replacement or removal, or the new file after a refusal; an empty password keeps the current one.
        /// Repository Interaction: Calls IStaffRepository.UpdateStaffAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? photoName = null;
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
                    photoName = await StorePhotoAsync(input.Photo);
                    var saved = await repository.UpdateStaffAsync(input, photoName);
                    if ((StaffSaveStatus)saved.Result == StaffSaveStatus.Done)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        staleFile = saved.PreviousPhotoFileName;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((StaffSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                        staleFile = photoName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateStaffFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = photoName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Archives a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The archive action of the Staff grid.
        /// Request Flow: StaffController.ArchiveStaff() -> StaffService.ArchiveStaffAsync() -> IStaffRepository.ArchiveStaffAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success "Archived Successfully.", NotFound, UnprocessableEntity for the caller's own account or an Admin
        /// account changed by a non-Admin); the account is switched off.
        /// Repository Interaction: Calls IStaffRepository.ArchiveStaffAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ArchiveStaffAsync(int id)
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
                    var archived = await repository.ArchiveStaffAsync(id);
                    (result.StatusCode, result.StatusMessage) = (StaffSaveStatus)archived.Result == StaffSaveStatus.Done
                        ? (ErrorCodes.Success, ParishMessages.ArchivedSuccessfully)
                        : MapRefusal((StaffSaveStatus)archived.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ArchiveStaffFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Restores an archived staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The restore action of the staff grid of Archive Users.
        /// Request Flow: StaffController.RestoreStaff() -> StaffService.RestoreStaffAsync() -> IStaffRepository.RestoreStaffAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success "Restored Successfully.", NotFound when the staff member is not archived in the parish,
        /// UnprocessableEntity for an Admin account restored by a non-Admin); the account is switched on again.
        /// Repository Interaction: Calls IStaffRepository.RestoreStaffAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RestoreStaffAsync(int id)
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
                    var restored = await repository.RestoreStaffAsync(id);
                    (result.StatusCode, result.StatusMessage) = (StaffSaveStatus)restored.Result == StaffSaveStatus.Done
                        ? (ErrorCodes.Success, ParishMessages.RestoredSuccessfully)
                        : MapRefusal((StaffSaveStatus)restored.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.RestoreStaffFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Staff grid.
        /// Request Flow: StaffController.DeleteStaff() -> StaffService.DeleteStaffAsync() -> IStaffRepository.DeleteStaffAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound, UnprocessableEntity for the caller's own account or an Admin account deleted by a
        /// non-Admin); the account is deleted with the staff row and the photo file is removed. The legacy deleted any user of any parish, the caller included.
        /// Repository Interaction: Calls IStaffRepository.DeleteStaffAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteStaffAsync(int id)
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
                    var deleted = await repository.DeleteStaffAsync(id);
                    if ((StaffSaveStatus)deleted.Result == StaffSaveStatus.Done)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DeleteSuccess;
                        staleFile = deleted.PreviousPhotoFileName;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((StaffSaveStatus)deleted.Result, ErrorMessages.DeleteFailed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteStaffFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Stores a new photo under a server-chosen name in the user photo folder (the folder of the My Profile photos).
        /// </summary>
        /// <param name="photo">The uploaded photo, or null.</param>
        /// <returns>The stored file name, or null when no photo was uploaded.</returns>
        public async Task<string?> StorePhotoAsync(IFormFile? photo)
        {
            return photo is { Length: > 0 } ? await fileHandler.SaveFileAsAsync(photo, ParishFilePaths.PhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(photo.FileName).ToLowerInvariant()}") : null;
        }

        /// <summary>
        /// Removes a photo file that no row points at any more (the previous photo after a replacement, a removal or a delete, or the new file after a refusal); a
        /// failure is logged and never changes the answer.
        /// </summary>
        /// <param name="staleFile">The stored file name, or null.</param>
        public void RemoveStaleFile(string? staleFile)
        {
            if (staleFile is null)
            {
                return;
            }

            try
            {
                fileHandler.DeleteFile(Path.Combine(ParishFilePaths.PhotoFolder, staleFile));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, ParishLogMessages.StaffPhotoCleanupFailed, staleFile);
            }
        }

        /// <summary>
        /// Maps a refused outcome of the staff procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(StaffSaveStatus status, string fallback)
        {
            return status switch
            {
                StaffSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.StaffCodeExists),
                StaffSaveStatus.LoginEmailExists => (ErrorCodes.Conflict, ParishMessages.LoginEmailExists),
                StaffSaveStatus.MissionParishInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyMissionParishInvalid),
                StaffSaveStatus.PasswordRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.PasswordRequired),
                StaffSaveStatus.AdminProtected => (ErrorCodes.UnprocessableEntity, ParishMessages.StaffAdminProtected),
                StaffSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StaffCodeRequired),
                StaffSaveStatus.MailingCountryInvalid or StaffSaveStatus.PhysicalCountryInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.CountryInvalid),
                StaffSaveStatus.MailingStateNotInCountry or StaffSaveStatus.PhysicalStateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                StaffSaveStatus.MailingStateRequired or StaffSaveStatus.PhysicalStateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                StaffSaveStatus.OwnAccount => (ErrorCodes.UnprocessableEntity, ParishMessages.StaffOwnAccount),
                StaffSaveStatus.RoleNotAllowed => (ErrorCodes.UnprocessableEntity, ParishMessages.StaffRoleNotAllowed),
                StaffSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                StaffSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
