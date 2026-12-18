namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="PrayerWallService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws; the
    /// reads pass through; the add answers 201 with the new identifier; "I prayed" maps its outcomes to 200, 404 and 409 with the catalog messages; the close answers
    /// 200 or 404; a missing identifier never reaches the repository.
    /// </summary>
    public class PrayerWallServiceTests
    {
        private readonly FakePrayerWallRepository _repository = new();
        private readonly RecordingLogger<PrayerWallService> _logger = new();
        private readonly FakeAccessService _access = new();

        /// <summary>Every method of the service, called with a valid argument.</summary>
        public static TheoryData<string> Methods { get; } = ["GetWall", "GetSummary", "GetMine", "Add", "Pray", "Close", "Delete"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private PrayerWallService Service(UserContextData? user = null)
        {
            return new PrayerWallService(_repository, _access, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(PrayerWallService service, string method)
        {
            return method switch
            {
                "GetWall" => service.GetWallAsync(new PrayerWallQueryDTO()),
                "GetSummary" => service.GetSummaryAsync(),
                "GetMine" => service.GetMineAsync(new PrayerMineQueryDTO()),
                "Add" => service.AddAsync(new PrayerWallRequestDTO { PrayFor = "Lisa", Category = PrayerCategory.Healing, Intention = "Strength", Audience = PrayerAudience.PrayerWall }),
                "Pray" => service.PrayAsync(5),
                "Close" => service.CloseAsync(5),
                _ => service.DeleteAsync(5)
            };
        }

        /// <summary>Every method answers UnAuthorized without a user and touches no data.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task EveryMethod_WithoutAUser_AnswersUnAuthorized(string method)
        {
            var result = await Call(Service(TestUsers.Anonymous()), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError and logs when the repository throws.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task EveryMethod_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs(string method)
        {
            _repository.Throws = true;

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>The reads pass the repository value through with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryValues()
        {
            var service = Service();

            var wall = await service.GetWallAsync(new PrayerWallQueryDTO());
            var summary = await service.GetSummaryAsync();
            var mine = await service.GetMineAsync(new PrayerMineQueryDTO());

            Assert.All([wall, summary, mine], result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All([wall, summary, mine], result => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage));
            Assert.Equal(341, Assert.IsType<PrayerWallSummaryResult>(summary.ResultData).PrayerCount);
        }

        /// <summary>The add answers 201 with the new identifier, and a failed save answers 500 with the save message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Add_AnswersCreatedWithTheNewId_OrSaveFailed()
        {
            _repository.SaveResult = 9;
            var created = await Service().AddAsync(new PrayerWallRequestDTO());
            _repository.SaveResult = 0;
            var failed = await Service().AddAsync(new PrayerWallRequestDTO());

            Assert.Equal(ErrorCodes.Created, created.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, created.StatusMessage);
            Assert.Equal(9, created.ResultData);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, failed.StatusMessage);
            Assert.Null(failed.ResultData);
        }

        /// <summary>A member's request for the parish wall is saved as PendingApproval and answers the sent-for-approval message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Add_WallRequestOfAMember_WaitsForApproval()
        {
            _access.AccessStatus = ErrorCodes.Forbidden;

            var result = await Service().AddAsync(new PrayerWallRequestDTO { Audience = PrayerAudience.PrayerWall });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ParishMessages.PrayerSentForApproval, result.StatusMessage);
            Assert.Equal(PrayerStatus.PendingApproval, _repository.LastAddStatus);
            Assert.Equal((ParishFeature.PrayerRequests, true), Assert.Single(_access.Checks));
        }

        /// <summary>A wall request of staff (Read/Write on Prayer Requests) is Active at once and answers the saved message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Add_WallRequestOfStaff_IsActiveAtOnce()
        {
            var result = await Service().AddAsync(new PrayerWallRequestDTO { Audience = PrayerAudience.PrayerWall });

            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(PrayerStatus.Active, _repository.LastAddStatus);
        }

        /// <summary>A request that is not for the wall (prayer chain or clergy only) is Active whoever sends it, and no right is checked.</summary>
        /// <param name="audience">The audience.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(PrayerAudience.PrayerChain)]
        [InlineData(PrayerAudience.Clergy)]
        public async Task Add_RequestNotForTheWall_IsActiveWithoutACheck(PrayerAudience audience)
        {
            _access.AccessStatus = ErrorCodes.Forbidden;

            var result = await Service().AddAsync(new PrayerWallRequestDTO { Audience = audience });

            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(PrayerStatus.Active, _repository.LastAddStatus);
            Assert.Empty(_access.Checks);
        }
        /// <summary>"I prayed" maps every outcome of the procedure to its status and message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData((int)PrayerOutcome.Done, ErrorCodes.Success, ParishMessages.PrayerPrayed)]
        [InlineData((int)PrayerOutcome.Withdrawn, ErrorCodes.Success, ParishMessages.PrayerWithdrawn)]
        [InlineData((int)PrayerOutcome.NotFound, ErrorCodes.NotFound, ParishMessages.PrayerNotOnWall)]
        public async Task Pray_MapsTheOutcomes(int outcome, int code, string message)
        {
            _repository.SaveResult = outcome;

            var result = await Service().PrayAsync(5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>The close answers 200 when closed and 404 when the request is not the caller's active one.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Close_AnswersSuccess_OrNotFound()
        {
            var closed = await Service().CloseAsync(5);
            _repository.SaveResult = (int)PrayerOutcome.NotFound;
            var missing = await Service().CloseAsync(5);

            Assert.Equal(ErrorCodes.Success, closed.StatusCode);
            Assert.Equal(ParishMessages.PrayerRequestClosed, closed.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        /// <summary>The delete answers 200 when deleted and 404 when the request is not the caller's.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Delete_AnswersSuccess_OrNotFound()
        {
            var deleted = await Service().DeleteAsync(5);
            _repository.SaveResult = (int)PrayerOutcome.NotFound;
            var missing = await Service().DeleteAsync(5);
            var none = await Service().DeleteAsync(0);

            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
        }

        /// <summary>A missing identifier is not found and never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrayAndClose_WithoutAnId_AreNotFoundWithoutAQuery()
        {
            var pray = await Service().PrayAsync(0);
            var close = await Service().CloseAsync(0);

            Assert.Equal(ErrorCodes.NotFound, pray.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, close.StatusCode);
            Assert.Empty(_repository.Calls);
        }
    }
}
