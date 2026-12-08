namespace CatholicConnect.JobPortal.Application.Tests.Services.Notice
{
    /// <summary>
    /// Hand-written fake of INoticeRepository: answers what a test sets.
    /// </summary>
    public sealed class FakeNoticeRepository: INoticeRepository
    {
        /// <summary>Gets or sets the page.</summary>
        public HiringPageResult<NoticeResult> Page { get; set; } = new() { Result = (int)HiringStatus.Done };

        /// <summary>Gets or sets the count.</summary>
        public NoticeCountResult Count { get; set; } = new() { Result = (int)HiringStatus.Done, Count = 4 };

        /// <summary>Gets or sets the answer of the marks.</summary>
        public HiringResult Write { get; set; } = new() { Result = (int)HiringStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<HiringPageResult<NoticeResult>> GetNoticesAsync(NoticeQueryDTO query)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Answers the configured count.</summary>
        /// <returns>The count.</returns>
        public Task<NoticeCountResult> GetUnreadNoticeCountAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Count);
        }

        /// <summary>Answers the configured mark.</summary>
        /// <param name="id">The notice id.</param>
        /// <returns>The mark.</returns>
        public Task<HiringResult> MarkNoticeReadAsync(long id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured mark.</summary>
        /// <returns>The mark.</returns>
        public Task<HiringResult> MarkAllNoticesReadAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }
    }

    /// <summary>
    /// Tests for <see cref="NoticeService"/> (PHASE.md D5-11): the sentence of every kind built from the catalog (coalesced counts, the employer or the applicant as
    /// the sender of a message, the status name), the 401 of an account that is no longer current, the marks and every exception path.
    /// </summary>
    public class NoticeServiceTests
    {
        private readonly FakeNoticeRepository _repository = new();

        private readonly RecordingLogger<NoticeService> _logger = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private NoticeService Service()
        {
            return new NoticeService(_repository, new UserContextData { UserId = 7 }, _logger);
        }

        [Theory]
        [InlineData(NoticeKind.NewApplication, 1, null, false, "A new application for Organist.")]
        [InlineData(NoticeKind.NewApplication, 3, null, false, "3 new applications for Organist.")]
        [InlineData(NoticeKind.ApplicationWithdrawn, 1, null, false, "Dora Seeker withdrew the application for Organist.")]
        [InlineData(NoticeKind.StatusChanged, 1, 2, true, "Your application for Organist is now Shortlisted.")]
        [InlineData(NoticeKind.StatusChanged, 1, 4, true, "Your application for Organist is now Not Selected.")]
        [InlineData(NoticeKind.NewMessage, 1, null, true, "A new message from St Mary about Organist.")]
        [InlineData(NoticeKind.NewMessage, 5, null, false, "5 new messages from Dora Seeker about Organist.")]
        [InlineData(NoticeKind.InterviewProposed, 1, null, true, "St Mary proposed an interview for Organist.")]
        [InlineData(NoticeKind.InterviewAccepted, 1, null, false, "Dora Seeker accepted the interview for Organist.")]
        [InlineData(NoticeKind.AnotherTimeAsked, 1, null, false, "Dora Seeker asked for another interview time for Organist.")]
        [InlineData(NoticeKind.InterviewCancelled, 1, null, true, "St Mary cancelled the interview for Organist.")]
        [InlineData(NoticeKind.InvitationToApply, 1, null, true, "St Mary invited you to apply for Organist.")]
        [InlineData((NoticeKind)99, 1, null, false, "An update about Organist.")]
        public async Task GetNoticesAsync_BuildsTheSentenceOfEachKind(NoticeKind kind, int count, int? status, bool applicantSide, string text)
        {
            _repository.Page = new HiringPageResult<NoticeResult>
            {
                Result = (int)HiringStatus.Done,
                Page = new PagedResult<NoticeResult> { Items = [new NoticeResult { Id = 1, Kind = (int)kind, Count = count, Status = status, IsApplicantSide = applicantSide, JobTitle = "Organist", HiringName = "St Mary", ApplicantName = "Dora Seeker" }] }
            };

            var result = await Service().GetNoticesAsync(new NoticeQueryDTO());

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(text, Assert.Single(Assert.IsType<PagedResult<NoticeResult>>(result.ResultData).Items).Text);
        }

        [Theory]
        [InlineData(NoticeKind.ApplicationWithdrawn, 1, "", "An applicant withdrew the application for Organist.")]
        [InlineData(NoticeKind.InterviewAccepted, 1, " ", "An applicant accepted the interview for Organist.")]
        [InlineData(NoticeKind.AnotherTimeAsked, 1, "", "An applicant asked for another interview time for Organist.")]
        [InlineData(NoticeKind.NewMessage, 1, "", "A new message from an applicant about Organist.")]
        [InlineData(NoticeKind.NewMessage, 4, "", "4 new messages from an applicant about Organist.")]
        [InlineData(NoticeKind.NewApplication, 1, "", "A new application for Organist.")]
        public void NoticeText_NoApplicantName_SaysAnApplicantWithoutALeadingBlank(NoticeKind kind, int count, string applicantName, string text)
        {
            var notice = new NoticeResult { Kind = (int)kind, Count = count, IsApplicantSide = false, JobTitle = "Organist", HiringName = "St Mary", ApplicantName = applicantName };

            Assert.Equal(text, NoticeService.NoticeText(notice));
        }

        [Fact]
        public void NoticeText_NoApplicantName_TheApplicantSideStillNamesTheEmployer()
        {
            var notice = new NoticeResult { Kind = (int)NoticeKind.NewMessage, Count = 1, IsApplicantSide = true, JobTitle = "Organist", HiringName = "St Mary", ApplicantName = string.Empty };

            Assert.Equal("A new message from St Mary about Organist.", NoticeService.NoticeText(notice));
        }

        [Theory]
        [InlineData(1, "1 new job matches your alert \"Organ jobs\".")]
        [InlineData(3, "3 new jobs match your alert \"Organ jobs\".")]
        public async Task GetNoticesAsync_Kind9_NamesTheAlertAndKeepsItsTarget(int count, string text)
        {
            _repository.Page = new HiringPageResult<NoticeResult>
            {
                Result = (int)HiringStatus.Done,
                Page = new PagedResult<NoticeResult> { Items = [new NoticeResult { Id = 1, Kind = (int)NoticeKind.NewAlertJobs, Count = count, JobAlertId = 12, AlertName = "Organ jobs" }] }
            };

            var notice = Assert.Single(Assert.IsType<PagedResult<NoticeResult>>((await Service().GetNoticesAsync(new NoticeQueryDTO())).ResultData).Items);

            Assert.Equal((text, 12), (notice.Text, notice.JobAlertId));
            Assert.Equal(text, NoticeService.NoticeText(notice));
        }

        [Fact]
        public async Task ReadsOfAnAccountNoLongerCurrent_Return401()
        {
            _repository.Page = new HiringPageResult<NoticeResult> { Result = (int)HiringStatus.NotAllowed };
            _repository.Count = new NoticeCountResult { Result = (int)HiringStatus.NotAllowed };

            var page = await Service().GetNoticesAsync(new NoticeQueryDTO());
            var count = await Service().GetUnreadNoticeCountAsync();

            Assert.Equal((ErrorCodes.UnAuthorized, JobPortalMessages.SessionEnded), (page.StatusCode, page.StatusMessage));
            Assert.Equal((ErrorCodes.UnAuthorized, JobPortalMessages.SessionEnded, null), (count.StatusCode, count.StatusMessage, count.ResultData));
        }

        [Fact]
        public async Task GetUnreadNoticeCountAsync_AnswersTheCount()
        {
            var result = await Service().GetUnreadNoticeCountAsync();

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully, 4), (result.StatusCode, result.StatusMessage, Assert.IsType<NoticeCountResult>(result.ResultData).Count));
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, JobPortalMessages.NoticeMarkedRead)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.NoticeNotFound)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.UnAuthorized, JobPortalMessages.SessionEnded)]
        [InlineData(HiringStatus.Invalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task MarkNoticeReadAsync_MapsEveryOutcome(HiringStatus status, int code, string message)
        {
            _repository.Write = new HiringResult { Result = (int)status };

            var result = await Service().MarkNoticeReadAsync(12);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(HiringStatus.Done, ErrorCodes.Success, JobPortalMessages.AllNoticesMarkedRead)]
        [InlineData(HiringStatus.NotAllowed, ErrorCodes.UnAuthorized, JobPortalMessages.SessionEnded)]
        [InlineData(HiringStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task MarkAllNoticesReadAsync_MapsEveryOutcome(HiringStatus status, int code, string message)
        {
            _repository.Write = new HiringResult { Result = (int)status };

            var result = await Service().MarkAllNoticesReadAsync();

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        [Fact]
        public async Task EveryAction_RepositoryThrows_Returns500WithTheCatalogMessageAndLogsTheError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetNoticesAsync(new NoticeQueryDTO()), await service.GetUnreadNoticeCountAsync(), await service.MarkNoticeReadAsync(1), await service.MarkAllNoticesReadAsync()];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }
    }
}
