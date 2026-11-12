namespace CatholicConnect.Parish.Application.Services.Member
{
    /// <summary>
    /// Business-logic implementation of IMemberService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Members and Archived Users screens, stores and removes the member photo files under the service file root, maps
    ///   the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish and the caller are the signed-in user's and
    ///   a password never appears in any answer.
    /// </summary>
    public class MemberService(IMemberRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<MemberService> logger): IMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the live, not archived members of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members grid (server-side paging, search and sort).
        /// Request Flow: MemberController.GetMembers() -> MemberService.GetMemberListAsync() -> IMemberRepository.GetMemberListAsync().
        /// Validation Details: MemberQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, search and sort on as given; a caller of the Member role sees the own family only.
        /// Repository Interaction: Calls IMemberRepository.GetMemberListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMemberListAsync(MemberQueryDTO query)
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
                    result.ResultData = await repository.GetMemberListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMembersFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the archived members of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Archived Users grid.
        /// Request Flow: MemberController.GetArchivedMembers() -> MemberService.GetArchivedListAsync() -> IMemberRepository.GetArchivedListAsync().
        /// Validation Details: MemberQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The archived rows only, latest archived first by default.
        /// Repository Interaction: Calls IMemberRepository.GetArchivedListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetArchivedListAsync(MemberQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetArchivedMembersFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one member of the parish with its sacrament summary.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: MemberController.GetMember() -> MemberService.GetMemberByIdAsync() -> IMemberRepository.GetMemberByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A member of another parish answers NotFound with "No Record Found."; the password is never part of the answer.
        /// Repository Interaction: Calls IMemberRepository.GetMemberByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member and the sacraments.</returns>
        public async Task<ResultArgs> GetMemberByIdAsync(int id)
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
                    var member = await repository.GetMemberByIdAsync(id);
                    result.StatusCode = member is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = member is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = member;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMemberFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the member form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family and lookup selects and the code setting.
        /// Request Flow: MemberController.GetMemberOptions() -> MemberService.GetOptionsAsync() -> IMemberRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IMemberRepository.GetOptionsAsync().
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMemberOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of a member of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the member form; the browser never receives a file path.
        /// Request Flow: MemberController.GetMemberPhoto() -> MemberService.GetPhotoAsync() -> IMemberRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a member without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IMemberRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member identifier.</param>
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
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.MemberPhotoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.MemberPhotoMissing, id);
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMemberPhotoFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member of the parish, with its photo and its sign-in account when access is given.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: MemberController.SaveMember() -> MemberService.AddMemberAsync() -> IFileHandlerService.SaveFileAsAsync() and IMemberRepository.AddMemberAsync().
        /// Validation Details: MemberDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores a new photo under a server-chosen name before the save, maps the procedure outcome (Created with the new id, Conflict for a used
        /// code or sign-in e-mail, UnprocessableEntity for the family, the lookups or missing sign-in data) and removes the new file after a refusal.
        /// Repository Interaction: Calls IMemberRepository.AddMemberAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddMemberAsync(MemberDTO input)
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
                    var saved = await repository.AddMemberAsync(input, photoName);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((MemberSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                        staleFile = photoName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMemberFailed, userContext.ParishId, userContext.UserId);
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
        /// Updates a member of the parish, with a new or removed photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: MemberController.UpdateMember() -> MemberService.UpdateMemberAsync() -> IFileHandlerService.SaveFileAsAsync() and IMemberRepository.UpdateMemberAsync().
        /// Validation Details: MemberUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores a new photo under a server-chosen name before the save, maps the procedure outcome, and removes the previous photo after a
        /// successful replacement or removal, or the new file after a refusal; an empty password keeps the current one.
        /// Repository Interaction: Calls IMemberRepository.UpdateMemberAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMemberAsync(MemberUpdateDTO input)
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
                    var saved = await repository.UpdateMemberAsync(input, photoName);
                    if ((MemberSaveStatus)saved.Result == MemberSaveStatus.Done)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        staleFile = saved.PreviousPhotoFileName;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((MemberSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                        staleFile = photoName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateMemberFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = photoName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Archives a member of the parish who is not the head of a family.
        /// </summary>
        /// <remarks>
        /// Purpose: The archive action of the Members grid.
        /// Request Flow: MemberController.ArchiveMember() -> MemberService.ArchiveMemberAsync() -> IMemberRepository.ArchiveMemberAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success "Archived Successfully.", NotFound, Conflict for the head of a family); the sign-in account
        /// is switched off (the legacy wrote any client-chosen value for any user, which is not reproduced).
        /// Repository Interaction: Calls IMemberRepository.ArchiveMemberAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ArchiveMemberAsync(int id)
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
                    var archived = await repository.ArchiveMemberAsync(id);
                    (result.StatusCode, result.StatusMessage) = (MemberSaveStatus)archived.Result switch
                    {
                        MemberSaveStatus.Done => (ErrorCodes.Success, ParishMessages.ArchivedSuccessfully),
                        MemberSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        MemberSaveStatus.IsFamilyHead => (ErrorCodes.Conflict, ParishMessages.MemberIsHead),
                        MemberSaveStatus.CodeExists or MemberSaveStatus.LoginEmailExists or MemberSaveStatus.LookupInvalid or MemberSaveStatus.PasswordRequired or MemberSaveStatus.FamilyInactive or MemberSaveStatus.CodeRequired or MemberSaveStatus.FamilyInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ArchiveMemberFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Restores an archived member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The restore action of the Archived Users grid.
        /// Request Flow: MemberController.RestoreMember() -> MemberService.RestoreMemberAsync() -> IMemberRepository.RestoreMemberAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success "Restored Successfully.", NotFound when the member is not archived in the parish); the sign-in
        /// account comes back when the member and the family are active.
        /// Repository Interaction: Calls IMemberRepository.RestoreMemberAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RestoreMemberAsync(int id)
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
                    var restored = await repository.RestoreMemberAsync(id);
                    (result.StatusCode, result.StatusMessage) = (MemberSaveStatus)restored.Result switch
                    {
                        MemberSaveStatus.Done => (ErrorCodes.Success, ParishMessages.RestoredSuccessfully),
                        MemberSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        MemberSaveStatus.CodeExists or MemberSaveStatus.LoginEmailExists or MemberSaveStatus.LookupInvalid or MemberSaveStatus.PasswordRequired or MemberSaveStatus.FamilyInactive or MemberSaveStatus.IsFamilyHead or MemberSaveStatus.CodeRequired or MemberSaveStatus.FamilyInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.RestoreMemberFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a member of the parish who is not the head of a family.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members grid.
        /// Request Flow: MemberController.DeleteMember() -> MemberService.DeleteMemberAsync() -> IMemberRepository.DeleteMemberAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound, Conflict for the head of a family); the sign-in account is deleted with the member and
        /// the photo file stays with the soft-deleted row.
        /// Repository Interaction: Calls IMemberRepository.DeleteMemberAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMemberAsync(int id)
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
                    var deleted = await repository.DeleteMemberAsync(id);
                    (result.StatusCode, result.StatusMessage) = (MemberSaveStatus)deleted.Result switch
                    {
                        MemberSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        MemberSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        MemberSaveStatus.IsFamilyHead => (ErrorCodes.Conflict, ParishMessages.MemberIsHead),
                        MemberSaveStatus.CodeExists or MemberSaveStatus.LoginEmailExists or MemberSaveStatus.LookupInvalid or MemberSaveStatus.PasswordRequired or MemberSaveStatus.FamilyInactive or MemberSaveStatus.CodeRequired or MemberSaveStatus.FamilyInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMemberFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Stores a new photo under a server-chosen name in the member photo folder.
        /// </summary>
        /// <param name="photo">The uploaded photo, or null.</param>
        /// <returns>The stored file name, or null when no photo was uploaded.</returns>
        public async Task<string?> StorePhotoAsync(IFormFile? photo)
        {
            return photo is { Length: > 0 } ? await fileHandler.SaveFileAsAsync(photo, ParishFilePaths.MemberPhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(photo.FileName).ToLowerInvariant()}") : null;
        }

        /// <summary>
        /// Removes a photo file that no row points at any more (the previous photo after a replacement, or the new file after a refusal); a failure is logged
        /// and never changes the answer.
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
                fileHandler.DeleteFile(Path.Combine(ParishFilePaths.MemberPhotoFolder, staleFile));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, ParishLogMessages.MemberPhotoCleanupFailed, staleFile);
            }
        }

        /// <summary>
        /// Maps a refused save outcome of the member procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(MemberSaveStatus status, string fallback)
        {
            return status switch
            {
                MemberSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.MemberCodeExists),
                MemberSaveStatus.LoginEmailExists => (ErrorCodes.Conflict, ParishMessages.LoginEmailExists),
                MemberSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MemberLookupInvalid),
                MemberSaveStatus.PasswordRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.SignInDataRequired),
                MemberSaveStatus.FamilyInactive => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyInactive),
                MemberSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.MemberCodeRequired),
                MemberSaveStatus.FamilyInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyInvalid),
                MemberSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MemberSaveStatus.IsFamilyHead or MemberSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
