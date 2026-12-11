namespace CatholicConnect.JobPortal.Application.Tests.Services.Applicant
{
    /// <summary>
    /// Hand-written fake of IApplicantRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeApplicantRepository: IApplicantRepository
    {
        /// <summary>Gets or sets the counts (null = the job is not of the unit).</summary>
        public ApplicantCountsResult? Counts { get; set; } = new() { JobId = 3, JobTitle = "Organist", State = 3, Openings = 2 };

        /// <summary>Gets or sets the applicants page.</summary>
        public HiringPageResult<ApplicantRowResult> Page { get; set; } = new() { Result = (int)HiringStatus.Done };

        /// <summary>Gets or sets the applicant (null = not of the unit).</summary>
        public ApplicantResult? Applicant { get; set; }

        /// <summary>Gets or sets the file row (null = out of reach).</summary>
        public ApplicantFileResult? File { get; set; }

        /// <summary>Gets or sets the answer of the writes.</summary>
        public HiringResult Write { get; set; } = new() { Result = (int)HiringStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Answers the configured counts.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The counts.</returns>
        public Task<ApplicantCountsResult?> GetApplicantCountsAsync(int jobId)
        {
            LastArgument = jobId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Counts);
        }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<HiringPageResult<ApplicantRowResult>> GetApplicantsAsync(ApplicantQueryDTO query)
        {
            LastArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Answers the configured applicant.</summary>
        /// <param name="id">The application id.</param>
        /// <returns>The applicant.</returns>
        public Task<ApplicantResult?> GetApplicantAsync(int id)
        {
            LastArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Applicant);
        }

        /// <summary>Answers the configured file row.</summary>
        /// <param name="applicationId">The application id.</param>
        /// <param name="fileId">The file id.</param>
        /// <returns>The file row.</returns>
        public Task<ApplicantFileResult?> GetApplicantFileAsync(int applicationId, int fileId)
        {
            LastArgument = (applicationId, fileId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(File);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The note.</param>
        /// <returns>The write.</returns>
        public Task<HiringResult> AddApplicantNoteAsync(ApplicantNoteDTO input)
        {
            LastArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The status change.</param>
        /// <returns>The write.</returns>
        public Task<HiringResult> ChangeApplicantStatusAsync(ApplicantStatusDTO input)
        {
            LastArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }
    }

    /// <summary>
    /// Hand-written fake of IHiringRepository: answers what a test sets and records the interview answer it was given.
    /// </summary>
    public sealed class FakeHiringRepository: IHiringRepository
    {
        /// <summary>Gets or sets the thread page.</summary>
        public HiringPageResult<MessageResult> Messages { get; set; } = new() { Result = (int)HiringStatus.Done };

        /// <summary>Gets or sets the answer of the writes.</summary>
        public HiringResult Write { get; set; } = new() { Result = (int)HiringStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the interview answer received.</summary>
        public InterviewStatus? Answer { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<HiringPageResult<MessageResult>> GetMessagesAsync(MessageQueryDTO query)
        {
            LastArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Messages);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The message.</param>
        /// <returns>The write.</returns>
        public Task<HiringResult> SendMessageAsync(MessageDTO input)
        {
            LastArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The interview.</param>
        /// <returns>The write.</returns>
        public Task<HiringResult> ProposeInterviewAsync(InterviewDTO input)
        {
            LastArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Records the answer and answers the configured write.</summary>
        /// <param name="input">The interview and the note.</param>
        /// <param name="answer">The answer.</param>
        /// <returns>The write.</returns>
        public Task<HiringResult> AnswerInterviewAsync(InterviewRefDTO input, InterviewStatus answer)
        {
            LastArgument = input;
            Answer = answer;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The cancellation.</param>
        /// <returns>The write.</returns>
        public Task<HiringResult> CancelInterviewAsync(InterviewCancelDTO input)
        {
            LastArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }
    }

    /// <summary>
    /// Tests for <see cref="ApplicantService"/> (PHASE.md D5-1 to D5-15): every HiringStatus of each action mapped to its status and catalog message, the 404 of
    /// each kind, the snapshot read as the profile, the allowed statuses, the file download (stored name, folder, content type, cleaned download name, missing
    /// file) and every exception path (500 with the catalog message and one Error log entry).
    /// </summary>
    public class ApplicantServiceTests
    {
        private readonly FakeApplicantRepository _repository = new();

        private readonly FakeHiringRepository _hiring = new();

        private readonly FakeFileHandlerService _files = new();

        private readonly RecordingLogger<ApplicantService> _logger = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private ApplicantService Service()
        {
            return new ApplicantService(_repository, _hiring, _files, new UserContextData { UserId = 7 }, _logger);
        }

        [Fact]
        public async Task GetApplicantCountsAsync_JobOfTheUnitOrNot_Returns200Or404()
        {
            var found = await Service().GetApplicantCountsAsync(3);
            _repository.Counts = null;
            var missing = await Service().GetApplicantCountsAsync(4);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (found.StatusCode, found.StatusMessage));
            Assert.IsType<ApplicantCountsResult>(found.ResultData);
            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.JobNotFound), (missing.StatusCode, missing.StatusMessage));
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.JobNotFound)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(HiringStatus.Invalid, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetApplicantsAsync_MapsTheResult(HiringStatus status, int code, string message)
        {
            _repository.Page = new HiringPageResult<ApplicantRowResult> { Result = (int)status };
            var query = new ApplicantQueryDTO { JobId = 3, SortBy = HiringLimits.SortName };

            var result = await Service().GetApplicantsAsync(query);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(query, _repository.LastArgument);
            Assert.Equal(status == HiringStatus.Done, result.ResultData is PagedResult<ApplicantRowResult>);
        }

        [Fact]
        public async Task GetApplicantAsync_ReadsTheSnapshotAndTheAllowedStatuses()
        {
            _repository.Applicant = new ApplicantResult { ApplicationId = 9, Status = (int)ApplicationStatus.Applied, ProfileSnapshot = """{"FirstName":"Dora","LastName":"Seeker","Email":"d@example.invalid","Skills":[{"Name":"Organ"}],"Languages":[{"Name":"English","Level":"Native"}],"Badges":[{"Kind":1,"Label":"Parishioner"}]}""" };

            var result = await Service().GetApplicantAsync(9);

            var applicant = Assert.IsType<ApplicantResult>(result.ResultData);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(("Dora", "d@example.invalid", "Organ", "Native", "Parishioner"), (applicant.Profile!.FirstName, applicant.Profile.Email, applicant.Profile.Skills[0].Name, applicant.Profile.Languages[0].Level, applicant.Profile.Badges[0].Label));
            Assert.Equal([(int)ApplicationStatus.Shortlisted, (int)ApplicationStatus.NotSelected], applicant.AllowedStatuses);
            Assert.True(applicant.CanMessage);
        }

        [Theory]
        [InlineData(ApplicationStatus.Shortlisted, new[] { 3, 4 }, true)]
        [InlineData(ApplicationStatus.Selected, new[] { 2 }, true)]
        [InlineData(ApplicationStatus.NotSelected, new[] { 2 }, true)]
        [InlineData(ApplicationStatus.Withdrawn, new int[0], false)]
        public async Task GetApplicantAsync_AllowedStatusesFollowD55(ApplicationStatus status, int[] allowed, bool canMessage)
        {
            _repository.Applicant = new ApplicantResult { ApplicationId = 9, Status = (int)status };

            var applicant = Assert.IsType<ApplicantResult>((await Service().GetApplicantAsync(9)).ResultData);

            Assert.Equal(allowed, applicant.AllowedStatuses);
            Assert.Equal(canMessage, applicant.CanMessage);
            Assert.Null(applicant.Profile);
        }

        [Fact]
        public async Task GetApplicantAsync_UnreadableSnapshotOrNotOfTheUnit_LogsOrReturns404()
        {
            _repository.Applicant = new ApplicantResult { ApplicationId = 9, Status = 1, ProfileSnapshot = "not json" };
            var unreadable = await Service().GetApplicantAsync(9);
            _repository.Applicant = null;
            var missing = await Service().GetApplicantAsync(9);

            Assert.Null(Assert.IsType<ApplicantResult>(unreadable.ResultData).Profile);
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound), (missing.StatusCode, missing.StatusMessage));
        }

        [Theory]
        [InlineData("cv.pdf", "pdf", 1, "cv.pdf", "application/pdf")]
        [InlineData("My CV.docx", "docx", 1, "My CV.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
        [InlineData("a‮b:c/d\u0001.doc", "doc", 2, "abcd.doc", "application/msword")]
        [InlineData("‮/\\", "pdf", 1, "resume.pdf", "application/pdf")]
        [InlineData("::", "doc", 2, "file.doc", "application/msword")]
        public async Task GetApplicantFileAsync_ServesTheStoredFileWithACleanName(string displayName, string type, int kind, string downloadName, string contentType)
        {
            _repository.File = new ApplicantFileResult { FileId = 5, FileName = "stored.bin", DisplayName = displayName, FileType = type, Kind = kind };
            _files.Add(JobPortalFilePaths.Applications, "stored.bin", [1, 2, 3]);

            var result = await Service().GetApplicantFileAsync(9, 5);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal((ErrorCodes.Success, downloadName, contentType, 3), (result.StatusCode, file.FileName, file.ContentType, file.Content.Length));
            Assert.Equal((9, 5), _repository.LastArgument);
            Assert.Equal(LogLevel.Information, Assert.Single(_logger.Entries).Level);
        }

        [Fact]
        public async Task GetApplicantFileAsync_OutOfReachOrMissing_Returns404()
        {
            _repository.File = null;
            var outOfReach = await Service().GetApplicantFileAsync(9, 5);
            _repository.File = new ApplicantFileResult { FileId = 5, FileName = "gone.pdf", DisplayName = "cv.pdf", FileType = "pdf", Kind = 1 };
            var missing = await Service().GetApplicantFileAsync(9, 5);

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.FileNotFound), (outOfReach.StatusCode, outOfReach.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.FileNotFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        public async Task GetApplicantMessagesAsync_MapsTheResult(HiringStatus status, int code, string message)
        {
            _hiring.Messages = new HiringPageResult<MessageResult> { Result = (int)status };

            var result = await Service().GetApplicantMessagesAsync(new MessageQueryDTO { ApplicationId = 9 });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// The thread page is answered as the procedure read it (script 726): IsNew of an incoming message and IsRead of an own message pass through unchanged.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetApplicantMessagesAsync_KeepsIsNewAndIsRead()
        {
            _hiring.Messages = new HiringPageResult<MessageResult>
            {
                Result = (int)HiringStatus.Done,
                Page = new PagedResult<MessageResult> { Items = [new MessageResult { Id = 1, Side = 2, IsRead = true, IsNew = true }, new MessageResult { Id = 2, Side = 1, IsRead = false, IsNew = false }], TotalCount = 2 }
            };

            var result = await Service().GetApplicantMessagesAsync(new MessageQueryDTO { ApplicationId = 9 });

            var page = Assert.IsType<PagedResult<MessageResult>>(result.ResultData);
            Assert.Equal([(1, true, true), (2, false, false)], page.Items.Select(message => (message.Id, message.IsRead, message.IsNew)));
        }

        [Theory]
        [InlineData(15, ErrorCodes.Created, JobPortalMessages.NoteAdded)]
        [InlineData((int)HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound)]
        [InlineData((int)HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData((int)HiringStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.NoteInvalid)]
        [InlineData((int)HiringStatus.LimitReached, ErrorCodes.UnprocessableEntity, JobPortalMessages.NotesLimitReached)]
        [InlineData((int)HiringStatus.Changed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddApplicantNoteAsync_MapsEveryOutcome(int outcome, int code, string message)
        {
            _repository.Write = new HiringResult { Result = outcome };

            var result = await Service().AddApplicantNoteAsync(new ApplicantNoteDTO { ApplicationId = 9, Note = "Good" });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(outcome > 0 ? outcome : null, (result.ResultData as HiringSavedResult)?.Id);
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, JobPortalMessages.StatusUpdated)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(HiringStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.StatusNoteInvalid)]
        [InlineData(HiringStatus.Changed, ErrorCodes.Conflict, JobPortalMessages.ApplicationChanged)]
        [InlineData(HiringStatus.NotAllowedChange, ErrorCodes.Conflict, JobPortalMessages.StatusChangeNotAllowed)]
        [InlineData(HiringStatus.Withdrawn, ErrorCodes.Conflict, JobPortalMessages.ApplicationWithdrawnBySeeker)]
        [InlineData(HiringStatus.LimitReached, ErrorCodes.UnprocessableEntity, JobPortalMessages.NotesLimitReached)]
        [InlineData(HiringStatus.AlreadyProposed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ChangeApplicantStatusAsync_MapsEveryOutcome(HiringStatus status, int code, string message)
        {
            _repository.Write = new HiringResult { Result = (int)status };
            var input = new ApplicantStatusDTO { ApplicationId = 9, ExpectedStatus = 1, NewStatus = 2 };

            var result = await Service().ChangeApplicantStatusAsync(input);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(input, _repository.LastArgument);
        }

        [Theory]
        [InlineData(21, ErrorCodes.Created, JobPortalMessages.MessageSent)]
        [InlineData((int)HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound)]
        [InlineData((int)HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData((int)HiringStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.MessageInvalid)]
        [InlineData((int)HiringStatus.Withdrawn, ErrorCodes.Conflict, JobPortalMessages.MessagesClosed)]
        [InlineData((int)HiringStatus.TooManyMessages, JobPortalErrorCodes.TooManyRequests, JobPortalMessages.MessagesTooFast)]
        [InlineData((int)HiringStatus.WaitForReply, ErrorCodes.Conflict, JobPortalMessages.WaitForReply)]
        [InlineData((int)HiringStatus.LimitReached, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SendApplicantMessageAsync_MapsEveryOutcome(int outcome, int code, string message)
        {
            _hiring.Write = new HiringResult { Result = outcome };

            var result = await Service().SendApplicantMessageAsync(new MessageDTO { ApplicationId = 9, Body = "Hello" });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(outcome > 0 ? outcome : null, (result.ResultData as HiringSavedResult)?.Id);
        }

        [Theory]
        [InlineData(31, ErrorCodes.Created, JobPortalMessages.InterviewProposed)]
        [InlineData((int)HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.ApplicantNotFound)]
        [InlineData((int)HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData((int)HiringStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.InterviewInvalid)]
        [InlineData((int)HiringStatus.NotAllowedChange, ErrorCodes.Conflict, JobPortalMessages.InterviewNeedsShortlist)]
        [InlineData((int)HiringStatus.Withdrawn, ErrorCodes.Conflict, JobPortalMessages.ApplicationWithdrawnBySeeker)]
        [InlineData((int)HiringStatus.AlreadyProposed, ErrorCodes.Conflict, JobPortalMessages.InterviewAlreadyProposed)]
        [InlineData((int)HiringStatus.LimitReached, ErrorCodes.UnprocessableEntity, JobPortalMessages.InterviewsLimitReached)]
        [InlineData((int)HiringStatus.TooManyMessages, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ProposeInterviewAsync_MapsEveryOutcome(int outcome, int code, string message)
        {
            _hiring.Write = new HiringResult { Result = outcome };

            var result = await Service().ProposeInterviewAsync(new InterviewDTO { ApplicationId = 9 });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, JobPortalMessages.InterviewCancelled)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.InterviewNotFound)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(HiringStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.InterviewNoteInvalid)]
        [InlineData(HiringStatus.InterviewClosed, ErrorCodes.Conflict, JobPortalMessages.InterviewNotCancellable)]
        [InlineData(HiringStatus.Changed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CancelInterviewAsync_MapsEveryOutcome(HiringStatus status, int code, string message)
        {
            _hiring.Write = new HiringResult { Result = (int)status };

            var result = await Service().CancelInterviewAsync(new InterviewCancelDTO { InterviewId = 4 });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        [Fact]
        public async Task EveryAction_RepositoryThrows_Returns500WithTheCatalogMessageAndLogsTheError()
        {
            _repository.Throws = true;
            _hiring.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetApplicantCountsAsync(3),
                await service.GetApplicantsAsync(new ApplicantQueryDTO { JobId = 3 }),
                await service.GetApplicantAsync(9),
                await service.GetApplicantFileAsync(9, 5),
                await service.GetApplicantMessagesAsync(new MessageQueryDTO { ApplicationId = 9 }),
                await service.AddApplicantNoteAsync(new ApplicantNoteDTO { ApplicationId = 9, Note = "x" }),
                await service.SendApplicantMessageAsync(new MessageDTO { ApplicationId = 9, Body = "x" }),
                await service.ProposeInterviewAsync(new InterviewDTO { ApplicationId = 9 }),
                await service.ChangeApplicantStatusAsync(new ApplicantStatusDTO { ApplicationId = 9 }),
                await service.CancelInterviewAsync(new InterviewCancelDTO { InterviewId = 4 })
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }
    }
}
