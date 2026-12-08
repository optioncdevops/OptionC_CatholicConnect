namespace CatholicConnect.Parish.Application.Tests.Services.MyMinistry
{
    /// <summary>
    /// Tests for <see cref="MyMinistryService"/>: the reads of the Groups page (found, not found, a non-positive id without a database call), the attachment read
    /// from the meeting attachment folder (no row, a missing file logged as a warning, the PDF file), the edit from Groups by an office bearer (P64: no edit right
    /// answers Forbidden without a ministry call, an edit right runs the ministry method with the kind of the right), the unauthenticated refusal, the logged
    /// exception paths and the null queries.
    /// </summary>
    public class MyMinistryServiceTests
    {
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2, 3];

        private readonly FakeMyMinistryRepository _repository = new();
        private readonly FakeMinistryService _ministry = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<MyMinistryService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private MyMinistryService Service(UserContextData? user = null)
        {
            return new MyMinistryService(_repository, _ministry, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The templates of the entries written at one level, in order.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates (an empty text for an entry without one).</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>The list answers the cards of the user's ministries.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMinistriesAsync_Cards_ReturnsSuccessWithTheCards()
        {
            var result = await Service().GetMyMinistriesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Cards, result.ResultData);
            Assert.Equal([nameof(IMyMinistryRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>A user without ministries gets an empty list with Success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMinistriesAsync_NoMinistry_ReturnsSuccessWithAnEmptyList()
        {
            _repository.Cards = [];

            var result = await Service().GetMyMinistriesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<MyMinistryCardResult>>(result.ResultData));
        }

        /// <summary>The ministry read answers the ministry, or NotFound when it is not the user's.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMinistryAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetMyMinistryAsync(3);
            var ministry = _repository.Ministry;
            _repository.Ministry = null;
            var missing = await Service().GetMyMinistryAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(ministry, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMyMinistryRepository.GetByIdAsync), nameof(IMyMinistryRepository.GetByIdAsync)], _repository.Calls);
        }

        /// <summary>The activities pass the query on and answer the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetActivitiesAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new MyMinistryQueryDTO { Id = 3, Search = "Fe" };

            var result = await Service().GetActivitiesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Activities, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMyMinistryRepository.GetActivitiesAsync)], _repository.Calls);
        }

        /// <summary>The meetings pass the query on and answer the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMeetingsAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new MyMinistryQueryDTO { Id = 3, Search = "Mo" };

            var result = await Service().GetMeetingsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Meetings, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMyMinistryRepository.GetMeetingsAsync)], _repository.Calls);
        }

        /// <summary>The meeting read passes the ministry and the meeting on and answers the meeting, or NotFound when there is none.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMeetingAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetMeetingAsync(3, 5);
            var meeting = _repository.Meeting;
            _repository.Meeting = null;
            var missing = await Service().GetMeetingAsync(3, 5);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(meeting, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        /// <summary>A non-positive id answers NotFound without a database call or a file read in every method that takes one.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task EveryIdMethod_NonPositiveId_ReturnsNotFoundWithoutReading(int id)
        {
            _files.Files[$"{ParishFilePaths.MeetingAttachmentFolder}/stored.pdf"] = _pdf;
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "stored.pdf", OriginalFileName = "minutes.pdf" };
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetMyMinistryAsync(id), await service.GetMeetingAsync(id, 5), await service.GetMeetingAsync(3, id),
                await service.GetAttachmentAsync(id, 5, 8), await service.GetAttachmentAsync(3, id, 8), await service.GetAttachmentAsync(3, 5, id)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A stored attachment is read from the meeting attachment folder and answered as a PDF file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_FileStored_ReturnsThePdfFile()
        {
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "stored.pdf", OriginalFileName = "minutes.pdf" };
            _files.Files[$"{ParishFilePaths.MeetingAttachmentFolder}/stored.pdf"] = _pdf;

            var result = await Service().GetAttachmentAsync(3, 5, 8);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ParishFilePaths.PdfContentType, file.ContentType);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal(_pdf, file.Content);
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Equal(5, _repository.ReceivedMeetingId);
            Assert.Equal(8, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMyMinistryRepository.GetAttachmentFileAsync)], _repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A file stored under the same name in another folder is not served.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_FileOnlyInAnotherFolder_ReturnsNotFound()
        {
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "stored.pdf", OriginalFileName = "minutes.pdf" };
            _files.Files["Other/stored.pdf"] = _pdf;

            var result = await Service().GetAttachmentAsync(3, 5, 8);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        /// <summary>An attachment the user may not see answers NotFound without a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_NoSuchAttachment_ReturnsNotFound()
        {
            var result = await Service().GetAttachmentAsync(3, 5, 8);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([nameof(IMyMinistryRepository.GetAttachmentFileAsync)], _repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A row whose file is missing answers NotFound and logs the missing file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_RowWithoutAFile_ReturnsNotFoundAndLogsAWarning()
        {
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "missing.pdf", OriginalFileName = "minutes.pdf" };

            var result = await Service().GetAttachmentAsync(3, 5, 8);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([ParishLogMessages.MeetingAttachmentMissing], Logged(LogLevel.Warning));
            Assert.Empty(Logged(LogLevel.Error));
        }

        /// <summary>The edit methods of Groups called once each with a ministry 3 or a member row 9.</summary>
        /// <param name="service">The service.</param>
        /// <returns>The answers in the order of IMyMinistryService.</returns>
        private static async Task<ResultArgs[]> EditCalls(MyMinistryService service)
        {
            return
            [
                await service.GetMinistryForEditAsync(3), await service.GetMembersAsync(new MinistryMemberQueryDTO { MinistryId = 3 }), await service.GetMemberAsync(9),
                await service.SearchPeopleAsync(new MyMinistryPeopleQueryDTO { MinistryId = 3, PersonType = 10 }), await service.UpdateMinistryAsync(new MinistryUpdateDTO { Id = 3 }),
                await service.AddMemberAsync(new MinistryMemberDTO { MinistryId = 3 }), await service.UpdateMemberAsync(new MinistryMemberUpdateDTO { Id = 9 }),
                await service.DeleteMemberAsync(9)
            ];
        }

        /// <summary>Every method refuses a request without a user, without a database or ministry call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetMyMinistriesAsync(), await service.GetMyMinistryAsync(3), await service.GetActivitiesAsync(new MyMinistryQueryDTO { Id = 3 }),
                await service.GetMeetingsAsync(new MyMinistryQueryDTO { Id = 3 }), await service.GetMeetingAsync(3, 5), await service.GetAttachmentAsync(3, 5, 8),
                await service.GetOptionsAsync(), .. await EditCalls(service)
            ];

            Assert.Equal(15, results.Length);
            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_ministry.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Without the edit right every edit method answers Forbidden with the office-bearer message and never calls the ministry service.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EditMethods_NoEditRight_ReturnForbiddenWithoutAMinistryCall()
        {
            _repository.EditRight = null;

            var results = await EditCalls(Service());

            Assert.All(results, result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ParishMessages.MinistryNotOfficeBearer, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal("Only An Office Bearer Of This Ministry Can Change It From My Ministries.", ParishMessages.MinistryNotOfficeBearer);
            Assert.Equal(Enumerable.Repeat(nameof(IMyMinistryRepository.GetEditRightAsync), 8), _repository.Calls);
            Assert.Empty(_ministry.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A non-positive ministry or member row answers Forbidden without a database or ministry call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task EditMethods_NonPositiveId_ReturnForbiddenWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetMinistryForEditAsync(id), await service.GetMembersAsync(new MinistryMemberQueryDTO { MinistryId = id }), await service.GetMemberAsync(id),
                await service.SearchPeopleAsync(new MyMinistryPeopleQueryDTO { MinistryId = id, PersonType = 10 }), await service.UpdateMinistryAsync(new MinistryUpdateDTO { Id = id }),
                await service.AddMemberAsync(new MinistryMemberDTO { MinistryId = id }), await service.UpdateMemberAsync(new MinistryMemberUpdateDTO { Id = id }),
                await service.DeleteMemberAsync(id)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ParishMessages.MinistryNotOfficeBearer, result.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_ministry.Calls);
        }

        /// <summary>With the edit right every edit method reads the right by the ministry or the member row, then runs its ministry method once with the kind of
        /// the right and answers the ministry answer unchanged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EditMethods_WithAnEditRight_RunTheMinistryMethodWithTheKindOfTheRight()
        {
            _repository.EditRight = new MyMinistryEditRightResult { MinistryId = 3, Kind = (byte)MinistryKind.Community };
            _ministry.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.MinistryInactive };
            var service = Service();
            var people = new MyMinistryPeopleQueryDTO { MinistryId = 3, PersonType = 10, Search = "Jo" };
            var ministry = new MinistryUpdateDTO { Id = 3, Name = "Youth Community" };
            var add = new MinistryMemberDTO { MinistryId = 3, PersonType = 10, PersonId = 21, ManagementRoleId = 2 };
            var update = new MinistryMemberUpdateDTO { Id = 9, PersonType = 10, PersonId = 21, ManagementRoleId = 2 };

            Assert.Same(_ministry.Answer, await service.GetMinistryForEditAsync(3));
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Null(_repository.ReceivedMinistryMemberId);
            Assert.Equal(MinistryKind.Community, _ministry.ReceivedKind);
            Assert.Equal(3, _ministry.ReceivedArgument);

            var membersQuery = new MinistryMemberQueryDTO { MinistryId = 3 };
            Assert.Same(_ministry.Answer, await service.GetMembersAsync(membersQuery));
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Null(_repository.ReceivedMinistryMemberId);
            Assert.Equal(MinistryKind.Community, _ministry.ReceivedKind);
            Assert.Same(membersQuery, _ministry.ReceivedArgument);

            Assert.Same(_ministry.Answer, await service.GetMemberAsync(9));
            Assert.Null(_repository.ReceivedMinistryId);
            Assert.Equal(9, _repository.ReceivedMinistryMemberId);
            Assert.Equal(MinistryKind.Community, _ministry.ReceivedKind);
            Assert.Equal(9, _ministry.ReceivedArgument);

            Assert.Same(_ministry.Answer, await service.SearchPeopleAsync(people));
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Null(_repository.ReceivedMinistryMemberId);
            Assert.Same(people, _ministry.ReceivedArgument);

            Assert.Same(_ministry.Answer, await service.UpdateMinistryAsync(ministry));
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Null(_repository.ReceivedMinistryMemberId);
            Assert.Equal(MinistryKind.Community, _ministry.ReceivedKind);
            Assert.Same(ministry, _ministry.ReceivedArgument);

            Assert.Same(_ministry.Answer, await service.AddMemberAsync(add));
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Null(_repository.ReceivedMinistryMemberId);
            Assert.Equal(MinistryKind.Community, _ministry.ReceivedKind);
            Assert.Same(add, _ministry.ReceivedArgument);

            Assert.Same(_ministry.Answer, await service.UpdateMemberAsync(update));
            Assert.Null(_repository.ReceivedMinistryId);
            Assert.Equal(9, _repository.ReceivedMinistryMemberId);
            Assert.Equal(MinistryKind.Community, _ministry.ReceivedKind);
            Assert.Same(update, _ministry.ReceivedArgument);

            Assert.Same(_ministry.Answer, await service.DeleteMemberAsync(9));
            Assert.Null(_repository.ReceivedMinistryId);
            Assert.Equal(9, _repository.ReceivedMinistryMemberId);
            Assert.Equal(MinistryKind.Community, _ministry.ReceivedKind);
            Assert.Equal(9, _ministry.ReceivedArgument);

            Assert.Equal(Enumerable.Repeat(nameof(IMyMinistryRepository.GetEditRightAsync), 8), _repository.Calls);
            Assert.Equal(
                [
                    nameof(IMinistryService.GetMinistryAsync), nameof(IMinistryService.GetMembersAsync), nameof(IMinistryService.GetMemberAsync),
                    nameof(IMinistryService.SearchPeopleAsync), nameof(IMinistryService.UpdateMinistryAsync), nameof(IMinistryService.AddMemberAsync),
                    nameof(IMinistryService.UpdateMemberAsync), nameof(IMinistryService.DeleteMemberAsync)
                ],
                _ministry.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Each kind of the edit right reaches the ministry service as that kind, whatever the request says.</summary>
        /// <param name="kind">The kind of the edit right.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(MinistryKind.Association)]
        [InlineData(MinistryKind.Council)]
        [InlineData(MinistryKind.Community)]
        public async Task UpdateMinistryAsync_EachKindOfTheRight_ReachesTheMinistryService(MinistryKind kind)
        {
            _repository.EditRight = new MyMinistryEditRightResult { MinistryId = 3, Kind = (byte)kind };
            _ministry.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };

            var result = await Service().UpdateMinistryAsync(new MinistryUpdateDTO { Id = 3, Name = "Name" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(kind, _ministry.ReceivedKind);
        }

        /// <summary>The member add answers the Created answer of the ministry service with the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddMemberAsync_WithAnEditRight_ReturnsTheCreatedAnswer()
        {
            _ministry.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };

            var result = await Service().AddMemberAsync(new MinistryMemberDTO { MinistryId = 3, PersonType = 10, PersonId = 21, ManagementRoleId = 2 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Equal(MinistryKind.Council, _ministry.ReceivedKind);
        }

        /// <summary>The options of the member dialog need no edit right and answer the options of the ministry service.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_SignedIn_ReturnsTheMinistryOptionsWithoutAnEditRight()
        {
            _repository.EditRight = null;

            var result = await Service().GetOptionsAsync();

            Assert.Same(_ministry.Answer, result);
            Assert.Equal([nameof(IMinistryService.GetOptionsAsync)], _ministry.Calls);
            Assert.NotNull(_ministry.ReceivedKind);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every edit method answers InternalServerError when the edit right read throws, logs it with its template and never calls the ministry service.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EditMethods_RepositoryThrows_ReturnInternalServerErrorAndLog()
        {
            _repository.Throws = true;

            var results = await EditCalls(Service());

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(Enumerable.Repeat(ParishLogMessages.GetMyMinistryEditRightFailed, 8), Logged(LogLevel.Error));
            Assert.All(_logger.Entries.Where(entry => entry.Level == LogLevel.Error), entry => Assert.IsType<InvalidOperationException>(entry.Exception));
            Assert.Empty(_ministry.Calls);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetMyMinistriesAsync(), await service.GetMyMinistryAsync(3), await service.GetActivitiesAsync(new MyMinistryQueryDTO { Id = 3 }),
                await service.GetMeetingsAsync(new MyMinistryQueryDTO { Id = 3 }), await service.GetMeetingAsync(3, 5), await service.GetAttachmentAsync(3, 5, 8)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetMyMinistriesFailed, ParishLogMessages.GetMyMinistriesFailed, ParishLogMessages.GetMyMinistriesFailed,
                    ParishLogMessages.GetMyMinistriesFailed, ParishLogMessages.GetMyMinistriesFailed, ParishLogMessages.GetMeetingAttachmentFailed
                ],
                Logged(LogLevel.Error));
            Assert.All(_logger.Entries.Where(entry => entry.Level == LogLevel.Error), entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a query or a body refuse a null one.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullQuery_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetActivitiesAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMeetingsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SearchPeopleAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateMinistryAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddMemberAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateMemberAsync(null!));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_ministry.Calls);
        }
    }
}
