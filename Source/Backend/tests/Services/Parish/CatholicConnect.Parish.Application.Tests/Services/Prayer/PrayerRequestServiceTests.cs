namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="PrayerRequestService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws;
    /// the reads pass through and the get by id answers NotFound; the changes answer 200 or 404 with the standard messages; the chain add maps 201, 409 and 422;
    /// a missing identifier never reaches the repository.
    /// </summary>
    public class PrayerRequestServiceTests
    {
        private readonly FakePrayerRequestRepository _repository = new();
        private readonly RecordingLogger<PrayerRequestService> _logger = new();

        /// <summary>Every method of the service, called with a valid argument.</summary>
        public static TheoryData<string> Methods { get; } = ["GetList", "GetById", "GetChain", "AddChain", "SetStatus", "SetMassIntention", "Delete", "RemoveChain"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private PrayerRequestService Service(UserContextData? user = null)
        {
            return new PrayerRequestService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(PrayerRequestService service, string method)
        {
            return method switch
            {
                "GetList" => service.GetListAsync(new PrayerRequestQueryDTO()),
                "GetById" => service.GetByIdAsync(3),
                "GetChain" => service.GetChainAsync(new PrayerChainQueryDTO()),
                "AddChain" => service.AddChainMemberAsync(new PrayerChainMemberDTO { MemberId = 5 }),
                "SetStatus" => service.SetStatusAsync(new PrayerRequestStatusDTO { Id = 3, Status = PrayerStatus.Hidden }),
                "SetMassIntention" => service.SetMassIntentionAsync(new PrayerRequestMassIntentionDTO { Id = 3, IncludedInMassIntentions = true }),
                "Delete" => service.DeleteAsync(3),
                _ => service.RemoveChainMemberAsync(4)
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

        /// <summary>The reads pass the repository value through; the get by id answers NotFound for no row or no id.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryValues_AndGetByIdAnswersNotFound()
        {
            var list = await Service().GetListAsync(new PrayerRequestQueryDTO());
            var chain = await Service().GetChainAsync(new PrayerChainQueryDTO());
            var row = await Service().GetByIdAsync(3);
            _repository.Row = null;
            var missing = await Service().GetByIdAsync(3);
            _repository.Calls.Clear();
            var noId = await Service().GetByIdAsync(0);

            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, chain.StatusMessage);
            Assert.Equal("Karen Miller", Assert.IsType<PrayerWallRequestResult>(row.ResultData).RequesterName);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, noId.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The status, Mass intention, delete and remove changes answer 200 when done and 404 when no such row.</summary>
        /// <param name="method">The method.</param>
        /// <param name="message">The expected success message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("SetStatus", "Updated successfully.")]
        [InlineData("SetMassIntention", "Updated successfully.")]
        [InlineData("Delete", "Deleted successfully.")]
        [InlineData("RemoveChain", "Deleted successfully.")]
        public async Task Changes_AnswerSuccess_OrNotFound(string method, string message)
        {
            var done = await Call(Service(), method);
            _repository.SaveResult = (int)PrayerOutcome.NotFound;
            var missing = await Call(Service(), method);

            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal(message, done.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        /// <summary>The chain add maps every outcome of the procedure to its status and message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(8, ErrorCodes.Created, "Saved successfully.")]
        [InlineData((int)PrayerOutcome.Conflict, ErrorCodes.Conflict, ParishMessages.PrayerChainMemberExists)]
        [InlineData((int)PrayerOutcome.NotAMember, ErrorCodes.UnprocessableEntity, ParishMessages.PrayerChainNotAMember)]
        [InlineData((int)PrayerOutcome.NotFound, ErrorCodes.InternalServerError, "Failed to save record.")]
        public async Task AddChainMember_MapsTheOutcomes(int outcome, int code, string message)
        {
            _repository.SaveResult = outcome;

            var result = await Service().AddChainMemberAsync(new PrayerChainMemberDTO { MemberId = 5 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome > 0 ? outcome : null, result.ResultData);
        }

        /// <summary>A missing identifier is not found and never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteAndRemove_WithoutAnId_AreNotFoundWithoutAQuery()
        {
            var delete = await Service().DeleteAsync(0);
            var remove = await Service().RemoveChainMemberAsync(0);

            Assert.Equal(ErrorCodes.NotFound, delete.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, remove.StatusCode);
            Assert.Empty(_repository.Calls);
        }
    }
}
