namespace CatholicConnect.JobPortal.Application.Services.Application
{
    /// <summary>
    /// Easy Apply, My Applications and Apply on the employer's website of the signed-in Job Seeker (phase JP4, PHASE.md D4-8 to D4-12; JP-D13, JP-D19, JP-D20).
    /// Service Responsibility:
    /// - Phase JP5 (PHASE.md F4, F5, F7): the seeker's side of the messages and the interviews of the own application, through IHiringRepository (the procedures
    ///   reach only the account's application; another account's application or interview answers 404).
    /// - Owns the ResultArgs of the apply flow: checks the size (413) and the type by content (415) of every uploaded file, copies a library résumé, stores the
    ///   files under the applications folder with server-chosen names in the JP1a / JP3 file order (store, record, remove the new files when the database
    ///   refuses or throws), and maps the procedure outcomes (SeekerJobStatus) to catalog messages. The answers are checked against the job's questions by the
    ///   procedure, inside the transaction that holds the job row lock; stored names never leave the API.
    /// </summary>
    public class ApplicationService(IApplicationRepository repository, IResumeRepository resumeRepository, IHiringRepository hiringRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ApplicationService> logger): IApplicationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the apply form of a visible job with apply method 1.
        /// </summary>
        /// <remarks>
        /// Purpose: The Apply page (D4-8).
        /// Request Flow: ApplicationController.GetApplyForm() -> ApplicationService.GetApplyFormAsync() -> IApplicationRepository.GetApplyFormAsync().
        /// Business Logic: A job out of reach or applied to on the employer's website answers NotFound; a job the seeker already applied to (also withdrawn)
        /// answers Conflict with the catalog's "You have already applied to this job." and no form. The screen-out marks are never answered. The completeness
        /// percent is worked out as on My Profile (D3-6): the items done over all items, rounded down, and the codes missing.
        /// Response Details: Success with "Data retrieved successfully."; NotFound with "Job not found."; Conflict with "You have already applied to this job.";
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with an ApplyFormResult, or NotFound / Conflict without data.</returns>
        public async Task<ResultArgs> GetApplyFormAsync(int jobId)
        {
            var result = new ResultArgs();
            try
            {
                var form = await repository.GetApplyFormAsync(jobId);
                if (form is null || form.HasApplied)
                {
                    (result.StatusCode, result.StatusMessage) = form is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound) : (ErrorCodes.Conflict, JobPortalMessages.AlreadyApplied);
                    return result;
                }

                form.Completeness = ProfileCompletenessCalculator.From(form.CompletenessItems);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = form;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, jobId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of My Applications.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Applications page (D4-10).
        /// Request Flow: ApplicationController.GetMyApplications() -> ApplicationService.GetMyApplicationsAsync() -> IApplicationRepository.GetMyApplicationsAsync().
        /// Validation Details: MyApplicationsQueryDTOValidator ran before the action (page size at most 50, status 1 to 5).
        /// Business Logic: Both kinds in one list, newest first; a status filter leaves the external rows out. Stays readable after the job closes.
        /// Response Details: Success with "Data retrieved successfully." and the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The status filter and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of MyApplicationRowResult.</returns>
        public async Task<ResultArgs> GetMyApplicationsAsync(MyApplicationsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetMyApplicationsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, (int)DefaultNumber.Zero);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one application of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: The application detail (D4-10).
        /// Request Flow: ApplicationController.GetMyApplication() -> ApplicationService.GetMyApplicationAsync() -> IApplicationRepository.GetMyApplicationAsync().
        /// Business Logic: Another account's application or an unknown id answers NotFound; the not-qualified mark, the snapshot and the stored names are never
        /// answered.
        /// Response Details: Success with "Data retrieved successfully."; NotFound with "Application not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>ResultArgs with a MyApplicationResult, or NotFound.</returns>
        public async Task<ResultArgs> GetMyApplicationAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var application = await repository.GetMyApplicationAsync(id);
                (result.StatusCode, result.StatusMessage) = application is null ? (ErrorCodes.NotFound, JobPortalMessages.ApplicationNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = application;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the thread of the seeker's application; the procedure marks the employer's messages and the seeker's message notice read.
        /// </summary>
        /// <remarks>
        /// Purpose: Messages on My Application (phase JP5, D5-8).
        /// Request Flow: ApplicationController.GetApplicationMessages() -> ApplicationService.GetApplicationMessagesAsync() -> IHiringRepository.GetMessagesAsync().
        /// Validation Details: MessageQueryDTOValidator ran before the action (application id, page size at most 50).
        /// Business Logic: Newest first; the employer is shown by the hiring name. Readable also after a withdrawal or after the job closed.
        /// Response Details: Success with "Data retrieved successfully." and the page; NotFound with "Application not found."; Forbidden; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="query">The application and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of MessageResult, or the refusal.</returns>
        public async Task<ResultArgs> GetApplicationMessagesAsync(MessageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await hiringRepository.GetMessagesAsync(query);
                (result.StatusCode, result.StatusMessage) = (HiringStatus)page.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ApplicationNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    HiringStatus.Invalid or HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed or HiringStatus.InterviewClosed
                        or HiringStatus.TooManyMessages or HiringStatus.WaitForReply or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = page.Result == (int)HiringStatus.Done ? page.Page : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, query.ApplicationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the files of an application and records it.
        /// </summary>
        /// <remarks>
        /// Purpose: Easy Apply (D4-8).
        /// Request Flow: ApplicationController.Apply() -> ApplicationService.ApplyAsync() -> IApplicationRepository.GetApplyFormAsync() (the pre-check),
        /// IResumeRepository.GetResumeFileAsync(), IFileHandlerService.GetFileAsync(),
        /// SaveUniqueFileAsync(), SaveFileAsAsync(), IApplicationRepository.ApplyAsync(), IFileHandlerService.DeleteFile().
        /// Validation Details: ApplyDTOValidator ran before the action (the shapes: job id, one résumé choice, the cover letter length, the answers JSON, one question
        /// id per file). The size (413) and the type by content (415) of every file are checked here, before anything is stored.
        /// Business Logic: Before any file is checked or stored, the apply form is read (usp_Application_Manage 3): a job out of reach answers NotFound
        /// "Job not found." and a job already applied to answers Conflict "You have already applied to this job.", so a refused apply writes nothing to disk.
        /// The procedure checks both again under the job row lock and stays authoritative. A library résumé must be the account's (else NotFound "Résumé not found.") and is copied (a later rename or delete in the library
        /// changes nothing sent); an uploaded résumé is not added to the library. The files are stored first under server-chosen names, then recorded with the
        /// answers in one procedure call; when the save, the record or the procedure fails or refuses, every new file is removed. When the job hides the résumé
        /// the procedure does not record it (ResumeRecorded 0) and its copy is removed.
        /// Response Details: Created with "Your application has been sent." and { id }; PayloadTooLarge; UnsupportedMediaType; NotFound (job or résumé);
        /// Conflict (already applied); UnprocessableEntity (answers, résumé or cover letter required); Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The multipart input of Apply.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> ApplyAsync(ApplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var form = await repository.GetApplyFormAsync(input.JobId);
                if (form is null || form.HasApplied)
                {
                    (result.StatusCode, result.StatusMessage) = form is null ? (ErrorCodes.NotFound, JobPortalMessages.JobNotFound) : (ErrorCodes.Conflict, JobPortalMessages.AlreadyApplied);
                    return result;
                }

                bool resumeTooLarge = input.ResumeFile is not null && input.ResumeFile.Length > ResumeLimits.MaxBytes;
                bool answerTooLarge = input.AnswerFiles.Any(file => file.Length > ResumeLimits.MaxBytes);
                string? resumeType = input.ResumeFile is null || resumeTooLarge ? null : ApplyDTO.FileTypeByContent(input.ResumeFile);
                List<(IFormFile File, int QuestionId, string? FileType)> answerFiles = resumeTooLarge || answerTooLarge ? []
                    : [.. input.AnswerFiles.Zip(input.AnswerFileQuestionIds, (file, questionId) => (file, questionId, ApplyDTO.FileTypeByContent(file)))];
                if (resumeTooLarge || answerTooLarge || (input.ResumeFile is not null && resumeType is null) || answerFiles.Any(answer => answer.FileType is null))
                {
                    (result.StatusCode, result.StatusMessage) = resumeTooLarge ? (ErrorCodes.PayloadTooLarge, JobPortalMessages.ResumeTooLarge)
                        : answerTooLarge ? (ErrorCodes.PayloadTooLarge, JobPortalMessages.AnswerFileTooLarge)
                        : input.ResumeFile is not null && resumeType is null ? (ErrorCodes.UnsupportedMediaType, JobPortalMessages.ResumeTypeInvalid)
                        : (ErrorCodes.UnsupportedMediaType, JobPortalMessages.AnswerFileTypeInvalid);
                    return result;
                }

                var resume = input.ResumeId is null ? null : await resumeRepository.GetResumeFileAsync(input.ResumeId.Value);
                byte[]? resumeContent = resume is null ? null : await fileHandler.GetFileAsync(JobPortalFilePaths.ResumeFolder, resume.FileName);
                if (resume is not null && resumeContent is null)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.ResumeFileMissing, resume.FileName, resume.Id);
                }

                if (input.ResumeId is not null && (resume is null || resumeContent is null))
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.NotFound, resume is null ? JobPortalMessages.ResumeNotFound : JobPortalMessages.FileNotFound);
                    return result;
                }

                var record = new ApplicationRecordDTO { JobId = input.JobId, CoverLetter = input.CoverLetterText(), Answers = input.ParsedAnswers() ?? [] };
                List<string> storedPaths = [];
                string? resumePath = null;
                ApplyOutcomeResult outcome;
                try
                {
                    if (resume is not null && resumeContent is not null)
                    {
                        await using var stream = new MemoryStream(resumeContent);
                        string copy = Path.GetFileName(await fileHandler.SaveUniqueFileAsync(stream, JobPortalFilePaths.Applications, null, resume.FileType));
                        resumePath = Path.Combine(JobPortalFilePaths.Applications, copy);
                        storedPaths.Add(resumePath);
                        record.Files.Add(new ApplicationFileRecordDTO { Kind = (int)ApplicationFileKind.Resume, FileName = copy, DisplayName = $"{resume.Name}.{resume.FileType}", FileType = resume.FileType, SizeBytes = resumeContent.LongLength });
                    }

                    if (input.ResumeFile is not null && resumeType is not null)
                    {
                        string name = await fileHandler.SaveFileAsAsync(input.ResumeFile, JobPortalFilePaths.Applications, $"{Guid.NewGuid():N}.{resumeType}");
                        resumePath = Path.Combine(JobPortalFilePaths.Applications, name);
                        storedPaths.Add(resumePath);
                        record.Files.Add(new ApplicationFileRecordDTO { Kind = (int)ApplicationFileKind.Resume, FileName = name, DisplayName = ApplyDTO.FileDisplayName(input.ResumeFile), FileType = resumeType, SizeBytes = input.ResumeFile.Length });
                    }

                    foreach (var answer in answerFiles)
                    {
                        string fileType = answer.FileType ?? string.Empty;
                        string name = await fileHandler.SaveFileAsAsync(answer.File, JobPortalFilePaths.Applications, $"{Guid.NewGuid():N}.{fileType}");
                        storedPaths.Add(Path.Combine(JobPortalFilePaths.Applications, name));
                        record.Files.Add(new ApplicationFileRecordDTO { Kind = (int)ApplicationFileKind.Answer, QuestionId = answer.QuestionId, FileName = name, DisplayName = ApplyDTO.FileDisplayName(answer.File), FileType = fileType, SizeBytes = answer.File.Length });
                    }

                    outcome = await repository.ApplyAsync(record);
                }
                catch (Exception)
                {
                    storedPaths.ForEach(path => fileHandler.DeleteFile(path));
                    throw;
                }

                if (outcome.Result <= 0)
                {
                    storedPaths.ForEach(path => fileHandler.DeleteFile(path));
                }
                else if (!outcome.ResumeRecorded && resumePath is not null)
                {
                    fileHandler.DeleteFile(resumePath);
                }

                (result.StatusCode, result.StatusMessage) = outcome.Result > 0 ? (ErrorCodes.Created, JobPortalMessages.ApplicationSent) : (SeekerJobStatus)outcome.Result switch
                {
                    SeekerJobStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    SeekerJobStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerJobStatus.AnswersInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ApplyAnswersInvalid),
                    SeekerJobStatus.ResumeRequired => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ApplyResumeRequired),
                    SeekerJobStatus.CoverLetterRequired => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ApplyCoverLetterRequired),
                    SeekerJobStatus.AlreadyApplied => (ErrorCodes.Conflict, JobPortalMessages.AlreadyApplied),
                    SeekerJobStatus.Done or SeekerJobStatus.NotWithdrawable or SeekerJobStatus.SavedLimit or SeekerJobStatus.NotClicked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = outcome.Result > 0 ? new ApplicationSavedResult { Id = outcome.Result } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, input.JobId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records a click on the employer's link and returns the link.
        /// </summary>
        /// <remarks>
        /// Purpose: Apply on Website (D4-9), called when the leaving notice opens.
        /// Request Flow: ApplicationController.OpenExternalLink() -> ApplicationService.OpenExternalLinkAsync() -> IApplicationRepository.OpenExternalLinkAsync().
        /// Business Logic: Only a visible Open job with apply method 2 (else NotFound); the click is recorded per account and job, and the job's count of people is
        /// raised only on an account's first click.
        /// Response Details: Success with "Data retrieved successfully." and { url }; NotFound with "Job not found."; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with an ExternalLinkResult, or the refusal.</returns>
        public async Task<ResultArgs> OpenExternalLinkAsync(int jobId)
        {
            var result = new ResultArgs();
            try
            {
                var opened = await repository.OpenExternalLinkAsync(jobId);
                (result.StatusCode, result.StatusMessage) = (SeekerJobStatus)opened.Result switch
                {
                    SeekerJobStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    SeekerJobStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    SeekerJobStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerJobStatus.AnswersInvalid or SeekerJobStatus.ResumeRequired or SeekerJobStatus.CoverLetterRequired or SeekerJobStatus.AlreadyApplied
                        or SeekerJobStatus.NotWithdrawable or SeekerJobStatus.SavedLimit or SeekerJobStatus.NotClicked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = opened.Result == (int)SeekerJobStatus.Done ? new ExternalLinkResult { Url = opened.Url } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, jobId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sends a message of the seeker on the own application.
        /// </summary>
        /// <remarks>
        /// Purpose: Messages on My Application (phase JP5, D5-8).
        /// Request Flow: ApplicationController.SendApplicationMessage() -> ApplicationService.SendApplicationMessageAsync() -> IHiringRepository.SendMessageAsync().
        /// Validation Details: MessageDTOValidator ran before the action (application id, body 1 to 2,000 characters of plain text); the body is at most 16 KB.
        /// Business Logic: Closed for a withdrawn application (Conflict); at most 3 messages in a row without a reply from the employer (Conflict); at most 10 per
        /// application and 100 per account in 60 minutes (429). Every current poster of the unit gets one coalesced notice per application while unread.
        /// Response Details: Created with "Message sent." and { id }; NotFound with "Application not found."; Conflict; 429; UnprocessableEntity; Forbidden;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and the body.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> SendApplicationMessageAsync(MessageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var sent = await hiringRepository.SendMessageAsync(input);
                (result.StatusCode, result.StatusMessage) = sent.Result > 0 ? (ErrorCodes.Created, JobPortalMessages.MessageSent) : (HiringStatus)sent.Result switch
                {
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ApplicationNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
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
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, input.ApplicationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets or clears "I applied" on a job whose link the seeker opened.
        /// </summary>
        /// <remarks>
        /// Purpose: "I Applied" on the job page (D4-9).
        /// Request Flow: ApplicationController.MarkExternalApplied() -> ApplicationService.MarkExternalAppliedAsync() -> IApplicationRepository.MarkExternalAppliedAsync().
        /// Validation Details: MarkExternalAppliedDTOValidator ran before the action.
        /// Business Logic: Only after a click was recorded (Conflict otherwise); no visibility check (an own record, also after the job closed).
        /// Response Details: Success with "Marked as applied." or "Applied mark removed."; Conflict; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The job and the mark.</param>
        /// <returns>ResultArgs with the job id, or the refusal.</returns>
        public async Task<ResultArgs> MarkExternalAppliedAsync(MarkExternalAppliedDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var marked = await repository.MarkExternalAppliedAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerJobStatus)marked.Result switch
                {
                    SeekerJobStatus.Done => (ErrorCodes.Success, input.Applied ? JobPortalMessages.ExternalAppliedSet : JobPortalMessages.ExternalAppliedCleared),
                    SeekerJobStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    SeekerJobStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerJobStatus.NotClicked => (ErrorCodes.Conflict, JobPortalMessages.ExternalNotOpened),
                    SeekerJobStatus.AnswersInvalid or SeekerJobStatus.ResumeRequired or SeekerJobStatus.CoverLetterRequired or SeekerJobStatus.AlreadyApplied
                        or SeekerJobStatus.NotWithdrawable or SeekerJobStatus.SavedLimit => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = marked.Result == (int)SeekerJobStatus.Done ? input.JobId : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, input.JobId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Withdraws an application of the seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Withdraw on the application detail (D4-11).
        /// Request Flow: ApplicationController.WithdrawApplication() -> ApplicationService.WithdrawApplicationAsync() -> IApplicationRepository.WithdrawApplicationAsync().
        /// Business Logic: Only while the status is Applied or Shortlisted, under the application row lock; another account's application answers NotFound.
        /// Response Details: Success with "Your application has been withdrawn."; NotFound with "Application not found."; Conflict; Forbidden;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>ResultArgs with the application id, or the refusal.</returns>
        public async Task<ResultArgs> WithdrawApplicationAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var withdrawn = await repository.WithdrawApplicationAsync(id);
                (result.StatusCode, result.StatusMessage) = (SeekerJobStatus)withdrawn.Result switch
                {
                    SeekerJobStatus.Done => (ErrorCodes.Success, JobPortalMessages.ApplicationWithdrawn),
                    SeekerJobStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.ApplicationNotFound),
                    SeekerJobStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerJobStatus.NotWithdrawable => (ErrorCodes.Conflict, JobPortalMessages.ApplicationNotWithdrawable),
                    SeekerJobStatus.AnswersInvalid or SeekerJobStatus.ResumeRequired or SeekerJobStatus.CoverLetterRequired or SeekerJobStatus.AlreadyApplied
                        or SeekerJobStatus.SavedLimit or SeekerJobStatus.NotClicked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = withdrawn.Result == (int)SeekerJobStatus.Done ? id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Accepts an interview proposal of the seeker's application.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept on My Application (phase JP5, D5-9, D5-10).
        /// Request Flow: ApplicationController.AcceptInterview() -> ApplicationService.AcceptInterviewAsync() -> IHiringRepository.AnswerInterviewAsync().
        /// Business Logic: Under the Interview row lock and only while it is Proposed and in the future, so a second accept or an accept racing a cancel ends in
        /// Conflict; every current poster of the unit is told.
        /// Response Details: Success with "Interview accepted."; NotFound with "Interview not found."; Conflict; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The interview id.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AcceptInterviewAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var answered = await hiringRepository.AnswerInterviewAsync(new InterviewRefDTO { InterviewId = id }, InterviewStatus.Accepted);
                (result.StatusCode, result.StatusMessage) = (HiringStatus)answered.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, JobPortalMessages.InterviewAccepted),
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.InterviewNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    HiringStatus.InterviewClosed => (ErrorCodes.Conflict, JobPortalMessages.InterviewNotAnswerable),
                    HiringStatus.Invalid or HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed or HiringStatus.TooManyMessages
                        or HiringStatus.WaitForReply or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Asks for another time for an interview proposal of the seeker's application.
        /// </summary>
        /// <remarks>
        /// Purpose: Ask For Another Time on My Application (phase JP5, D5-9, D5-10).
        /// Request Flow: ApplicationController.AskAnotherTime() -> ApplicationService.AskAnotherTimeAsync() -> IHiringRepository.AnswerInterviewAsync().
        /// Validation Details: InterviewAnswerDTOValidator ran before the action (interview id, note 1 to 500 characters of plain text).
        /// Business Logic: As Accept: only while Proposed and in the future (Conflict otherwise); the note tells the employer which times suit; every current
        /// poster of the unit is told.
        /// Response Details: Success with "Your request for another time has been sent."; NotFound with "Interview not found."; Conflict; UnprocessableEntity;
        /// Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The interview and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AskAnotherTimeAsync(InterviewAnswerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var answered = await hiringRepository.AnswerInterviewAsync(input, InterviewStatus.AnotherTimeAsked);
                (result.StatusCode, result.StatusMessage) = (HiringStatus)answered.Result switch
                {
                    HiringStatus.Done => (ErrorCodes.Success, JobPortalMessages.AnotherTimeRequested),
                    HiringStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.InterviewNotFound),
                    HiringStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    HiringStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.AnswerNoteInvalid),
                    HiringStatus.InterviewClosed => (ErrorCodes.Conflict, JobPortalMessages.InterviewNotAnswerable),
                    HiringStatus.Changed or HiringStatus.NotAllowedChange or HiringStatus.Withdrawn or HiringStatus.AlreadyProposed or HiringStatus.TooManyMessages or HiringStatus.WaitForReply
                        or HiringStatus.LimitReached => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ApplicationFailed, userContext.UserId, input.InterviewId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
