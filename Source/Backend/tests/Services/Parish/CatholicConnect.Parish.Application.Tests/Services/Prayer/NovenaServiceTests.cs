namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="NovenaService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws; the list passes
    /// through; the join, the day check, the update and the leave map every outcome of the procedure to a status and a catalog message.
    /// </summary>
    public class NovenaServiceTests
    {
        private readonly FakeNovenaRepository _repository = new();
        private readonly RecordingLogger<NovenaService> _logger = new();

        /// <summary>Every method of the service, called with a valid argument.</summary>
        public static TheoryData<string> Methods { get; } = ["Get", "Join", "Check", "Update", "Leave"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private NovenaService Service(UserContextData? user = null)
        {
            return new NovenaService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(NovenaService service, string method)
        {
            return method switch
            {
                "Get" => service.GetNovenasAsync(new NovenaQueryDTO()),
                "Join" => service.JoinAsync(new NovenaJoinDTO { Id = 1 }),
                "Check" => service.CheckDayAsync(new NovenaDayDTO { Id = 1, DayNo = 1 }),
                "Update" => service.UpdateJoinAsync(new NovenaJoinDTO { Id = 1 }),
                _ => service.LeaveAsync(1)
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

        /// <summary>The list returns the repository page with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_ReturnsThePage()
        {
            var result = await Service().GetNovenasAsync(new NovenaQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal([1, 2], Assert.Single(Assert.IsType<PagedResult<NovenaResult>>(result.ResultData).Items).CheckedDays);
        }

        /// <summary>The join maps its outcomes: joined 201, already joined 409, otherwise 404.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData((int)NovenaOutcome.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData((int)NovenaOutcome.Blocked, ErrorCodes.Conflict, ParishMessages.NovenaAlreadyJoined)]
        [InlineData((int)NovenaOutcome.NotFound, ErrorCodes.NotFound, ParishMessages.NovenaNotAvailable)]
        public async Task Join_MapsTheOutcomes(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().JoinAsync(new NovenaJoinDTO { Id = 1 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>The day check maps its outcomes: checked and unchecked 200, not joined and not yet 422, outside the novena 404.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData((int)NovenaOutcome.Done, ErrorCodes.Success, ParishMessages.NovenaDayChecked)]
        [InlineData((int)NovenaOutcome.Unchecked, ErrorCodes.Success, ParishMessages.NovenaDayUnchecked)]
        [InlineData((int)NovenaOutcome.Blocked, ErrorCodes.UnprocessableEntity, ParishMessages.NovenaNotJoined)]
        [InlineData((int)NovenaOutcome.DayNotYet, ErrorCodes.UnprocessableEntity, ParishMessages.NovenaDayNotYet)]
        [InlineData((int)NovenaOutcome.NotFound, ErrorCodes.NotFound, ParishMessages.NovenaDayNotInNovena)]
        public async Task CheckDay_MapsTheOutcomes(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().CheckDayAsync(new NovenaDayDTO { Id = 1, DayNo = 1 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>The update answers 200 when changed and 404 when the caller has not joined.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Update_AnswersSuccess_OrNotFound()
        {
            var changed = await Service().UpdateJoinAsync(new NovenaJoinDTO { Id = 1 });
            _repository.Outcome = (int)NovenaOutcome.NotFound;
            var missing = await Service().UpdateJoinAsync(new NovenaJoinDTO { Id = 1 });

            Assert.Equal(ErrorCodes.Success, changed.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, changed.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ParishMessages.NovenaNotAvailable, missing.StatusMessage);
        }

        /// <summary>The leave answers 200 or 404, and a missing identifier never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Leave_AnswersSuccess_OrNotFound_AndGuardsTheId()
        {
            var left = await Service().LeaveAsync(1);
            var none = await Service().LeaveAsync(0);

            Assert.Equal(ErrorCodes.Success, left.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, left.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal([nameof(INovenaRepository.LeaveAsync)], _repository.Calls);
        }
    }
}
