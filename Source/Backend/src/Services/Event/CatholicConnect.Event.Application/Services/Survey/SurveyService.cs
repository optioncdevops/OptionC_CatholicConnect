namespace CatholicConnect.Event.Application.Services.Survey
{
    /// <summary>
    /// Business-logic implementation of ISurveyService for the Event microservice (decisions P9-1 to P9-9).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Surveys page, maps the typed procedure outcomes (SurveySaveStatus) to catalog messages and explicit status codes, keeps
    ///   the cover image files under the service file root and logs failures; the parish and the user are the ones of the token (in the repository).
    /// </summary>
    public class SurveyService(ISurveyRepository repository, IEventSurveyRepository eventRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<SurveyService> logger): ISurveyService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the surveys of a tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys page (Event Surveys and Default Surveys tabs).
        /// Request Flow: SurveyController.GetSurveys() -> SurveyService.GetSurveyListAsync() -> ISurveyRepository.GetSurveyListAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the tab, filters, search, sort and paging as given.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyListAsync().
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult of SurveyRowResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, filters, paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSurveyListAsync(SurveyQueryDTO query)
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
                    result.ResultData = await repository.GetSurveyListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSurveysFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one survey for the builder, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms of the survey builder.
        /// Request Flow: SurveyController.GetSurveyById() -> SurveyService.GetSurveyByIdAsync() -> ISurveyRepository.GetSurveyByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Id 0 answers the blank form with the events of the parish; a survey of another parish, a deleted one or a negative id answers NotFound.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and a SurveyEditResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier, or 0.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetSurveyByIdAsync(int id)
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
                    var form = await repository.GetSurveyByIdAsync(id);
                    bool missing = id != 0 && form.Survey is null;
                    result.StatusCode = missing ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = missing ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = missing ? null : form;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSurveyByIdFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the cover image of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover image on the survey cards and in the builder.
        /// Request Flow: SurveyController.GetSurveyImage() -> SurveyService.GetSurveyImageAsync() -> ISurveyRepository.GetSurveyImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The file name is read from the database, the bytes from EventFilePaths.SurveyFolder under the service file root; a missing record or file answers NotFound
        /// (a record whose file is missing is logged).
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyImageFileNameAsync().
        /// Response Details: Success with "Data retrieved successfully." and a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetSurveyImageAsync(int id)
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
                    var found = await repository.GetSurveyImageFileNameAsync(id);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.SurveyFolder, found.FileName);
                    if (found.FileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, EventLogMessages.EventFileMissing, found.FileName, id);
                    }

                    if (found.FileName is null || content is null)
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
                            ContentType = string.Equals(Path.GetExtension(found.FileName), EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.PngContentType : EventFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSurveyImageFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the results of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Results page.
        /// Request Flow: SurveyController.GetSurveyResults() -> SurveyService.GetSurveyResultsAsync() -> ISurveyRepository.GetSurveyResultsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The event filter applies to a default survey; a survey of another parish answers NotFound.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyResultsAsync().
        /// Response Details: Success with "Data retrieved successfully." and a SurveyReportResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event of a default survey, or null for every event.</param>
        /// <returns>ResultArgs containing the results.</returns>
        public async Task<ResultArgs> GetSurveyResultsAsync(int id, int? eventId)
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
                    var report = await repository.GetSurveyResultsAsync(id, eventId);
                    result.StatusCode = report is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = report is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = report;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSurveyResultsFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the text answers of a question.
        /// </summary>
        /// <remarks>
        /// Purpose: The text answers of the Survey Results page.
        /// Request Flow: SurveyController.GetSurveyTextAnswers() -> SurveyService.GetSurveyTextAnswersAsync() -> ISurveyRepository.GetSurveyTextAnswersAsync().
        /// Validation Details: SurveyTextAnswerQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Newest first, paged in SQL; a survey or question that is not of the parish gives an empty page.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyTextAnswersAsync().
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult of SurveyTextAnswerResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The survey, question, event and paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSurveyTextAnswersAsync(SurveyTextAnswerQueryDTO query)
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
                    result.ResultData = await repository.GetSurveyTextAnswersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSurveyTextAnswersFailed, query.QuestionId, query.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the respondents of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The respondent list of the Survey Results page.
        /// Request Flow: SurveyController.GetSurveyRespondents() -> SurveyService.GetSurveyRespondentsAsync() -> ISurveyRepository.GetSurveyRespondentsAsync().
        /// Validation Details: SurveyRespondentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Sorted by submitted time or name, paged in SQL; a survey that is not of the parish gives an empty page.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyRespondentsAsync().
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult of SurveyRespondentResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSurveyRespondentsAsync(SurveyRespondentQueryDTO query)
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
                    result.ResultData = await repository.GetSurveyRespondentsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSurveyRespondentsFailed, query.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the attendees who were sent a survey and have not answered it.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Not Answered" list of the Survey Results page.
        /// Request Flow: SurveyController.GetSurveyPending() -> SurveyService.GetSurveyPendingAsync() -> IEventSurveyRepository.GetSurveyPendingAsync().
        /// Validation Details: SurveyPendingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Sorted by invitation time, name or e-mail, paged in SQL; a survey that is not of the parish gives an empty page.
        /// Repository Interaction: Calls IEventSurveyRepository.GetSurveyPendingAsync().
        /// Response Details: Success with a PagedResult of SurveyPendingResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSurveyPendingAsync(SurveyPendingQueryDTO query)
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
                    result.ResultData = await eventRepository.GetSurveyPendingAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSurveyPendingFailed, query.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the survey builder.
        /// Request Flow: SurveyController.SaveSurvey() -> SurveyService.AddSurveyAsync() -> ISurveyRepository.AddSurveyAsync().
        /// Validation Details: SurveyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved successfully.", Conflict for a used title or the 200-survey limit,
        /// UnprocessableEntity for an event that is not of the parish or an invalid structure.
        /// Repository Interaction: Calls ISurveyRepository.AddSurveyAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddSurveyAsync(SurveyDTO input)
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
                    var saved = await repository.AddSurveyAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (SurveySaveStatus)saved.Result switch
                    {
                        SurveySaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.SurveyTitleExists),
                        SurveySaveStatus.InvalidReference => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyEventInvalid),
                        SurveySaveStatus.Limit => (ErrorCodes.Conflict, EventMessages.SurveyLimit),
                        SurveySaveStatus.NotFound or SurveySaveStatus.Done or SurveySaveStatus.NoRecipient or SurveySaveStatus.Locked or SurveySaveStatus.RequiredUnanswered or SurveySaveStatus.NotPublished => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveSurveyFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Uploads the cover image of a survey, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The image field of the survey builder.
        /// Request Flow: SurveyController.UploadSurveyImage() -> SurveyService.UploadSurveyImageAsync() -> ISurveyRepository.SetSurveyImageAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: SurveyImageDTOValidator ran before the action (type, signature, size); the request must carry a user.
        /// Business Logic: The row is written first and the file saved second under a server-chosen name in EventFilePaths.SurveyFolder; a failed save restores the previous image;
        /// the previous file is removed after a success (a failed removal is logged, not shown).
        /// Repository Interaction: Calls ISurveyRepository.SetSurveyImageAsync().
        /// Response Details: Success with "Saved successfully."; BadRequest; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadSurveyImageAsync(int id, SurveyImageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.File is not { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = EventMessages.SurveyImageRequired;
                }
                else
                {
                    string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(input.File.FileName).ToLowerInvariant()}";
                    var set = await repository.SetSurveyImageAsync(id, fileName);
                    (result.StatusCode, result.StatusMessage) = (SurveySaveStatus)set.Result switch
                    {
                        SurveySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.Exists or SurveySaveStatus.InvalidReference or SurveySaveStatus.NoRecipient or SurveySaveStatus.Limit or SurveySaveStatus.Locked or SurveySaveStatus.RequiredUnanswered or SurveySaveStatus.NotPublished => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if ((SurveySaveStatus)set.Result == SurveySaveStatus.Done)
                    {
                        try
                        {
                            await fileHandler.SaveFileAsAsync(input.File, EventFilePaths.SurveyFolder, fileName);
                        }
                        catch (Exception)
                        {
                            await repository.SetSurveyImageAsync(id, set.FileName);
                            throw;
                        }

                        staleFile = set.FileName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UploadSurveyImageFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.SurveyFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Shares a survey with attendees of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Share dialog of the Surveys page.
        /// Request Flow: SurveyController.ShareSurvey() -> SurveyService.ShareSurveyAsync() -> IEventSurveyRepository.ShareSurveyAsync().
        /// Validation Details: SurveyShareDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure records one invitation per attendee with an e-mail address with the status Not Sent (mail is off, decision EV8); the answer carries the number
        /// recorded and the status text. NotFound for a survey or event of another parish; Conflict for a survey that is not Published; UnprocessableEntity for an attendee that
        /// is not of the event or when no selected attendee has an e-mail address.
        /// Repository Interaction: Calls IEventSurveyRepository.ShareSurveyAsync().
        /// Response Details: Success with "Saved successfully." and a SurveyShareResult; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendees, subject and message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ShareSurveyAsync(int id, int eventId, SurveyShareDTO input)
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
                    var shared = await eventRepository.ShareSurveyAsync(id, eventId, input);
                    (result.StatusCode, result.StatusMessage) = shared.Result > 0 ? (ErrorCodes.Success, ErrorMessages.SavedSuccessfully) : (SurveySaveStatus)shared.Result switch
                    {
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.InvalidReference => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyShareAttendeesNotOfEvent),
                        SurveySaveStatus.NoRecipient => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyShareNoRecipient),
                        SurveySaveStatus.NotPublished => (ErrorCodes.Conflict, EventMessages.SurveyShareNotPublished),
                        SurveySaveStatus.Done or SurveySaveStatus.Exists or SurveySaveStatus.Limit or SurveySaveStatus.Locked or SurveySaveStatus.RequiredUnanswered => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = shared.Result > 0 ? new SurveyShareResult { Recorded = shared.Result, Status = SurveyLimits.ShareStatusNotSent } : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ShareSurveyFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the survey builder.
        /// Request Flow: SurveyController.UpdateSurvey() -> SurveyService.UpdateSurveyAsync() -> ISurveyRepository.UpdateSurveyAsync().
        /// Validation Details: SurveyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully.", NotFound, Conflict for a used title or a survey that already has answers,
        /// UnprocessableEntity for an event that is not of the parish or an invalid structure.
        /// Repository Interaction: Calls ISurveyRepository.UpdateSurveyAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSurveyAsync(int id, SurveyDTO input)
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
                    var saved = await repository.UpdateSurveyAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (SurveySaveStatus)saved.Result switch
                    {
                        SurveySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.SurveyTitleExists),
                        SurveySaveStatus.InvalidReference => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyEventInvalid),
                        SurveySaveStatus.Locked => (ErrorCodes.Conflict, EventMessages.SurveyLocked),
                        SurveySaveStatus.NoRecipient or SurveySaveStatus.Limit or SurveySaveStatus.RequiredUnanswered or SurveySaveStatus.NotPublished => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateSurveyFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the status of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Draft, Published and Closed actions of the survey list.
        /// Request Flow: SurveyController.SetSurveyStatus() -> SurveyService.SetSurveyStatusAsync() -> ISurveyRepository.SetSurveyStatusAsync().
        /// Validation Details: SurveyStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Success with "Updated successfully."; a survey of another parish or a deleted one answers NotFound.
        /// Repository Interaction: Calls ISurveyRepository.SetSurveyStatusAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The survey and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetSurveyStatusAsync(SurveyStatusDTO input)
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
                    var set = await repository.SetSurveyStatusAsync(input);
                    (result.StatusCode, result.StatusMessage) = (SurveySaveStatus)set.Result switch
                    {
                        SurveySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.Exists or SurveySaveStatus.InvalidReference or SurveySaveStatus.NoRecipient or SurveySaveStatus.Limit or SurveySaveStatus.Locked or SurveySaveStatus.RequiredUnanswered or SurveySaveStatus.NotPublished => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SetSurveyStatusFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a survey (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a survey.
        /// Request Flow: SurveyController.DeleteSurvey() -> SurveyService.DeleteSurveyAsync() -> ISurveyRepository.DeleteSurveyAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted successfully."; the responses and the image file stay (decision P9-5).
        /// Repository Interaction: Calls ISurveyRepository.DeleteSurveyAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSurveyAsync(int id)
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
                    var deleted = await repository.DeleteSurveyAsync(id);
                    (result.StatusCode, result.StatusMessage) = (SurveySaveStatus)deleted.Result switch
                    {
                        SurveySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.Exists or SurveySaveStatus.InvalidReference or SurveySaveStatus.NoRecipient or SurveySaveStatus.Limit or SurveySaveStatus.Locked or SurveySaveStatus.RequiredUnanswered or SurveySaveStatus.NotPublished => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteSurveyFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the cover image of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the image field.
        /// Request Flow: SurveyController.DeleteSurveyImage() -> SurveyService.DeleteSurveyImageAsync() -> ISurveyRepository.SetSurveyImageAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is cleared first and the previous file removed second (a failed removal is logged, not shown); a survey without an image answers
        /// "Deleted successfully." as well.
        /// Repository Interaction: Calls ISurveyRepository.SetSurveyImageAsync() with no file name.
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSurveyImageAsync(int id)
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
                    var cleared = await repository.SetSurveyImageAsync(id, null);
                    (result.StatusCode, result.StatusMessage) = (SurveySaveStatus)cleared.Result switch
                    {
                        SurveySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.Exists or SurveySaveStatus.InvalidReference or SurveySaveStatus.NoRecipient or SurveySaveStatus.Limit or SurveySaveStatus.Locked or SurveySaveStatus.RequiredUnanswered or SurveySaveStatus.NotPublished => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (SurveySaveStatus)cleared.Result == SurveySaveStatus.Done ? cleared.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteSurveyImageFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.SurveyFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Deletes one question, with its options, of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of one question in the survey builder.
        /// Request Flow: SurveyController.DeleteSurveyQuestion() -> SurveyService.DeleteSurveyQuestionAsync() -> IEventSurveyRepository.DeleteSurveyQuestionAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted successfully."; a survey that already has answers is locked (Conflict) and a survey with one question keeps it (UnprocessableEntity).
        /// Repository Interaction: Calls IEventSurveyRepository.DeleteSurveyQuestionAsync() (Event.usp_EventSurvey_Manage ActionId 7).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="questionId">The question identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSurveyQuestionAsync(int id, int questionId)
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
                    var deleted = await eventRepository.DeleteSurveyQuestionAsync(id, questionId);
                    (result.StatusCode, result.StatusMessage) = (SurveySaveStatus)deleted.Result switch
                    {
                        SurveySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.Locked => (ErrorCodes.Conflict, EventMessages.SurveyLocked),
                        SurveySaveStatus.InvalidReference => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyQuestionLast),
                        SurveySaveStatus.Exists or SurveySaveStatus.NoRecipient or SurveySaveStatus.Limit or SurveySaveStatus.RequiredUnanswered or SurveySaveStatus.NotPublished => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteSurveyQuestionFailed, questionId, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
