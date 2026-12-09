namespace CatholicConnect.JobPortal.Application.Tests.Services.Application
{
    /// <summary>
    /// Hand-written fake of IApplicationRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeApplicationRepository: IApplicationRepository
    {
        /// <summary>Gets or sets the apply form (null = out of reach); a form not applied to by default, so the Apply pre-check passes.</summary>
        public ApplyFormResult? Form { get; set; } = new() { JobId = 3, Title = "Teacher" };

        /// <summary>Gets or sets the application (null = not the account's).</summary>
        public MyApplicationResult? Application { get; set; }

        /// <summary>Gets or sets the answer of apply.</summary>
        public ApplyOutcomeResult Outcome { get; set; } = new() { Result = 42, ResumeRecorded = true };

        /// <summary>Gets or sets the answer of withdraw.</summary>
        public SeekerResult Withdrawn { get; set; } = new() { Result = (int)SeekerJobStatus.Done };

        /// <summary>Gets or sets the answer of the external actions.</summary>
        public ExternalApplyResult External { get; set; } = new() { Result = (int)SeekerJobStatus.Done, Url = "https://example.org/apply" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether only the apply call throws (after the files are stored).</summary>
        public bool ApplyThrows { get; set; }

        /// <summary>Gets the record apply received.</summary>
        public ApplicationRecordDTO? Recorded { get; private set; }

        /// <summary>Answers the configured form.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The form, or null.</returns>
        public Task<ApplyFormResult?> GetApplyFormAsync(int jobId)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MyApplicationRowResult>> GetMyApplicationsAsync(MyApplicationsQueryDTO query)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<MyApplicationRowResult>());
        }

        /// <summary>Answers the configured application.</summary>
        /// <param name="id">The application id.</param>
        /// <returns>The application, or null.</returns>
        public Task<MyApplicationResult?> GetMyApplicationAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Application);
        }

        /// <summary>Records the application and answers the configured outcome.</summary>
        /// <param name="input">The record.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ApplyOutcomeResult> ApplyAsync(ApplicationRecordDTO input)
        {
            Recorded = input;
            return Throws || ApplyThrows ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Answers the configured external result.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The configured result.</returns>
        public Task<ExternalApplyResult> OpenExternalLinkAsync(int jobId)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(External);
        }

        /// <summary>Answers the configured external result.</summary>
        /// <param name="input">The mark.</param>
        /// <returns>The configured result.</returns>
        public Task<ExternalApplyResult> MarkExternalAppliedAsync(MarkExternalAppliedDTO input)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(External);
        }

        /// <summary>Answers the configured withdraw result.</summary>
        /// <param name="id">The application id.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> WithdrawApplicationAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Withdrawn);
        }
    }

    /// <summary>
    /// Tests for <see cref="ApplicationService"/> (PHASE.md D4-8 to D4-11): the size (413) and type by content (415) checks before anything is stored, the
    /// library résumé copied (404 when it is not the account's), the files kept only when the database records them (all removed on a refusal or an error, the
    /// résumé copy removed when the job hides it), every SeekerJobStatus mapped, the completeness of the apply form and the external link.
    /// </summary>
    public class ApplicationServiceTests
    {
        private readonly FakeApplicationRepository _repository = new();

        private readonly FakeResumeRepository _resumes = new();

        private readonly FakeFileHandlerService _files = new();

        private readonly FakeHiringRepository _hiring = new();

        private readonly RecordingLogger<ApplicationService> _logger = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private ApplicationService Service()
        {
            return new ApplicationService(_repository, _resumes, _hiring, _files, new UserContextData { UserId = 7 }, _logger);
        }

        /// <summary>Builds an uploaded file.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="content">The bytes.</param>
        /// <returns>The upload.</returns>
        private static FormFile Upload(string name, byte[] content)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>The first bytes of a PDF.</summary>
        /// <returns>A small PDF-like content.</returns>
        private static byte[] Pdf()
        {
            return [.. "%PDF-1.7 test"u8];
        }

        [Fact]
        public async Task ApplyAsync_LibraryResume_CopiesItAndRecordsTheApplication()
        {
            _resumes.File = new ResumeFileResult { Id = 4, Name = "My CV", FileType = ResumeLimits.PdfType, FileName = "stored.pdf" };
            _files.Add(JobPortalFilePaths.ResumeFolder, "stored.pdf", Pdf());

            var result = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeId = 4, CoverLetter = "  Hello  ", Answers = """[{"questionId":1,"value":"Yes","optionIds":[]}]""" });

            Assert.Equal((ErrorCodes.Created, JobPortalMessages.ApplicationSent), (result.StatusCode, result.StatusMessage));
            Assert.Equal(42, Assert.IsType<ApplicationSavedResult>(result.ResultData).Id);
            var file = Assert.Single(_repository.Recorded!.Files);
            Assert.Equal((int)ApplicationFileKind.Resume, file.Kind);
            Assert.Equal("My CV.pdf", file.DisplayName);
            Assert.StartsWith(JobPortalFilePaths.Applications, Assert.Single(_files.Saved), StringComparison.Ordinal);
            Assert.Equal("Hello", _repository.Recorded.CoverLetter);
            Assert.Equal(1, Assert.Single(_repository.Recorded.Answers).QuestionId);
            Assert.Equal([4], _resumes.Ids);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task ApplyAsync_UploadAndFileAnswer_StoresBothWithServerNames()
        {
            var result = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf", Pdf()), AnswerFiles = [Upload("licence.pdf", Pdf())], AnswerFileQuestionIds = [9] });

            Assert.Equal((ErrorCodes.Created, JobPortalMessages.ApplicationSent), (result.StatusCode, result.StatusMessage));
            Assert.Equal(2, _files.Saved.Count);
            Assert.Equal([(int)ApplicationFileKind.Resume, (int)ApplicationFileKind.Answer], _repository.Recorded!.Files.Select(file => file.Kind));
            Assert.Equal(9, _repository.Recorded.Files[1].QuestionId);
            Assert.Equal("licence.pdf", _repository.Recorded.Files[1].DisplayName);
            Assert.DoesNotContain(_repository.Recorded.Files, file => file.FileName is "cv.pdf" or "licence.pdf");
            Assert.Contains("\"QuestionId\":9", _repository.Recorded.FilesJson(), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(SeekerJobStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.JobNotFound)]
        [InlineData(SeekerJobStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(SeekerJobStatus.AnswersInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.ApplyAnswersInvalid)]
        [InlineData(SeekerJobStatus.ResumeRequired, ErrorCodes.UnprocessableEntity, JobPortalMessages.ApplyResumeRequired)]
        [InlineData(SeekerJobStatus.CoverLetterRequired, ErrorCodes.UnprocessableEntity, JobPortalMessages.ApplyCoverLetterRequired)]
        [InlineData(SeekerJobStatus.AlreadyApplied, ErrorCodes.Conflict, JobPortalMessages.AlreadyApplied)]
        [InlineData(SeekerJobStatus.NotClicked, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ApplyAsync_Refused_RemovesEveryNewFileAndMapsTheStatus(SeekerJobStatus status, int code, string message)
        {
            _repository.Outcome = new ApplyOutcomeResult { Result = (int)status };

            var result = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf", Pdf()), AnswerFiles = [Upload("a.pdf", Pdf())], AnswerFileQuestionIds = [9] });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Equal(_files.Saved, _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task ApplyAsync_RepositoryThrows_RemovesTheFilesLogsAndReturns500()
        {
            _repository.ApplyThrows = true;

            var result = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf", Pdf()) });

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Single(_files.Saved);
            Assert.Equal(_files.Saved, _files.Deleted);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Error, entry.Level);
            Assert.IsType<InvalidOperationException>(entry.Exception);
        }

        [Fact]
        public async Task ApplyAsync_JobOutOfReach_Returns404BeforeAnyFileIsChecked()
        {
            _repository.Form = null;

            var result = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf", Pdf()), AnswerFiles = [Upload("a.pdf", new byte[ResumeLimits.MaxBytes + 1])], AnswerFileQuestionIds = [9] });

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.JobNotFound), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Saved);
            Assert.Null(_repository.Recorded);
            Assert.Empty(_resumes.Ids);
        }

        [Fact]
        public async Task ApplyAsync_AlreadyApplied_Returns409BeforeAnyFileIsStored()
        {
            _repository.Form = new ApplyFormResult { JobId = 3, HasApplied = true };

            var result = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf", Pdf()) });

            Assert.Equal((ErrorCodes.Conflict, JobPortalMessages.AlreadyApplied), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Saved);
            Assert.Null(_repository.Recorded);
        }

        [Fact]
        public async Task ApplyAsync_ResumeHiddenByTheJob_RemovesOnlyTheResumeCopy()
        {
            _repository.Outcome = new ApplyOutcomeResult { Result = 50, ResumeRecorded = false };

            var result = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf", Pdf()), AnswerFiles = [Upload("a.pdf", Pdf())], AnswerFileQuestionIds = [9] });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(_files.Saved[0], Assert.Single(_files.Deleted));
        }

        [Fact]
        public async Task ApplyAsync_TooLargeOrWrongType_RefusedBeforeStoring()
        {
            var resumeTooLarge = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf", new byte[ResumeLimits.MaxBytes + 1]) });
            var answerTooLarge = await Service().ApplyAsync(new ApplyDTO { JobId = 3, AnswerFiles = [Upload("a.pdf", new byte[ResumeLimits.MaxBytes + 1])], AnswerFileQuestionIds = [9] });
            var resumeType = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.exe", Pdf()) });
            var answerType = await Service().ApplyAsync(new ApplyDTO { JobId = 3, AnswerFiles = [Upload("a.docx", Pdf())], AnswerFileQuestionIds = [9] });

            Assert.Equal((ErrorCodes.PayloadTooLarge, JobPortalMessages.ResumeTooLarge), (resumeTooLarge.StatusCode, resumeTooLarge.StatusMessage));
            Assert.Equal((ErrorCodes.PayloadTooLarge, JobPortalMessages.AnswerFileTooLarge), (answerTooLarge.StatusCode, answerTooLarge.StatusMessage));
            Assert.Equal((ErrorCodes.UnsupportedMediaType, JobPortalMessages.ResumeTypeInvalid), (resumeType.StatusCode, resumeType.StatusMessage));
            Assert.Equal((ErrorCodes.UnsupportedMediaType, JobPortalMessages.AnswerFileTypeInvalid), (answerType.StatusCode, answerType.StatusMessage));
            Assert.Empty(_files.Saved);
            Assert.Null(_repository.Recorded);
        }

        [Fact]
        public async Task ApplyAsync_LibraryResumeNotTheAccountsOrMissing_Returns404()
        {
            var notTheAccounts = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeId = 4 });
            _resumes.File = new ResumeFileResult { Id = 4, Name = "CV", FileType = ResumeLimits.PdfType, FileName = "gone.pdf" };
            var missing = await Service().ApplyAsync(new ApplyDTO { JobId = 3, ResumeId = 4 });

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.ResumeNotFound), (notTheAccounts.StatusCode, notTheAccounts.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.FileNotFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Null(_repository.Recorded);
        }

        [Fact]
        public async Task GetApplyFormAsync_WorksOutTheCompleteness()
        {
            _repository.Form = new ApplyFormResult { JobId = 3, Title = "Teacher", CompletenessItems = [new() { Code = "headline", IsDone = true }, new() { Code = "about", IsDone = false }, new() { Code = "skills", IsDone = true }] };

            var result = await Service().GetApplyFormAsync(3);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            var form = Assert.IsType<ApplyFormResult>(result.ResultData);
            Assert.Equal(66, form.Completeness.Percent);
            Assert.Equal(["about"], form.Completeness.Missing);
            Assert.Equal("Teacher", form.JobTitle);
        }

        [Fact]
        public async Task GetApplyFormAsync_AlreadyApplied_Returns409WithoutTheForm()
        {
            _repository.Form = new ApplyFormResult { JobId = 3, HasApplied = true };

            var result = await Service().GetApplyFormAsync(3);

            Assert.Equal((ErrorCodes.Conflict, JobPortalMessages.AlreadyApplied), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetApplyFormAndGetMyApplication_OutOfReach_Return404()
        {
            _repository.Form = null;
            var form = await Service().GetApplyFormAsync(3);
            var application = await Service().GetMyApplicationAsync(6);
            _repository.Application = new MyApplicationResult { Id = 6 };
            var found = await Service().GetMyApplicationAsync(6);

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.JobNotFound), (form.StatusCode, form.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.ApplicationNotFound), (application.StatusCode, application.StatusMessage));
            Assert.Same(_repository.Application, found.ResultData);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (found.StatusCode, found.StatusMessage));
            var list = await Service().GetMyApplicationsAsync(new MyApplicationsQueryDTO());
            Assert.IsType<PagedResult<MyApplicationRowResult>>(list.ResultData);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (list.StatusCode, list.StatusMessage));
        }

        [Theory]
        [InlineData(SeekerJobStatus.Done, ErrorCodes.Success, JobPortalMessages.ApplicationWithdrawn)]
        [InlineData(SeekerJobStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.ApplicationNotFound)]
        [InlineData(SeekerJobStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(SeekerJobStatus.NotWithdrawable, ErrorCodes.Conflict, JobPortalMessages.ApplicationNotWithdrawable)]
        [InlineData(SeekerJobStatus.SavedLimit, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task WithdrawApplicationAsync_MapsEveryOutcome(SeekerJobStatus status, int code, string message)
        {
            _repository.Withdrawn = new SeekerResult { Result = (int)status };

            var result = await Service().WithdrawApplicationAsync(6);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        [Fact]
        public async Task OpenExternalLinkAsync_AnswersTheLinkOr404()
        {
            var opened = await Service().OpenExternalLinkAsync(8);
            _repository.External = new ExternalApplyResult { Result = (int)SeekerJobStatus.NotFound };
            var refused = await Service().OpenExternalLinkAsync(8);

            Assert.Equal("https://example.org/apply", Assert.IsType<ExternalLinkResult>(opened.ResultData).Url);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (opened.StatusCode, opened.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.JobNotFound), (refused.StatusCode, refused.StatusMessage));
            Assert.Null(refused.ResultData);
        }

        [Theory]
        [InlineData(SeekerJobStatus.Done, true, ErrorCodes.Success, JobPortalMessages.ExternalAppliedSet)]
        [InlineData(SeekerJobStatus.Done, false, ErrorCodes.Success, JobPortalMessages.ExternalAppliedCleared)]
        [InlineData(SeekerJobStatus.NotClicked, true, ErrorCodes.Conflict, JobPortalMessages.ExternalNotOpened)]
        [InlineData(SeekerJobStatus.NotSeeker, true, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        public async Task MarkExternalAppliedAsync_MapsEveryOutcome(SeekerJobStatus status, bool applied, int code, string message)
        {
            _repository.External = new ExternalApplyResult { Result = (int)status };

            var result = await Service().MarkExternalAppliedAsync(new MarkExternalAppliedDTO { JobId = 8, Applied = applied });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.ApplicationNotFound)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(HiringStatus.Invalid, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetApplicationMessagesAsync_MapsTheResult(HiringStatus status, int code, string message)
        {
            _hiring.Messages = new HiringPageResult<MessageResult> { Result = (int)status };
            var query = new MessageQueryDTO { ApplicationId = 6 };

            var result = await Service().GetApplicationMessagesAsync(query);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(query, _hiring.LastArgument);
        }

        [Theory]
        [InlineData(21, ErrorCodes.Created, JobPortalMessages.MessageSent)]
        [InlineData((int)HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.ApplicationNotFound)]
        [InlineData((int)HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData((int)HiringStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.MessageInvalid)]
        [InlineData((int)HiringStatus.Withdrawn, ErrorCodes.Conflict, JobPortalMessages.MessagesClosed)]
        [InlineData((int)HiringStatus.TooManyMessages, JobPortalErrorCodes.TooManyRequests, JobPortalMessages.MessagesTooFast)]
        [InlineData((int)HiringStatus.WaitForReply, ErrorCodes.Conflict, JobPortalMessages.WaitForReply)]
        [InlineData((int)HiringStatus.Changed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SendApplicationMessageAsync_MapsEveryOutcome(int outcome, int code, string message)
        {
            _hiring.Write = new HiringResult { Result = outcome };

            var result = await Service().SendApplicationMessageAsync(new MessageDTO { ApplicationId = 6, Body = "Hello" });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(outcome > 0 ? outcome : null, (result.ResultData as HiringSavedResult)?.Id);
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, JobPortalMessages.InterviewAccepted)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.InterviewNotFound)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(HiringStatus.InterviewClosed, ErrorCodes.Conflict, JobPortalMessages.InterviewNotAnswerable)]
        [InlineData(HiringStatus.Invalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AcceptInterviewAsync_SendsTheAcceptAndMapsEveryOutcome(HiringStatus status, int code, string message)
        {
            _hiring.Write = new HiringResult { Result = (int)status };

            var result = await Service().AcceptInterviewAsync(4);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal((InterviewStatus.Accepted, 4), (_hiring.Answer, Assert.IsType<InterviewRefDTO>(_hiring.LastArgument).InterviewId));
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, JobPortalMessages.AnotherTimeRequested)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.InterviewNotFound)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(HiringStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.AnswerNoteInvalid)]
        [InlineData(HiringStatus.InterviewClosed, ErrorCodes.Conflict, JobPortalMessages.InterviewNotAnswerable)]
        [InlineData(HiringStatus.LimitReached, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AskAnotherTimeAsync_SendsTheAnswerAndMapsEveryOutcome(HiringStatus status, int code, string message)
        {
            _hiring.Write = new HiringResult { Result = (int)status };
            var input = new InterviewAnswerDTO { InterviewId = 4, Note = "Mornings" };

            var result = await Service().AskAnotherTimeAsync(input);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(InterviewStatus.AnotherTimeAsked, _hiring.Answer);
            Assert.Same(input, _hiring.LastArgument);
        }

        [Fact]
        public async Task HiringActions_RepositoryThrows_Return500AndLogTheError()
        {
            _hiring.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetApplicationMessagesAsync(new MessageQueryDTO { ApplicationId = 6 }), await service.SendApplicationMessageAsync(new MessageDTO { ApplicationId = 6, Body = "x" }),
                await service.AcceptInterviewAsync(4), await service.AskAnotherTimeAsync(new InterviewAnswerDTO { InterviewId = 4, Note = "x" })];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }

        [Fact]
        public async Task EveryAction_RepositoryThrows_Returns500WithTheCatalogMessageAndLogsTheError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetApplyFormAsync(1),
                await service.GetMyApplicationsAsync(new MyApplicationsQueryDTO()),
                await service.GetMyApplicationAsync(1),
                await service.ApplyAsync(new ApplyDTO { JobId = 1 }),
                await service.OpenExternalLinkAsync(1),
                await service.MarkExternalAppliedAsync(new MarkExternalAppliedDTO { JobId = 1 }),
                await service.WithdrawApplicationAsync(1)
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }
    }
}
