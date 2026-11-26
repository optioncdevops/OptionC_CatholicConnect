namespace CatholicConnect.DPCommon.Application.Services.ReligiousPerson
{
    /// <summary>
    /// Business-logic implementation of IReligiousPersonService for the DPCommon library (the religious women, religious men and seminarians shared by the Diocese
    /// and Parish portals).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the three pages of both portals, stores and removes the photo files under the shared file root (decision P28), maps the
    ///   typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the diocese, the parish and the caller come from the token and a
    ///   password never appears in any answer.
    /// </summary>
    public class ReligiousPersonService(IReligiousPersonRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ReligiousPersonService> logger): IReligiousPersonService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the live people of the type in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the page (server-side paging, search and sort).
        /// Request Flow: {Type}Controller.GetPeople() -> ReligiousPersonService.GetListAsync() -> IReligiousPersonRepository.GetListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, search and sort on as given.
        /// Repository Interaction: Calls IReligiousPersonRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(int personType, ReligiousPersonQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(personType, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetReligiousPeopleFailed, personType, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one person of the type in the scope with the sacraments and the two grids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: {Type}Controller.GetPerson() -> ReligiousPersonService.GetByIdAsync() -> IReligiousPersonRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A person of another scope or type answers NotFound with "No Record Found."; the password is never part of the answer.
        /// Repository Interaction: Calls IReligiousPersonRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the person.</returns>
        public async Task<ResultArgs> GetByIdAsync(int personType, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var person = await repository.GetByIdAsync(personType, id);
                    result.StatusCode = person is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = person is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = person;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetReligiousPersonFailed, id, personType);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the form for the type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and of the grid dialogs.
        /// Request Flow: {Type}Controller.GetPersonOptions() -> ReligiousPersonService.GetOptionsAsync() -> IReligiousPersonRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IReligiousPersonRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync(int personType)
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
                    result.ResultData = await repository.GetOptionsAsync(personType);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetReligiousOptionsFailed, personType);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of a person of the type in the scope as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the form; the browser never receives a file path.
        /// Request Flow: {Type}Controller.GetPhoto() -> ReligiousPersonService.GetPhotoAsync() -> IReligiousPersonRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the shared file root only; a person without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IReligiousPersonRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetPhotoAsync(int personType, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    string? fileName = await repository.GetPhotoFileNameAsync(personType, id);
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.PeoplePhotoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.ReligiousPhotoMissing, id);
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
                            ContentType = string.Equals(Path.GetExtension(fileName), ReligiousPersonLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? DPCommonFilePaths.PngContentType : DPCommonFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetReligiousPhotoFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a person of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: {Type}Controller.SavePerson() -> ReligiousPersonService.AddAsync() -> IReligiousPersonRepository.AddAsync().
        /// Validation Details: ReligiousPersonDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id, Conflict for a used contact or sign-in e-mail, UnprocessableEntity for the parish,
        /// mission parish, designation, blood group, addresses, grids or missing sign-in data). The legacy saved through an anonymous API without a transaction.
        /// Repository Interaction: Calls IReligiousPersonRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(int personType, ReligiousPersonDTO input)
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
                    var saved = await repository.AddAsync(personType, input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((ReligiousPersonSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveReligiousPersonFailed, personType, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the photo of a person of the type in the scope, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Photo button of the edit form.
        /// Request Flow: {Type}Controller.UploadPhoto() -> ReligiousPersonService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IReligiousPersonRepository.SetPhotoAsync().
        /// Validation Details: ReligiousPersonPhotoDTOValidator ran before the action (PNG or JPEG by signature, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the shared folder before the save, removes the previous file after the save, or the new
        /// file when the person is not found.
        /// Repository Interaction: Calls IReligiousPersonRepository.SetPhotoAsync().
        /// Response Details: Success with "Photo Uploaded Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="input">The person and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadPhotoAsync(int personType, ReligiousPersonPhotoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? photoName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.Photo is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    photoName = await fileHandler.SaveFileAsAsync(input.Photo, DPCommonFilePaths.PeoplePhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Photo.FileName).ToLowerInvariant()}");
                    var saved = await repository.SetPhotoAsync(personType, input.Id, photoName);
                    if ((ReligiousPersonSaveStatus)saved.Result == ReligiousPersonSaveStatus.Done)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DPCommonMessages.PhotoUploaded;
                        staleFile = saved.PreviousPhotoFileName;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        staleFile = photoName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UploadReligiousPhotoFailed, input.Id, userContext.UserId);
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
        /// Updates a person of the type in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form; an empty password keeps the current one and the photo is not touched.
        /// Request Flow: {Type}Controller.UpdatePerson() -> ReligiousPersonService.UpdateAsync() -> IReligiousPersonRepository.UpdateAsync().
        /// Validation Details: ReligiousPersonUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as for an add, and NotFound for a person of another scope or type.
        /// Repository Interaction: Calls IReligiousPersonRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(int personType, ReligiousPersonUpdateDTO input)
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
                    var saved = await repository.UpdateAsync(personType, input);
                    (result.StatusCode, result.StatusMessage) = (ReligiousPersonSaveStatus)saved.Result == ReligiousPersonSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((ReligiousPersonSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateReligiousPersonFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of a person of the type in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo button of the edit form.
        /// Request Flow: {Type}Controller.RemovePhoto() -> ReligiousPersonService.RemovePhotoAsync() -> IReligiousPersonRepository.RemovePhotoAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the photo of the row and removes the file; a person without a photo answers NotFound.
        /// Repository Interaction: Calls IReligiousPersonRepository.RemovePhotoAsync().
        /// Response Details: Success with "Photo Removed Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemovePhotoAsync(int personType, int id)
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
                    var removed = await repository.RemovePhotoAsync(personType, id);
                    bool done = (ReligiousPersonSaveStatus)removed.Result == ReligiousPersonSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? DPCommonMessages.PhotoRemoved : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.PreviousPhotoFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.RemoveReligiousPhotoFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Deletes a person of the type in the scope with the sign-in account and the photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: {Type}Controller.DeletePerson() -> ReligiousPersonService.DeleteAsync() -> IReligiousPersonRepository.DeleteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound) and removes the photo file after the delete. The legacy deleted any user by id through
        /// an anonymous API.
        /// Repository Interaction: Calls IReligiousPersonRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int personType, int id)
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
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var deleted = await repository.DeleteAsync(personType, id);
                    bool done = (ReligiousPersonSaveStatus)deleted.Result == ReligiousPersonSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                    staleFile = done ? deleted.PreviousPhotoFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteReligiousPersonFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Removes a photo file that no row points at any more (the previous photo after a replacement, a removal or a delete, or the new file when the person was
        /// not found); a failure is logged and never changes the answer.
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
                fileHandler.DeleteFile(Path.Combine(DPCommonFilePaths.PeoplePhotoFolder, staleFile));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, DPCommonLogMessages.ReligiousPhotoCleanupFailed, staleFile);
            }
        }

        /// <summary>
        /// Maps a refused outcome of the religious person procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(ReligiousPersonSaveStatus status, string fallback)
        {
            return status switch
            {
                ReligiousPersonSaveStatus.LoginEmailExists => (ErrorCodes.Conflict, DPCommonMessages.LoginEmailExists),
                ReligiousPersonSaveStatus.EmailExists => (ErrorCodes.Conflict, DPCommonMessages.ReligiousEmailExists),
                ReligiousPersonSaveStatus.BloodGroupRequired => (ErrorCodes.UnprocessableEntity, DPCommonMessages.BloodGroupRequired),
                ReligiousPersonSaveStatus.SignInDataRequired => (ErrorCodes.UnprocessableEntity, DPCommonMessages.SignInDataRequired),
                ReligiousPersonSaveStatus.GridInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.GridInvalid),
                ReligiousPersonSaveStatus.CountryInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CountryInvalid),
                ReligiousPersonSaveStatus.MailingStateRequired or ReligiousPersonSaveStatus.PhysicalStateRequired => (ErrorCodes.UnprocessableEntity, DPCommonMessages.StateRequired),
                ReligiousPersonSaveStatus.MailingStateNotInCountry or ReligiousPersonSaveStatus.PhysicalStateNotInCountry => (ErrorCodes.UnprocessableEntity, DPCommonMessages.StateNotInCountry),
                ReligiousPersonSaveStatus.DesignationInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.DesignationInvalid),
                ReligiousPersonSaveStatus.MissionParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.ReligiousMissionParishInvalid),
                ReligiousPersonSaveStatus.ParishRequired => (ErrorCodes.UnprocessableEntity, DPCommonMessages.ReligiousParishRequired),
                ReligiousPersonSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.ReligiousParishInvalid),
                ReligiousPersonSaveStatus.TypeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.ReligiousTypeInvalid),
                ReligiousPersonSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                ReligiousPersonSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
