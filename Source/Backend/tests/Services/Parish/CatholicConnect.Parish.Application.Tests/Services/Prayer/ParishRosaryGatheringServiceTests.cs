namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="ParishRosaryGatheringService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws; the list passes through; the save maps
    /// add and change; the delete answers 200 or 404 and a missing identifier never reaches the repository.
    /// </summary>
    public class ParishRosaryGatheringServiceTests
    {
        private readonly FakeGatheringRepository _repository = new();
        private readonly RecordingLogger<ParishRosaryGatheringService> _logger = new();

        /// <summary>Every method of the service.</summary>
        public static TheoryData<string> Methods { get; } = ["Get", "Save", "Delete"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private ParishRosaryGatheringService Service(UserContextData? user = null)
        {
            return new ParishRosaryGatheringService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(ParishRosaryGatheringService service, string method)
        {
            return method switch
            {
                "Get" => service.GetParishRosaryGatheringsAsync(new ParishRosaryGatheringQueryDTO()),
                "Save" => service.SaveParishRosaryGatheringAsync(new ParishRosaryGatheringDTO { Id = 1 }),
                _ => service.DeleteParishRosaryGatheringAsync(1)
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
            Assert.Single(_logger.Entries);
        }

        /// <summary>The list returns the repository page, an add answers 201 and a change answers 200 or 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAndSave_MapTheOutcomes()
        {
            var page = await Service().GetParishRosaryGatheringsAsync(new ParishRosaryGatheringQueryDTO());
            _repository.Outcome = 12;
            var added = await Service().SaveParishRosaryGatheringAsync(new ParishRosaryGatheringDTO { Id = 0 });
            var changed = await Service().SaveParishRosaryGatheringAsync(new ParishRosaryGatheringDTO { Id = 3 });
            _repository.Outcome = 0;
            var gone = await Service().SaveParishRosaryGatheringAsync(new ParishRosaryGatheringDTO { Id = 3 });

            Assert.Equal(1, Assert.IsType<PagedResult<ParishRosaryGatheringListResult>>(page.ResultData).TotalCount);
            Assert.Equal(ErrorCodes.Created, added.StatusCode);
            Assert.Equal(12, added.ResultData);
            Assert.Equal(ErrorCodes.Success, changed.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.ParishRosaryGatheringNotFound, gone.StatusMessage);
        }

        /// <summary>A delete answers 200, or 404 when the row is gone; an identifier below 1 never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Delete_Answers200Or404_AndRefusesAMissingIdWithoutTheRepository()
        {
            var deleted = await Service().DeleteParishRosaryGatheringAsync(4);
            _repository.Outcome = 0;
            var gone = await Service().DeleteParishRosaryGatheringAsync(4);
            _repository.Calls.Clear();
            var none = await Service().DeleteParishRosaryGatheringAsync(0);

            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Empty(_repository.Calls);
        }
    }
}
