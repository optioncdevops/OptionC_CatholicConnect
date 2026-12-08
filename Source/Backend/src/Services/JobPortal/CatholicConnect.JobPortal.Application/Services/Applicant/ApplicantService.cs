namespace CatholicConnect.JobPortal.Application.Services.Applicant
{
    /// <summary>
    /// The poster's side of the applications of a job (phase JP5, PHASE.md F1 to F5, D5-1 to D5-10, D5-13 to D5-15).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the applicants list and details, the file download, the status changes, the notes, the employer's messages and the interviews;
    ///   maps every HiringStatus code of the procedures to a catalog message. The procedures re-read the posting unit from the token's account and reach an
    ///   application only through a job of that unit, so anything out of reach answers 404 with one text per kind (D5-1).
    /// - Reads the profile snapshot as it was sent (never the live profile, JP-D13), works out the statuses the poster may set (D5-5), and serves a stored file
    ///   only from Doc_BasePath\Applications under its stored name, as an attachment with a cleaned download name (D5-13).
    /// </summary>
    public class ApplicantService(IApplicantRepository repository, IHiringRepository hiringRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ApplicantService> logger): IApplicantService
    {
        #region GET Methods

        /// <summary>
        /// Returns the job title, state, openings and the count of each status of a job of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The status tabs of the Applicants page and the applicant count of Job Details (D5-3).
        /// Request Flow: ApplicantController.GetApplicantCounts() -> ApplicantService.GetApplicantCountsAsync() -> IApplicantRepository.GetApplicantCountsAsync().
        /// Business Logic: A job that is not of the unit, or deleted, answers NotFound; its state and apply method do not matter.
        /// Response Details: Success with "Data retrieved successfully."; NotFound with "Job not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with an ApplicantCountsResult, or NotFound.</returns>
        public async Task<ResultArgs> GetApplicantCountsAsync(int jobId)
        {
            var result = new ResultArgs();
            try
            {
                var counts = await repository.GetApplicantCountsAsync(jobId);
                (result.StatusCode, result.StatusMessage) = counts is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = counts;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, jobId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the applicants of a job of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Applicants page (D5-3).
        /// Request Flow: ApplicantController.GetApplicants() -> ApplicantService.GetApplicantsAsync() -> IApplicantRepository.GetApplicantsAsync().
        /// Validation Details: ApplicantQueryDTOValidator ran before the action (job id, status 1 to 5, page size at most 50, search length, sort "1" to "4").
        /// Business Logic: No status = the active ones (a withdrawn application only with the Withdrawn filter, showing the name and the times only, D5-15). A
        /// job not of the unit answers NotFound.
        /// Response Details: Success with "Data retrieved successfully." and the page; NotFound with "Job not found."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of ApplicantRowResult, or the refusal.</returns>
        public async Task<ResultArgs> GetApplicantsAsync(ApplicantQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetApplicantsAsync(query);
                (result.StatusCode, result.StatusMessage) = (HiringStatus)page.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    HiringStatus.Invalid or HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed or HiringStatus.InterviewClosed
                        or HiringStatus.TooManyMessages or HiringStatus.WaitForReply or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = page.Result == (int)HiringStatus.Done ? page.Page : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, query.JobId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one applicant of the unit; the procedure marks it viewed on the first open.
        /// </summary>
        /// <remarks>
        /// Purpose: Applicant Details (D5-4, D5-15).
        /// Request Flow: ApplicantController.GetApplicant() -> ApplicantService.GetApplicantAsync() -> IApplicantRepository.GetApplicantAsync().
        /// Business Logic: The profile is the snapshot sent with the application, read from its JSON (an unreadable snapshot is logged and answered as null); a
        /// withdrawn application has no profile, cover letter, résumé or answers. AllowedStatuses follows D5-5: Applied -> Shortlisted or Not Selected;
        /// Shortlisted -> Selected or Not Selected; Selected or Not Selected -> Shortlisted; none for Withdrawn. Messages may be written unless withdrawn.
        /// Response Details: Success with "Data retrieved successfully."; NotFound with "Applicant not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>ResultArgs with an ApplicantResult, or NotFound.</returns>
        public async Task<ResultArgs> GetApplicantAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var applicant = await repository.GetApplicantAsync(id);
                if (applicant is null)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound);
                    return result;
                }

                if (!string.IsNullOrWhiteSpace(applicant.ProfileSnapshot))
                {
                    applicant.Profile = CommonMethods.TryDeserializeObject(applicant.ProfileSnapshot, out ApplicantProfileResult? profile) ? profile : null;
                    if (applicant.Profile is null)
                    {
                        AppLogger.LogWarning(logger, null, JobPortalLogMessages.ApplicantSnapshotUnreadable, applicant.ApplicationId);
                    }
                }

                applicant.AllowedStatuses = (ApplicationStatus)applicant.Status switch
                {
                    ApplicationStatus.Applied => [(int)ApplicationStatus.Shortlisted, (int)ApplicationStatus.NotSelected],
                    ApplicationStatus.Shortlisted => [(int)ApplicationStatus.Selected, (int)ApplicationStatus.NotSelected],
                    ApplicationStatus.Selected or ApplicationStatus.NotSelected => [(int)ApplicationStatus.Shortlisted],
                    ApplicationStatus.Withdrawn => [],
                    _ => []
                };
                applicant.CanMessage = applicant.Status != (int)ApplicationStatus.Withdrawn;
                (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = applicant;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a stored file of an applicant of the unit as an attachment.
        /// </summary>
        /// <remarks>
        /// Purpose: Download Résumé and the file answers on Applicant Details (D5-13).
        /// Request Flow: ApplicantController.GetApplicantFile() -> ApplicantService.GetApplicantFileAsync() -> IApplicantRepository.GetApplicantFileAsync(),
        /// IFileHandlerService.GetFileAsync().
        /// Business Logic: The procedure answers the file row only when the application is of the unit, not withdrawn, and the file belongs to it (and then marks
        /// the application viewed); anything else, and a row whose file is missing on disk (logged), answers NotFound. The file is read from
        /// Doc_BasePath\Applications by the stored name (Path.GetFileName, never a request value), with the content type of its type; the download name is the
        /// display name without control, format (bidirectional override) or path characters, else "resume.{type}" or "file.{type}". Each download is logged with
        /// the account, the application and the file id only.
        /// Response Details: Success with a FileDownloadResult (an attachment; the controller adds nosniff); NotFound with "File not found."; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="applicationId">The application id.</param>
        /// <param name="fileId">The file id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        public async Task<ResultArgs> GetApplicantFileAsync(int applicationId, int fileId)
        {
            var result = new ResultArgs();
            try
            {
                var file = await repository.GetApplicantFileAsync(applicationId, fileId);
                byte[]? content = file is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.Applications, Path.GetFileName(file.FileName));
                if (file is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.ApplicantFileMissing, file.FileName, applicationId);
                }

                if (file is null || content is null)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.NotFound, JobPortalMessages.FileNotFound);
                    return result;
                }

                string cleanName = new string([.. file.DisplayName.Where(character => !char.IsControl(character) && char.GetUnicodeCategory(character) != UnicodeCategory.Format && !ResumeLimits.NameForbiddenCharacters.Contains(character))]).Trim();
                AppLogger.LogInformation(logger, null, JobPortalLogMessages.ApplicantFileServed, userContext.UserId, file.FileId, applicationId);
                (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = new FileDownloadResult
                {
                    Content = content,
                    FileName = cleanName.Length > 0 ? cleanName : $"{(file.Kind == (int)ApplicationFileKind.Resume ? JobPortalFilePaths.ResumeDownloadName : JobPortalFilePaths.AnswerFileDownloadName)}.{file.FileType}",
                    ContentType = file.FileType switch
                    {
                        ResumeLimits.DocType => ResumeLimits.DocContentType,
                        ResumeLimits.DocxType => ResumeLimits.DocxContentType,
                        _ => ResumeLimits.PdfContentType
                    }
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, applicationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the thread of an application of the unit; the procedure marks the applicant's messages and this poster's message notice read.
        /// </summary>
        /// <remarks>
        /// Purpose: Messages on Applicant Details (D5-8).
        /// Request Flow: ApplicantController.GetApplicantMessages() -> ApplicantService.GetApplicantMessagesAsync() -> IHiringRepository.GetMessagesAsync().
        /// Validation Details: MessageQueryDTOValidator ran before the action (application id, page size at most 50).
        /// Business Logic: Newest first; the poster side sees which colleague wrote. A withdrawn application's thread stays readable.
        /// Response Details: Success with "Data retrieved successfully." and the page; NotFound with "Applicant not found."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The application and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of MessageResult, or the refusal.</returns>
        public async Task<ResultArgs> GetApplicantMessagesAsync(MessageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await hiringRepository.GetMessagesAsync(query);
                (result.StatusCode, result.StatusMessage) = (HiringStatus)page.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    HiringStatus.Invalid or HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed or HiringStatus.InterviewClosed
                        or HiringStatus.TooManyMessages or HiringStatus.WaitForReply or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = page.Result == (int)HiringStatus.Done ? page.Page : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, query.ApplicationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a private note of the unit to an application.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Note on Applicant Details (D5-7).
        /// Request Flow: ApplicantController.AddApplicantNote() -> ApplicantService.AddApplicantNoteAsync() -> IApplicantRepository.AddApplicantNoteAsync().
        /// Validation Details: ApplicantNoteDTOValidator ran before the action (application id, note 1 to 1,000 characters, no control character but tab, LF, CR).
        /// Business Logic: Append-only, shown to every poster of the unit and never to the seeker; at most 200 per application (counted under the row lock).
        /// Response Details: Created with "Note added." and { id }; NotFound with "Applicant not found."; UnprocessableEntity (note rule, 200 notes);
        /// Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and the note.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> AddApplicantNoteAsync(ApplicantNoteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.AddApplicantNoteAsync(input);
                (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, JobPortalMessages.NoteAdded) : (HiringStatus)saved.Result switch
                {
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    HiringStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.NoteInvalid),
                    HiringStatus.LimitReached => (ErrorCodes.UnprocessableEntity, JobPortalMessages.NotesLimitReached),
                    HiringStatus.Done or HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed or HiringStatus.InterviewClosed
                        or HiringStatus.TooManyMessages or HiringStatus.WaitForReply => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result > 0 ? new HiringSavedResult { Id = saved.Result } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, input.ApplicationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sends a message of the employer on an application of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Messages on Applicant Details (D5-8).
        /// Request Flow: ApplicantController.SendApplicantMessage() -> ApplicantService.SendApplicantMessageAsync() -> IHiringRepository.SendMessageAsync().
        /// Validation Details: MessageDTOValidator ran before the action (application id, body 1 to 2,000 characters, no control character but tab, LF, CR); the
        /// body is at most 16 KB ([RequestSizeLimit]).
        /// Business Logic: Plain text, never edited or deleted; closed for a withdrawn application; at most 10 per sender and application and 100 per sender
        /// account in 60 minutes, counted under the row lock (429). The seeker gets one coalesced notice per application while unread.
        /// Response Details: Created with "Message sent." and { id }; NotFound with "Applicant not found."; Conflict (withdrawn); 429 (rate);
        /// UnprocessableEntity; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and the body.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> SendApplicantMessageAsync(MessageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var sent = await hiringRepository.SendMessageAsync(input);
                (result.StatusCode, result.StatusMessage) = sent.Result > 0 ? (ErrorCodes.Created, JobPortalMessages.MessageSent) : (HiringStatus)sent.Result switch
                {
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    HiringStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.MessageInvalid),
                    HiringStatus.Withdrawn => (ErrorCodes.Conflict, JobPortalMessages.MessagesClosed),
                    HiringStatus.TooManyMessages => (JobPortalErrorCodes.TooManyRequests, JobPortalMessages.MessagesTooFast),
                    HiringStatus.WaitForReply => (ErrorCodes.Conflict, JobPortalMessages.WaitForReply),
                    HiringStatus.Done or HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.AlreadyProposed or HiringStatus.InterviewClosed
                        or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = sent.Result > 0 ? new HiringSavedResult { Id = sent.Result } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, input.ApplicationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Proposes an interview on a Shortlisted application of the unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Propose Interview on Applicant Details (D5-9, D5-10).
        /// Request Flow: ApplicantController.ProposeInterview() -> ApplicantService.ProposeInterviewAsync() -> IHiringRepository.ProposeInterviewAsync().
        /// Validation Details: InterviewDTOValidator ran before the action (start 60 minutes to 180 days ahead, a resolvable IANA time zone, 15 to 480 minutes,
        /// the mode, the place or the https link, the note); the procedure checks the values again.
        /// Business Logic: Only on a Shortlisted application; at most one Proposed at a time (checked under the row lock and by a unique index) and 20 per
        /// application. The seeker gets a notice.
        /// Response Details: Created with "Interview proposed." and { id }; NotFound with "Applicant not found."; Conflict (not Shortlisted, withdrawn, one
        /// waiting); UnprocessableEntity (a value, 20 interviews); Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and the interview.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> ProposeInterviewAsync(InterviewDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var proposed = await hiringRepository.ProposeInterviewAsync(input);
                (result.StatusCode, result.StatusMessage) = proposed.Result > 0 ? (ErrorCodes.Created, JobPortalMessages.InterviewProposed) : (HiringStatus)proposed.Result switch
                {
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    HiringStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.InterviewInvalid),
                    HiringStatus.NotAllowedChange => (ErrorCodes.Conflict, JobPortalMessages.InterviewNeedsShortlist),
                    HiringStatus.Withdrawn => (ErrorCodes.Conflict, JobPortalMessages.ApplicationWithdrawnBySeeker),
                    HiringStatus.AlreadyProposed => (ErrorCodes.Conflict, JobPortalMessages.InterviewAlreadyProposed),
                    HiringStatus.LimitReached => (ErrorCodes.UnprocessableEntity, JobPortalMessages.InterviewsLimitReached),
                    HiringStatus.Done or HiringStatus.Changed or HiringStatus.InterviewClosed or HiringStatus.TooManyMessages or HiringStatus.WaitForReply => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = proposed.Result > 0 ? new HiringSavedResult { Id = proposed.Result } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, input.ApplicationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the status of an application of the unit against the status the poster saw.
        /// </summary>
        /// <remarks>
        /// Purpose: Shortlist, Select, Not Selected and Move Back To Shortlisted on Applicant Details (D5-5, D5-6).
        /// Request Flow: ApplicantController.ChangeApplicantStatus() -> ApplicantService.ChangeApplicantStatusAsync() -> IApplicantRepository.ChangeApplicantStatusAsync().
        /// Validation Details: ApplicantStatusDTOValidator ran before the action (application id, expected status 1 to 5, new status 2 to 4, note up to 1,000).
        /// Business Logic: Under the Application row lock (the seeker's withdraw takes the same lock): a status that is no longer the expected one, a withdrawn
        /// application and a change outside D5-5 answer Conflict; Selected or Not Selected cancels the waiting and the coming interviews; the seeker is told.
        /// Response Details: Success with "Status updated."; NotFound with "Applicant not found."; Conflict (changed, withdrawn, not allowed);
        /// UnprocessableEntity (note, 200 notes); Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application, the expected and the new status, the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangeApplicantStatusAsync(ApplicantStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var changed = await repository.ChangeApplicantStatusAsync(input);
                (result.StatusCode, result.StatusMessage) = (HiringStatus)changed.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, JobPortalMessages.StatusUpdated),
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    HiringStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.StatusNoteInvalid),
                    HiringStatus.Changed => (ErrorCodes.Conflict, JobPortalMessages.ApplicationChanged),
                    HiringStatus.NotAllowedChange => (ErrorCodes.Conflict, JobPortalMessages.StatusChangeNotAllowed),
                    HiringStatus.Withdrawn => (ErrorCodes.Conflict, JobPortalMessages.ApplicationWithdrawnBySeeker),
                    HiringStatus.LimitReached => (ErrorCodes.UnprocessableEntity, JobPortalMessages.NotesLimitReached),
                    HiringStatus.AlreadyProposed or HiringStatus.InterviewClosed or HiringStatus.TooManyMessages or HiringStatus.WaitForReply => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, input.ApplicationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Cancels a Proposed or Accepted interview of the unit that has not started.
        /// </summary>
        /// <remarks>
        /// Purpose: Cancel Interview on Applicant Details (D5-9, D5-10).
        /// Request Flow: ApplicantController.CancelInterview() -> ApplicantService.CancelInterviewAsync() -> IHiringRepository.CancelInterviewAsync().
        /// Validation Details: InterviewCancelDTOValidator ran before the action (interview id, note up to 1,000).
        /// Business Logic: Under the Interview row lock and only from Proposed or Accepted with a start in the future, so a cancel racing an answer ends in
        /// one outcome (Conflict for the second); the seeker is told.
        /// Response Details: Success with "Interview cancelled."; NotFound with "Interview not found."; Conflict; UnprocessableEntity; Forbidden;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The interview and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelInterviewAsync(InterviewCancelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var cancelled = await hiringRepository.CancelInterviewAsync(input);
                (result.StatusCode, result.StatusMessage) = (HiringStatus)cancelled.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, JobPortalMessages.InterviewCancelled),
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.InterviewNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    HiringStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.InterviewNoteInvalid),
                    HiringStatus.InterviewClosed => (ErrorCodes.Conflict, JobPortalMessages.InterviewNotCancellable),
                    HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed or HiringStatus.TooManyMessages or HiringStatus.WaitForReply
                        or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicantFailed, userContext.UserId, input.InterviewId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
