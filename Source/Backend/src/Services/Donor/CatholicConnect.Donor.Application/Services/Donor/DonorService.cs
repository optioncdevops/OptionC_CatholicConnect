namespace CatholicConnect.Donor.Application.Services.Donor
{
    /// <summary>
    /// Business-logic implementation of IDonorService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IDonorRepository (which scopes every call to the token's organisation), maps the outcome codes of the procedure
    ///   (DirectoryOutcome) to a status and a catalog message, stores and serves photos through IFileHandlerService under
    ///   ApplicationFilePath:Doc_BasePath, and owns every ResultArgs.
    /// </summary>
    public class DonorService(IDonorRepository repository, IFileHandlerService fileHandler, ICfrSyncService cfrSyncService, UserContextData userContext, ILogger<DonorService> logger): IDonorService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donor list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Individual Donors tab of the donor list (legacy donor-details).
        /// Request Flow: DonorController.GetList() -> DonorService.GetListAsync() -> IDonorRepository.GetListAsync().
        /// Validation Details: DonorListQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IDonorRepository.GetListAsync() (Donor.usp_Donor_Manage ActionId 5).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the join-date filter.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(DonorListQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonorsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail view and the edit form (legacy individual-donor-details and getdonor-profile, which had no organisation check).
        /// Request Flow: DonorController.GetById() -> DonorService.GetByIdAsync() -> IDonorRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: A user who is not a member of the token organisation (another organisation's donor included) is NotFound.
        /// Repository Interaction: Calls IDonorRepository.GetByIdAsync() (Donor.usp_Donor_Manage ActionId 4).
        /// Response Details: Success with "Data Retrieved Successfully." and a DonorProfileResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>ResultArgs with the profile.</returns>
        public async Task<ResultArgs> GetByIdAsync(int donorId)
        {
            var result = new ResultArgs();
            try
            {
                var profile = await repository.GetByIdAsync(donorId);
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
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonorFailed, donorId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of a member as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a member's photo; the browser never receives a path.
        /// Request Flow: DonorController.GetPhoto() -> DonorService.GetPhotoAsync() -> IDonorRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: Reads the file from DonorFilePaths.ProfilePhotoFolder under the service file root; not a member, no photo or a file
        /// that is not in the folder (the 9 legacy names) is NotFound; a missing file is logged. The media type follows the extension.
        /// Repository Interaction: Calls IDonorRepository.GetPhotoFileNameAsync() (Donor.usp_Donor_Manage ActionId 4).
        /// Response Details: Success with a FileDownloadResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> GetPhotoAsync(int donorId)
        {
            var result = new ResultArgs();
            try
            {
                var stored = await repository.GetPhotoFileNameAsync(donorId);
                string? fileName = stored?.FileName;
                byte[]? content = string.IsNullOrEmpty(fileName) ? null : await fileHandler.GetFileAsync(DonorFilePaths.ProfilePhotoFolder, fileName);
                if (!string.IsNullOrEmpty(fileName) && content is null)
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.PhotoFileMissing, donorId);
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
                AppLogger.LogError(logger, ex, DonorLogMessages.PhotoFailed, donorId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the groups of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Donors tab of the donor list.
        /// Request Flow: DonorController.GetGroups() -> DonorService.GetGroupsAsync() -> IDonorRepository.GetGroupsAsync().
        /// Validation Details: DonorQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IDonorRepository.GetGroupsAsync() (Donor.usp_Donor_Manage ActionId 9).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetGroupsAsync(DonorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetGroupsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonorsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group members modal (legacy GetGroupMembersList, which had no organisation check).
        /// Request Flow: DonorController.GetGroupMembers() -> DonorService.GetGroupMembersAsync() -> IDonorRepository.GetGroupMembersAsync().
        /// Validation Details: None.
        /// Business Logic: A group that is not one of the token organisation is NotFound; a group without members is a success.
        /// Repository Interaction: Calls IDonorRepository.GetGroupMembersAsync() (Donor.usp_Donor_Manage ActionId 10).
        /// Response Details: Success with "Data Retrieved Successfully." and the members; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the members.</returns>
        public async Task<ResultArgs> GetGroupMembersAsync(int groupId)
        {
            var result = new ResultArgs();
            try
            {
                var members = await repository.GetGroupMembersAsync(groupId);
                if (members is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = members;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonorsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the donor access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Rights page (legacy GetDonorAccess).
        /// Request Flow: DonorController.GetRights() -> DonorService.GetRightsAsync() -> IDonorRepository.GetRightsAsync().
        /// Validation Details: DonorQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IDonorRepository.GetRightsAsync() (Donor.usp_Donor_Manage ActionId 7).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetRightsAsync(DonorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetRightsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonorsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the default date range of the donor list.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the donor list's join-date filter (every row shows on the first load).
        /// Request Flow: DonorController.GetDateRange() -> DonorService.GetDateRangeAsync() -> IDonorRepository.GetDateRangeAsync().
        /// Validation Details: None.
        /// Business Logic: Passes the result as given; an organisation without listed members is a success with both dates null.
        /// Repository Interaction: Calls IDonorRepository.GetDateRangeAsync() (Donor.usp_Donor_Manage ActionId 13).
        /// Response Details: Success with "Data Retrieved Successfully." and a ListDateRangeResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the range.</returns>
        public async Task<ResultArgs> GetDateRangeAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetDateRangeAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonorsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a donor to the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Donor (legacy save-info / Donor.SaveDonorDetails).
        /// Request Flow: DonorController.Create() -> DonorService.CreateAsync() -> IDonorRepository.CreateAsync().
        /// Validation Details: DonorCreateDTOValidator ran before the action (profile, e-mail, the strength rule of the password).
        /// Business Logic: One transaction in the procedure. Outcomes: Done (a new account with the typed password) Created; Joined (an
        /// existing account added; it keeps its password) Success; Reactivated (a deleted member restored, legacy) Success; AlreadyMember
        /// Conflict; AccountUnavailable and LookupInvalid UnprocessableEntity; any other code InternalServerError. No password is returned or
        /// mailed; the revert list of the last import is not touched.
        /// Repository Interaction: Calls IDonorRepository.CreateAsync() (Donor.usp_Donor_Manage ActionId 1).
        /// Response Details: Created "Saved Successfully." or Success with a DonorSaveResult; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateAsync(DonorCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.CreateAsync(input);
                switch ((DirectoryOutcome)saved.Outcome)
                {
                    case DirectoryOutcome.Done:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        break;
                    case DirectoryOutcome.Joined:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.DonorJoined;
                        break;
                    case DirectoryOutcome.Reactivated:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.DonorReactivated;
                        break;
                    case DirectoryOutcome.AlreadyMember:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.DonorAlreadyMember;
                        break;
                    case DirectoryOutcome.AccountUnavailable:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.AccountUnavailable;
                        break;
                    case DirectoryOutcome.LookupInvalid:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.LookupInvalid;
                        break;
                    case DirectoryOutcome.NotFound:
                    case DirectoryOutcome.EmailInUse:
                    case DirectoryOutcome.NotADonor:
                    case DirectoryOutcome.NotPromotable:
                    case DirectoryOutcome.NotDemotable:
                    case DirectoryOutcome.CannotDemoteSelf:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveDonorFailed, 0, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the photo of a member, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the Admin's donor edit (legacy DonorImageUpload / UploadFiles, which kept the client's name, stored it
        /// for the signed-in user instead of the donor and deleted a client-named file).
        /// Request Flow: DonorController.UploadPhoto() -> DonorService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IDonorRepository.SetPhotoAsync().
        /// Validation Details: DonorPhotoDTOValidator ran before the action (PNG, JPEG or GIF by extension and content, at most 1 MB).
        /// Business Logic: Saves the file as {donorId}_{guid}{ext} in DonorFilePaths.ProfilePhotoFolder, records it for a member of the token
        /// organisation, then deletes the file it replaced; when not a member or the save fails, the new file is deleted instead.
        /// Repository Interaction: Calls IDonorRepository.SetPhotoAsync() (Donor.usp_Donor_Manage ActionId 11).
        /// Response Details: Success "Updated Successfully."; BadRequest "Image Is Required."; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadPhotoAsync(DonorPhotoDTO input)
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
                    string wantedName = string.Format(CultureInfo.InvariantCulture, DonorFilePaths.StoredFileName, input.DonorId, Guid.NewGuid(), Path.GetExtension(input.File.FileName).ToLowerInvariant());
                    storedName = await fileHandler.SaveFileAsAsync(input.File, DonorFilePaths.ProfilePhotoFolder, wantedName);
                    var saved = await repository.SetPhotoAsync(input.DonorId, storedName);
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
                AppLogger.LogError(logger, ex, DonorLogMessages.PhotoFailed, input.DonorId);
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
        /// Updates the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin's donor edit (legacy updatedonorprofile, which took the donor, organisation and role from the browser).
        /// Request Flow: DonorController.Update() -> DonorService.UpdateAsync() -> IDonorRepository.UpdateAsync().
        /// Validation Details: DonorUpdateDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success; NotFound (not a member of the token organisation) NotFound; LookupInvalid
        /// UnprocessableEntity; any other code InternalServerError. The e-mail is never changed.
        /// Repository Interaction: Calls IDonorRepository.UpdateAsync() (Donor.usp_Donor_Manage ActionId 2).
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(DonorUpdateDTO input)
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
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveDonorFailed, input.DonorId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the password of a donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog (owner decision 2026-11-16: an imported donor has no password until an Admin sets one).
        /// Request Flow: DonorController.SetPassword() -> DonorService.SetPasswordAsync() -> IDonorRepository.SetPasswordAsync().
        /// Validation Details: DonorPasswordDTOValidator ran before the action (the strength rule).
        /// Business Logic: Outcomes: Done Success; NotFound (not a member of the token organisation) NotFound; NotADonor (an Admin)
        /// UnprocessableEntity; any other code InternalServerError. The password is encrypted in SQL Server and never returned.
        /// Repository Interaction: Calls IDonorRepository.SetPasswordAsync() (Donor.usp_Donor_Manage ActionId 12).
        /// Response Details: Success "Password Set Successfully."; NotFound "No Record Found."; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The donor and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetPasswordAsync(DonorPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SetPasswordAsync(input);
                switch ((DirectoryOutcome)saved.Outcome)
                {
                    case DirectoryOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.PasswordSet;
                        break;
                    case DirectoryOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DirectoryOutcome.NotADonor:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.PasswordNotSettable;
                        break;
                    case DirectoryOutcome.EmailInUse:
                    case DirectoryOutcome.AlreadyMember:
                    case DirectoryOutcome.Joined:
                    case DirectoryOutcome.Reactivated:
                    case DirectoryOutcome.NotPromotable:
                    case DirectoryOutcome.NotDemotable:
                    case DirectoryOutcome.CannotDemoteSelf:
                    case DirectoryOutcome.AccountUnavailable:
                    case DirectoryOutcome.LookupInvalid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveDonorFailed, input.DonorId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Promotes a donor or demotes an Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Promote / Demote of the donor list (legacy update-donor-permission, which accepted any role id).
        /// Request Flow: DonorController.ChangeRole() -> DonorService.ChangeRoleAsync() -> IDonorRepository.ChangeRoleAsync().
        /// Validation Details: DonorRoleDTOValidator ran before the action (role 2 or 3).
        /// Business Logic: Outcomes: Done Success; NotFound NotFound; NotPromotable, NotDemotable and CannotDemoteSelf UnprocessableEntity;
        /// any other code InternalServerError.
        /// Repository Interaction: Calls IDonorRepository.ChangeRoleAsync() (Donor.usp_Donor_Manage ActionId 6).
        /// Response Details: Success "Permission Updated Successfully."; NotFound "No Record Found."; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member and the new role.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangeRoleAsync(DonorRoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.ChangeRoleAsync(input);
                switch ((DirectoryOutcome)saved.Outcome)
                {
                    case DirectoryOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.PermissionUpdated;
                        if (input.RoleId == (int)DonorRole.Admin)
                        {
                            // A donor promoted to Admin is staff: CFR gets it when the organisation is already migrated (never changes this result).
                            await cfrSyncService.SyncSavedUserAsync(userContext.OrganizationId, input.DonorId);
                        }

                        break;
                    case DirectoryOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DirectoryOutcome.NotPromotable:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.NotPromotable;
                        break;
                    case DirectoryOutcome.NotDemotable:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.NotDemotable;
                        break;
                    case DirectoryOutcome.CannotDemoteSelf:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.CannotDemoteSelf;
                        break;
                    case DirectoryOutcome.EmailInUse:
                    case DirectoryOutcome.AlreadyMember:
                    case DirectoryOutcome.Joined:
                    case DirectoryOutcome.Reactivated:
                    case DirectoryOutcome.NotADonor:
                    case DirectoryOutcome.AccountUnavailable:
                    case DirectoryOutcome.LookupInvalid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveDonorFailed, input.DonorId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the donor access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Donor Rights (legacy SaveDonorAccess, a WHILE loop over CSV lists with the organisation from the query).
        /// Request Flow: DonorController.SaveRights() -> DonorService.SaveRightsAsync() -> IDonorRepository.SaveRightsAsync().
        /// Validation Details: DonorAccessDTOValidator ran before the action (1 to 100 distinct rows).
        /// Business Logic: Only role-3 members of the token organisation are changed; other ids are ignored.
        /// Repository Interaction: Calls IDonorRepository.SaveRightsAsync() (Donor.usp_Donor_Manage ActionId 8).
        /// Response Details: Success "Updated Successfully."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveRightsAsync(DonorAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                await repository.SaveRightsAsync(input);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveDonorRightsFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a donor from the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the donor list (legacy delete-donor, which deleted any member, Admins included).
        /// Request Flow: DonorController.Delete() -> DonorService.DeleteAsync() -> IDonorRepository.DeleteAsync().
        /// Validation Details: None.
        /// Business Logic: Outcomes: Done Success; NotFound (not a member of the token organisation) NotFound; NotADonor (an Admin)
        /// UnprocessableEntity; any other code InternalServerError. A soft delete.
        /// Repository Interaction: Calls IDonorRepository.DeleteAsync() (Donor.usp_Donor_Manage ActionId 3).
        /// Response Details: Success "Deleted Successfully."; NotFound "No Record Found."; UnprocessableEntity "Only Donors Can Be Deleted.";
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int donorId)
        {
            var result = new ResultArgs();
            try
            {
                var saved = await repository.DeleteAsync(donorId);
                switch ((DirectoryOutcome)saved.Outcome)
                {
                    case DirectoryOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DeleteSuccess;
                        break;
                    case DirectoryOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DirectoryOutcome.NotADonor:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.DonorNotDeletable;
                        break;
                    case DirectoryOutcome.EmailInUse:
                    case DirectoryOutcome.AlreadyMember:
                    case DirectoryOutcome.Joined:
                    case DirectoryOutcome.Reactivated:
                    case DirectoryOutcome.NotPromotable:
                    case DirectoryOutcome.NotDemotable:
                    case DirectoryOutcome.CannotDemoteSelf:
                    case DirectoryOutcome.AccountUnavailable:
                    case DirectoryOutcome.LookupInvalid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.DeleteFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveDonorFailed, donorId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
