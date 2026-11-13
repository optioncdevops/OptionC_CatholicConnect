namespace CatholicConnect.Parish.Application.Services.MyMinistry
{
    /// <summary>
    /// Business-logic implementation of IMyMinistryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Groups page (reads only), serves the meeting attachments of the user's ministries from the service file root, and
    ///   logs failures; the parish and the user are the token's (the legacy took the user id from the request and read any ministry by id).
    /// </summary>
    public class MyMinistryService(IMyMinistryRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<MyMinistryService> logger): IMyMinistryService
    {
        #region GET Methods

        /// <summary>
        /// Returns the cards of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Groups page.
        /// Request Flow: MyMinistryController.GetMyMinistries() -> MyMinistryService.GetMyMinistriesAsync() -> IMyMinistryRepository.GetListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The ministries of the parish in which the user holds an active member row; none is an empty list.
        /// Repository Interaction: Calls IMyMinistryRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the cards; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the cards.</returns>
        public async Task<ResultArgs> GetMyMinistriesAsync()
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
                    result.ResultData = await repository.GetListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one of the signed-in user's ministries with its member rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only detail of a card.
        /// Request Flow: MyMinistryController.GetMyMinistry() -> MyMinistryService.GetMyMinistryAsync() -> IMyMinistryRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A ministry that is not the user's is not found.
        /// Repository Interaction: Calls IMyMinistryRepository.GetByIdAsync().
        /// Response Details: Success with the ministry; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs containing the ministry.</returns>
        public async Task<ResultArgs> GetMyMinistryAsync(int id)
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
                    var ministry = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = ministry;
                    (result.StatusCode, result.StatusMessage) = ministry is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the activities of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activities grid of the detail (server-side paging; the legacy loaded every activity).
        /// Request Flow: MyMinistryController.GetMyMinistryActivities() -> MyMinistryService.GetActivitiesAsync() -> IMyMinistryRepository.GetActivitiesAsync().
        /// Validation Details: MyMinistryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A ministry that is not the user's has an empty page.
        /// Repository Interaction: Calls IMyMinistryRepository.GetActivitiesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetActivitiesAsync(MyMinistryQueryDTO query)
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
                    result.ResultData = await repository.GetActivitiesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the meetings of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes Of Meeting grid of the detail (server-side paging; the legacy loaded every meeting).
        /// Request Flow: MyMinistryController.GetMyMinistryMeetings() -> MyMinistryService.GetMeetingsAsync() -> IMyMinistryRepository.GetMeetingsAsync().
        /// Validation Details: MyMinistryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A ministry that is not the user's has an empty page.
        /// Repository Interaction: Calls IMyMinistryRepository.GetMeetingsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMeetingsAsync(MyMinistryQueryDTO query)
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
                    result.ResultData = await repository.GetMeetingsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one meeting of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only meeting page opened from the detail (legacy View of the minutes grid).
        /// Request Flow: MyMinistryController.GetMyMinistryMeeting() -> MyMinistryService.GetMeetingAsync() -> IMyMinistryRepository.GetMeetingAsync().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: A meeting of a ministry that is not the user's, or not of that ministry, is not found.
        /// Repository Interaction: Calls IMyMinistryRepository.GetMeetingAsync().
        /// Response Details: Success with the meeting; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <returns>ResultArgs containing the meeting.</returns>
        public async Task<ResultArgs> GetMeetingAsync(int ministryId, int meetingId)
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
                    var meeting = ministryId > 0 && meetingId > 0 ? await repository.GetMeetingAsync(ministryId, meetingId) : null;
                    result.ResultData = meeting;
                    (result.StatusCode, result.StatusMessage) = meeting is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one attachment of a meeting of one of the signed-in user's ministries as a PDF file.
        /// </summary>
        /// <remarks>
        /// Purpose: Download an attachment from the read-only meeting page; the browser never receives a path.
        /// Request Flow: MyMinistryController.GetMyMinistryAttachment() -> MyMinistryService.GetAttachmentAsync() -> IMyMinistryRepository.GetAttachmentFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; an attachment the user may not see, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IMyMinistryRepository.GetAttachmentFileAsync().
        /// Response Details: Success with a FileDownloadResult (application/pdf); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetAttachmentAsync(int ministryId, int meetingId, int attachmentId)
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
                    var file = ministryId > 0 && meetingId > 0 && attachmentId > 0 ? await repository.GetAttachmentFileAsync(ministryId, meetingId, attachmentId) : null;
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
    }
}
