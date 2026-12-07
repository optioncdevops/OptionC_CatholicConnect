namespace CatholicConnect.Seminary.Application.Services.Staff
{
    /// <summary>
    /// Business-logic implementation of IStaffService for the Seminary microservice (Administration > Staff And Rights).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, maps the procedure outcomes to catalog messages with explicit status codes, keeps the staff photos under Doc_BasePath (StaffPhotos) and logs failures (never a password).
    /// </summary>
    public class StaffService(IStaffRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<StaffService> logger): IStaffService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list.
        /// Request Flow: StaffController.GetStaffList() -> StaffService.GetListAsync() -> IStaffRepository.GetListAsync().
        /// Validation Details: StaffQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStaffRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(StaffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetListAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one staff member of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Staff form.
        /// Request Flow: StaffController.GetStaff() -> StaffService.GetByIdAsync() -> IStaffRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Another seminary's staff member answers NotFound.
        /// Repository Interaction: Calls IStaffRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the staff member; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>ResultArgs containing a StaffResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var staff = await repository.GetByIdAsync(id);
                result.StatusCode = staff is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = staff is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = staff;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetByIdAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the User Rights matrix of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Staff And Rights > User Rights.
        /// Request Flow: StaffController.GetUserRights() -> StaffService.GetRightsAsync() -> IStaffRepository.GetRightsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IStaffRepository.GetRightsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the rows; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the rows.</returns>
        public async Task<ResultArgs> GetRightsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetRightsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetRightsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Add Staff and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role, Prefix, Country and State dropdowns.
        /// Request Flow: StaffController.GetStaffOptions() -> StaffService.GetOptionsAsync() -> IStaffRepository.GetOptionsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only; the roles are defined in Seminary.usp_Staff_Manage.
        /// Repository Interaction: Calls IStaffRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetOptionsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetOptionsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo shown on the staff form.
        /// Request Flow: StaffController.GetStaffPhoto() -> StaffService.GetPhotoAsync() -> IStaffRepository.GetPhotoNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only; the file is read from StaffPhotos under Doc_BasePath by the stored name; a row whose file is missing is logged and answers NotFound.
        /// Repository Interaction: Calls IStaffRepository.GetPhotoNameAsync().
        /// Response Details: Success with a FileDownloadResult (PNG or JPEG); NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetPhotoAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                string? storedName = await repository.GetPhotoNameAsync(id);
                byte[]? content = storedName is null ? null : await fileHandler.GetFileAsync(SetupLimits.StaffPhotoFolder, storedName);
                if (storedName is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, SeminaryLogMessages.StaffPhotoFileMissing, storedName, id);
                }

                if (content is null || storedName is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = storedName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? FileSignature.PngContentType : FileSignature.JpegContentType, FileName = storedName };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetPhotoAsync), userContext.UserId, userContext.SeminaryId);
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
        /// Purpose: Add Staff.
        /// Request Flow: StaffController.SaveStaff() -> StaffService.AddAsync() -> IStaffRepository.AddAsync().
        /// Validation Details: StaffDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -1 answers Conflict "This Person Is Already A Staff Member Of This Seminary.", -2 UnprocessableEntity (a new account needs a password); a positive value is
        /// the new id.
        /// Repository Interaction: Calls IStaffRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs containing the new id.</returns>
        public async Task<ResultArgs> AddAsync(StaffDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.AddAsync(input);
                switch (outcome)
                {
                    case SetupLimits.ResultDuplicate:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = SeminaryMessages.StaffExists;
                        break;
                    case SetupLimits.ResultPasswordRequired:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffPasswordRequired;
                        break;
                    case SetupLimits.ResultStateNotInCountry:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StateNotInCountry;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Created : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? ErrorMessages.SavedSuccessfully : ErrorMessages.SaveFailed;
                        result.ResultData = outcome > 0 ? outcome : null;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(AddAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff.
        /// Request Flow: StaffController.UpdateStaff() -> StaffService.UpdateAsync() -> IStaffRepository.UpdateAsync().
        /// Validation Details: StaffUpdateDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -3 answers UnprocessableEntity "You Cannot Remove Your Own Administration Group.", -4 UnprocessableEntity (the Administrator keeps full permissions),
        /// -7 UnprocessableEntity (the Administrator and the caller's own account cannot be locked or made inactive), -8 UnprocessableEntity (a state is not of its country),
        /// -6 NotFound; 1 is the update.
        /// Repository Interaction: Calls IStaffRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(StaffUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.UpdateAsync(input);
                switch (outcome)
                {
                    case SetupLimits.ResultOwnGroup:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffOwnGroup;
                        break;
                    case SetupLimits.ResultAdministratorProtected:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffAdministratorProtected;
                        break;
                    case SetupLimits.ResultAccountProtected:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffAccountProtected;
                        break;
                    case SetupLimits.ResultStateNotInCountry:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StateNotInCountry;
                        break;
                    case SetupLimits.ResultEmailUsed:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = SeminaryMessages.StaffEmailUsed;
                        break;
                    case SetupLimits.ResultNotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(UpdateAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Ends the access of a staff member today.
        /// </summary>
        /// <remarks>
        /// Purpose: End Access.
        /// Request Flow: StaffController.EndStaffAccess() -> StaffService.EndAccessAsync() -> IStaffRepository.EndAccessAsync().
        /// Validation Details: StaffIdDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -4 answers UnprocessableEntity (the Administrator), -5 UnprocessableEntity "You Cannot End Your Own Access.", -6 NotFound; 1 ends the access.
        /// Repository Interaction: Calls IStaffRepository.EndAccessAsync().
        /// Response Details: Success with "Access Ended Successfully."; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> EndAccessAsync(StaffIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.EndAccessAsync(input.Id);
                switch (outcome)
                {
                    case SetupLimits.ResultAdministratorProtected:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffAdministratorProtected;
                        break;
                    case SetupLimits.ResultOwnAccess:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffOwnAccess;
                        break;
                    case SetupLimits.ResultNotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? SeminaryMessages.AccessEnded : ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(EndAccessAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the User Rights matrix.
        /// </summary>
        /// <remarks>
        /// Purpose: User Rights > Save (applies at the next sign-in).
        /// Request Flow: StaffController.SaveUserRights() -> StaffService.SaveRightsAsync() -> IStaffRepository.SaveRightsAsync().
        /// Validation Details: UserRightsDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The rows of other seminaries and the Administrator's row are skipped in SQL Server.
        /// Repository Interaction: Calls IStaffRepository.SaveRightsAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveRightsAsync(UserRightsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                await repository.SaveRightsAsync(input);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.SavedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SaveRightsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the password of a staff member's account.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Password (the Admin types it and tells the person).
        /// Request Flow: StaffController.SetStaffPassword() -> StaffService.SetPasswordAsync() -> IStaffRepository.SetPasswordAsync().
        /// Validation Details: StaffPasswordDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -6 answers NotFound; 1 is the change. The password is never logged.
        /// Repository Interaction: Calls IStaffRepository.SetPasswordAsync().
        /// Response Details: Success with "Updated Successfully."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member and the password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetPasswordAsync(StaffPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SetPasswordAsync(input);
                result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                result.StatusMessage = outcome > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SetPasswordAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Staff and Edit Staff, the photo.
        /// Request Flow: StaffController.SaveStaffPhoto() -> StaffService.SavePhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IStaffRepository.SetPhotoAsync().
        /// Validation Details: StaffPhotoDTOValidator ran before the action (file present, at most 1 MB); the caller must have entered a seminary; the type is found from the file's first
        /// bytes (FileSignature), never from its name or the content type the browser sent, and only PNG and JPEG are kept.
        /// Business Logic: The stored name is a new GUID with the extension of the type found, saved in StaffPhotos under Doc_BasePath; the file it replaces is deleted; when the procedure
        /// refuses the row or anything fails, the new file is removed again.
        /// Repository Interaction: Calls IStaffRepository.SetPhotoAsync().
        /// Response Details: Success with "Updated Successfully."; BadRequest "Select A Photo To Upload."; UnsupportedMediaType "Upload A JPG Or PNG Photo."; NotFound; UnAuthorized;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SavePhotoAsync(StaffPhotoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            bool keep = false;
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0 || input.File is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 || userContext.SeminaryId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = result.StatusCode == ErrorCodes.UnAuthorized ? ErrorMessages.UnAuthorized : SeminaryMessages.PhotoRequired;
                    return result;
                }

                var type = await FileSignature.DetectDocumentAsync(input.File);
                if (type is null || type.Value.ContentType == FileSignature.PdfContentType)
                {
                    result.StatusCode = ErrorCodes.UnsupportedMediaType;
                    result.StatusMessage = SeminaryMessages.PhotoTypeInvalid;
                    return result;
                }

                storedName = $"{Guid.NewGuid():N}{type.Value.Extension}";
                await fileHandler.SaveFileAsAsync(input.File, SetupLimits.StaffPhotoFolder, storedName);
                var outcome = await repository.SetPhotoAsync(input.Id, storedName);
                if (outcome.Result > 0)
                {
                    keep = true;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                    if (outcome.PreviousFileName is not null)
                    {
                        fileHandler.DeleteFile(Path.Combine(SetupLimits.StaffPhotoFolder, outcome.PreviousFileName));
                    }
                }
                else
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SavePhotoAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (storedName is not null && !keep)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(SetupLimits.StaffPhotoFolder, storedName));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, SeminaryLogMessages.DocumentCleanupFailed, storedName);
                }
            }

            return result;
        }

        /// <summary>
        /// Makes the sign-in account of a staff member active or inactive.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active switch of the staff list.
        /// Request Flow: StaffController.SetStaffActive() -> StaffService.SetActiveAsync() -> IStaffRepository.SetActiveAsync().
        /// Validation Details: StaffActiveDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -6 answers NotFound; -7 answers UnprocessableEntity "The Administrator And Your Own Account Cannot Be Locked Or Made Inactive."; 1 is the change.
        /// Repository Interaction: Calls IStaffRepository.SetActiveAsync().
        /// Response Details: Success with "Updated Successfully."; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member and the value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetActiveAsync(StaffActiveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SetActiveAsync(input);
                switch (outcome)
                {
                    case SetupLimits.ResultAccountProtected:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffAccountProtected;
                        break;
                    case SetupLimits.ResultNotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SetActiveAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff, remove the photo.
        /// Request Flow: StaffController.DeleteStaffPhoto() -> StaffService.DeletePhotoAsync() -> IStaffRepository.SetPhotoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: StaffIdDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The stored name is cleared in SQL Server and the file it named is deleted.
        /// Repository Interaction: Calls IStaffRepository.SetPhotoAsync() with no file name.
        /// Response Details: Success with "Deleted Successfully."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePhotoAsync(StaffIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var outcome = await repository.SetPhotoAsync(input.Id, null);
                if (outcome.Result > 0)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DeleteSuccess;
                    if (outcome.PreviousFileName is not null)
                    {
                        fileHandler.DeleteFile(Path.Combine(SetupLimits.StaffPhotoFolder, outcome.PreviousFileName));
                    }
                }
                else
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(DeletePhotoAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
