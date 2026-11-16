namespace CatholicConnect.Diocese.Application.Services.Meeting
{
    /// <summary>
    /// Business-logic implementation of IMeetingService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the minutes-of-meeting screens of every ministry kind, maps the procedure results to messages (MeetingStatusMap), writes and removes
    ///   the attachment files under the service's own folder with names it generates, and logs failures.
    /// </summary>
    public class MeetingService(IMeetingRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<MeetingService> logger): IMeetingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the meetings of one ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes of Meeting tab list.
        /// Request Flow: Meeting controller GetMeetings() -> MeetingService.GetMeetingListAsync() -> IMeetingRepository.GetMeetingListAsync().
        /// Validation Details: MeetingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the ministry kind, the ministry, paging, search and sort on as given; a ministry of another diocese or kind gives an empty page.
        /// Repository Interaction: Calls IMeetingRepository.GetMeetingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="query">The ministry and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMeetingListAsync(MinistryKind kind, MeetingQueryDTO query)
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
                    result.ResultData = await repository.GetMeetingListAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMeetingsFailed, kind, query.OwnerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one meeting with its action items and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the meeting form and the view page.
        /// Request Flow: Meeting controller GetMeeting() -> MeetingService.GetMeetingByIdAsync() -> IMeetingRepository.GetMeetingByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A meeting of another diocese or ministry kind, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IMeetingRepository.GetMeetingByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>ResultArgs containing the meeting.</returns>
        public async Task<ResultArgs> GetMeetingByIdAsync(MinistryKind kind, int id)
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
                    var meeting = await repository.GetMeetingByIdAsync(kind, id);
                    result.StatusCode = meeting is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = meeting is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = meeting;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMeetingFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the ministry and the people that may be responsible for an action item.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Responsible Person list and the date limits of the meeting form.
        /// Request Flow: Meeting controller GetMeetingOptions() -> MeetingService.GetMeetingOptionsAsync() -> IMeetingRepository.GetMeetingOptionsAsync().
        /// Validation Details: MeetingPersonQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A ministry that is not a live one of the diocese and kind answers NotFound.
        /// Repository Interaction: Calls IMeetingRepository.GetMeetingOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="query">The ministry, the search prefix and the number of rows.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetMeetingOptionsAsync(MinistryKind kind, MeetingPersonQueryDTO query)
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
                    var options = await repository.GetMeetingOptionsAsync(kind, query);
                    result.StatusCode = options.Ministry is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = options.Ministry is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = options.Ministry is null ? null : options;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMeetingOptionsFailed, kind, query.OwnerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the PDF file of one attachment of one meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: Download an attachment.
        /// Request Flow: Meeting controller GetMeetingAttachment() -> MeetingService.GetAttachmentAsync() -> IMeetingRepository.GetAttachmentFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: MeetingAttachmentKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The row is found by attachment, meeting and diocese; the stored name comes from that row (a name generated by the server), never from the request.
        /// Repository Interaction: Calls IMeetingRepository.GetAttachmentFileAsync().
        /// Response Details: Success with a FileDownloadResult (application/pdf, the client's file name); UnAuthorized; NotFound (no row, or the stored file is missing: logged); InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="key">The meeting and the attachment.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var file = await repository.GetAttachmentFileAsync(kind, key);
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(DioceseFilePaths.MeetingFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.MeetingFileMissing, file.StoredFileName, key.MeetingId);
                    }

                    if (file is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = MeetingLimits.PdfContentType, FileName = file.OriginalFileName };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.MeetingAttachmentFailed, key.AttachmentId, key.MeetingId);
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
        /// Request Flow: Meeting controller SaveMeeting() -> MeetingService.AddMeetingAsync() -> IMeetingRepository.AddMeetingAsync().
        /// Validation Details: MeetingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a refusal is mapped by MeetingStatusMap.
        /// Repository Interaction: Calls IMeetingRepository.AddMeetingAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="input">The values of the new meeting.</param>
        /// <returns>ResultArgs with the outcome.</returns>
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
                    int saved = await repository.AddMeetingAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = MeetingStatusMap.DescribeAdd(saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveMeetingFailed, kind, input.OwnerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds one PDF attachment to a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload.
        /// Request Flow: Meeting controller SaveMeetingAttachment() -> MeetingService.SaveAttachmentAsync() -> IFileHandlerService.SaveFileAsAsync() and IMeetingRepository.AddAttachmentAsync().
        /// Validation Details: MeetingAttachmentDTOValidator ran before the action (PDF by extension and signature, under 3 MB); the request must carry a user and a file.
        /// Business Logic: The stored name is a new GUID with the extension .pdf (never the client's name or extension); the client's file name is kept for display with any folder part removed;
        /// when the procedure refuses the row (not found, inactive, five already) or anything fails, the stored file is removed again.
        /// Repository Interaction: Calls IMeetingRepository.AddAttachmentAsync().
        /// Response Details: Created with a MeetingAttachmentResult and "Saved Successfully."; UnAuthorized; BadRequest; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="input">The meeting and the uploaded file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAttachmentAsync(MinistryKind kind, MeetingAttachmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            bool keep = false;
            try
            {
                if (userContext.UserId <= 0 || input.File is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : DioceseMessages.MeetingFileRequired;
                }
                else
                {
                    storedName = $"{Guid.NewGuid():N}{MeetingLimits.PdfExtension}";
                    await fileHandler.SaveFileAsAsync(input.File, DioceseFilePaths.MeetingFolder, storedName);
                    var record = new MeetingAttachmentRecordDTO
                    {
                        MeetingId = input.MeetingId,
                        OriginalFileName = Path.GetFileName(input.File.FileName),
                        StoredFileName = storedName,
                        SizeBytes = (int)input.File.Length
                    };
                    int saved = await repository.AddAttachmentAsync(kind, record);
                    (result.StatusCode, result.StatusMessage) = MeetingStatusMap.DescribeAdd(saved);
                    keep = saved > 0;
                    result.ResultData = saved > 0 ? new MeetingAttachmentResult { Id = saved, OriginalFileName = record.OriginalFileName, SizeBytes = record.SizeBytes } : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.MeetingAttachmentFailed, 0, input.MeetingId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (storedName is not null && !keep)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.MeetingFolder, storedName));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DioceseLogMessages.MeetingFileCleanupFailed, storedName);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a meeting and, when given, replaces its action items.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Meeting controller UpdateMeeting() -> MeetingService.UpdateMeetingAsync() -> IMeetingRepository.UpdateMeetingAsync().
        /// Validation Details: MeetingUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; a refusal is mapped by MeetingStatusMap.
        /// Repository Interaction: Calls IMeetingRepository.UpdateMeetingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="input">The identifier and the new values.</param>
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
                    var status = await repository.UpdateMeetingAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = MeetingStatusMap.DescribeUpdate(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateMeetingFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a meeting (soft delete) and removes the files of its attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Minutes of Meeting tab.
        /// Request Flow: Meeting controller DeleteMeeting() -> MeetingService.DeleteMeetingAsync() -> IMeetingRepository.GetFileNamesAsync(), DeleteMeetingAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The stored names are read first (from the database, scoped to the diocese); after a successful delete each file is removed, a file that cannot be removed is logged and does not fail the call.
        /// Repository Interaction: Calls IMeetingRepository.GetFileNamesAsync() and IMeetingRepository.DeleteMeetingAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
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
                    var names = await repository.GetFileNamesAsync(kind, id);
                    var status = await repository.DeleteMeetingAsync(kind, id);
                    (result.StatusCode, result.StatusMessage) = MeetingStatusMap.DescribeDelete(status);
                    if (status == MeetingSaveStatus.Done)
                    {
                        foreach (string name in names)
                        {
                            try
                            {
                                fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.MeetingFolder, name));
                            }
                            catch (Exception ex)
                            {
                                AppLogger.LogWarning(logger, ex, DioceseLogMessages.MeetingFileCleanupFailed, name);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteMeetingFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes one attachment of one meeting and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment removal.
        /// Request Flow: Meeting controller DeleteMeetingAttachment() -> MeetingService.DeleteAttachmentAsync() -> IMeetingRepository.RemoveAttachmentAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: MeetingAttachmentKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The row is removed only when it belongs to the named meeting of the diocese; the stored name comes from the database, never from the request, so no client value reaches the file system.
        /// Repository Interaction: Calls IMeetingRepository.RemoveAttachmentAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="key">The meeting and the attachment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var removed = await repository.RemoveAttachmentAsync(kind, key);
                    (result.StatusCode, result.StatusMessage) = MeetingStatusMap.DescribeDelete((MeetingSaveStatus)removed.Result);
                    if (removed.Result == (int)MeetingSaveStatus.Done && removed.StoredFileName is not null)
                    {
                        try
                        {
                            fileHandler.DeleteFile(Path.Combine(DioceseFilePaths.MeetingFolder, removed.StoredFileName));
                        }
                        catch (Exception ex)
                        {
                            AppLogger.LogWarning(logger, ex, DioceseLogMessages.MeetingFileCleanupFailed, removed.StoredFileName);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.MeetingAttachmentFailed, key.AttachmentId, key.MeetingId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
