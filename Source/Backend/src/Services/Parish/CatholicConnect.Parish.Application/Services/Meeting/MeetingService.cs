namespace CatholicConnect.Parish.Application.Services.Meeting
{
    /// <summary>
    /// Business-logic implementation of IMeetingService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the minutes of meeting, stores, serves and removes the PDF attachments under the service file root, maps the typed
    ///   procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish and the user are the token's, the ministry kind the
    ///   controller's (the legacy controller was anonymous, kept the files in the public wwwroot and deleted files named by the client).
    /// </summary>
    public class MeetingService(IMeetingRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<MeetingService> logger): IMeetingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the meetings of one ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Meetings grid of a council, association or community.
        /// Request Flow: {Kind}MeetingController.GetMeetings() -> MeetingService.GetMeetingsAsync() -> IMeetingRepository.GetListAsync().
        /// Validation Details: MeetingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; a ministry not of the parish and kind has no rows.
        /// Repository Interaction: Calls IMeetingRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMeetingsAsync(MinistryKind kind, MeetingQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMeetingsFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one meeting with its action items and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the print page.
        /// Request Flow: {Kind}MeetingController.GetMeeting() -> MeetingService.GetMeetingAsync() -> IMeetingRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A meeting of another parish or kind is not found (the legacy read had no parish filter).
        /// Repository Interaction: Calls IMeetingRepository.GetByIdAsync().
        /// Response Details: Success with the meeting; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>ResultArgs containing the meeting.</returns>
        public async Task<ResultArgs> GetMeetingAsync(MinistryKind kind, int id)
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
                    var meeting = id > 0 ? await repository.GetByIdAsync(kind, id) : null;
                    result.ResultData = meeting;
                    (result.StatusCode, result.StatusMessage) = meeting is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMeetingsFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the ministry and the responsible person choices of the meeting form.
        /// </summary>
        /// <remarks>
        /// Purpose: The form header (the ministry's name, establishment date and status) and the Responsible Person select of the action items.
        /// Request Flow: {Kind}MeetingController.GetMeetingOptions() -> MeetingService.GetOptionsAsync() -> IMeetingRepository.GetOptionsAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A ministry that is not a live one of the parish and kind is not found.
        /// Repository Interaction: Calls IMeetingRepository.GetOptionsAsync().
        /// Response Details: Success with the ministry and the choices; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="ministryId">The ministry.</param>
        /// <returns>ResultArgs containing the ministry and the choices.</returns>
        public async Task<ResultArgs> GetOptionsAsync(MinistryKind kind, int ministryId)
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
                    var options = ministryId > 0 ? await repository.GetOptionsAsync(kind, ministryId) : null;
                    result.ResultData = options?.Ministry is null ? null : options;
                    (result.StatusCode, result.StatusMessage) = options?.Ministry is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMeetingsFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one attachment of a meeting as a PDF file.
        /// </summary>
        /// <remarks>
        /// Purpose: Open an attachment from the meeting form or the print page; the browser never receives a path (the legacy served the public wwwroot folder).
        /// Request Flow: {Kind}MeetingController.GetMeetingAttachment() -> MeetingService.GetAttachmentAsync() -> IMeetingRepository.GetAttachmentFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; an attachment of another meeting, parish or kind, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IMeetingRepository.GetAttachmentFileAsync().
        /// Response Details: Success with a FileDownloadResult (application/pdf); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId)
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
                    var file = meetingId > 0 && attachmentId > 0 ? await repository.GetAttachmentFileAsync(kind, meetingId, attachmentId) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.MeetingAttachmentFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.MeetingAttachmentMissing, attachmentId, meetingId);
                    }

                    if (content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = ParishFilePaths.PdfContentType };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMeetingAttachmentFailed, attachmentId, meetingId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a meeting with its action items.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: {Kind}MeetingController.SaveMeeting() -> MeetingService.AddMeetingAsync() -> IMeetingRepository.AddAsync().
        /// Validation Details: MeetingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IMeetingRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form with the ministry.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddMeetingAsync(MinistryKind kind, MeetingDTO input)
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
                    var saved = await repository.AddAsync(kind, input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((MeetingSaveStatus)saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMeetingFailed, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores an uploaded PDF file and records it as an attachment of a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload of the meeting form.
        /// Request Flow: {Kind}MeetingController.SaveMeetingAttachment() -> MeetingService.AddAttachmentAsync() -> IFileHandlerService.SaveFileAsAsync() and IMeetingRepository.AddAttachmentAsync().
        /// Validation Details: MeetingAttachmentDTOValidator ran before the action (a PDF by signature and extension, at most 3 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the attachment folder, then records it; the file of a refused or failed insert is removed.
        /// Repository Interaction: Calls IMeetingRepository.AddAttachmentAsync().
        /// Response Details: Created with the new id and "Saved Successfully."; BadRequest; UnAuthorized; NotFound; Conflict (5 files already, or the ministry is
        /// inactive); InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The meeting and the file.</param>
        /// <returns>ResultArgs with the outcome and the new attachment identifier.</returns>
        public async Task<ResultArgs> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.File is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.MeetingAttachmentRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.File, ParishFilePaths.MeetingAttachmentFolder, $"{Guid.NewGuid():N}{MeetingLimits.PdfExtension}");
                    var saved = await repository.AddAttachmentAsync(kind, new MeetingAttachmentSaveDTO { MeetingId = input.MeetingId, OriginalFileName = Path.GetFileName(input.File.FileName), StoredFileName = storedName, SizeBytes = input.File.Length });
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((MeetingSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    staleFile = saved.Result > 0 ? null : storedName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMeetingAttachmentFailed, input.MeetingId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.MeetingAttachmentFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.MeetingAttachmentCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a meeting and replaces its action items.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: {Kind}MeetingController.UpdateMeeting() -> MeetingService.UpdateMeetingAsync() -> IMeetingRepository.UpdateAsync().
        /// Validation Details: MeetingUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); the ministry is the row's.
        /// Repository Interaction: Calls IMeetingRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMeetingAsync(MinistryKind kind, MeetingUpdateDTO input)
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
                    var saved = await repository.UpdateAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = (MeetingSaveStatus)saved.Result == MeetingSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((MeetingSaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMeetingFailed, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the meetings grid.
        /// Request Flow: {Kind}MeetingController.DeleteMeeting() -> MeetingService.DeleteMeetingAsync() -> IMeetingRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); refused while the ministry is inactive; the attachment rows and files stay with the deleted
        /// meeting (soft delete).
        /// Repository Interaction: Calls IMeetingRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMeetingAsync(MinistryKind kind, int id)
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
                    var status = id > 0 ? (MeetingSaveStatus)(await repository.DeleteAsync(kind, id)).Result : MeetingSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == MeetingSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMeetingFailed, id, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes an attachment of a meeting and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of an attachment on the meeting form.
        /// Request Flow: {Kind}MeetingController.DeleteMeetingAttachment() -> MeetingService.RemoveAttachmentAsync() -> IMeetingRepository.RemoveAttachmentAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: Removes the row first, then the file it named (never a name from the request); a file that cannot be removed is logged and does not
        /// fail the call; refused while the ministry is inactive.
        /// Repository Interaction: Calls IMeetingRepository.RemoveAttachmentAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId)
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
                    var removed = meetingId > 0 && attachmentId > 0 ? await repository.RemoveAttachmentAsync(kind, meetingId, attachmentId) : new MeetingAttachmentDeleteResult();
                    var status = (MeetingSaveStatus)removed.Result;
                    (result.StatusCode, result.StatusMessage) = status == MeetingSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                    staleFile = status == MeetingSaveStatus.Done ? removed.StoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMeetingAttachmentFailed, attachmentId, meetingId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.MeetingAttachmentFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.MeetingAttachmentCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_Meeting_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(MeetingSaveStatus status)
        {
            return status switch
            {
                MeetingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MeetingSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.MeetingExists),
                MeetingSaveStatus.MinistryInactive => (ErrorCodes.Conflict, ParishMessages.MeetingMinistryInactive),
                MeetingSaveStatus.TooManyAttachments => (ErrorCodes.Conflict, ParishMessages.MeetingAttachmentLimitReached),
                MeetingSaveStatus.StartsBeforeEstablishment => (ErrorCodes.UnprocessableEntity, ParishMessages.MeetingBeforeEstablishment),
                MeetingSaveStatus.ResponsibleInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.MeetingResponsibleInvalid),
                MeetingSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
