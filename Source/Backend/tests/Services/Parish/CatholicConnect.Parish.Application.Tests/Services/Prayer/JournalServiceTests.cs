namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="JournalService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws; the list passes through; the add
    /// answers 201 with the new identifier or a save failure; the delete answers 200 or 404 and a missing identifier never reaches the repository.
    /// </summary>
    public class JournalServiceTests
    {
        private readonly FakePrayerDayRepository _repository = new();
        private readonly RecordingLogger<JournalService> _logger = new();

        /// <summary>Every method of the service.</summary>
        public static TheoryData<string> Methods { get; } = ["Get", "Add", "Delete"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private JournalService Service(UserContextData? user = null)
        {
            return new JournalService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(JournalService service, string method)
        {
            return method switch
            {
                "Get" => service.GetEntriesAsync(new JournalQueryDTO()),
                "Add" => service.AddAsync(new JournalEntryDTO { Entry = "Grateful" }),
                _ => service.DeleteAsync(1)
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
            var result = await Service().GetEntriesAsync(new JournalQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal("Grateful", Assert.Single(Assert.IsType<PagedResult<JournalEntryResult>>(result.ResultData).Items).Entry);
        }

        /// <summary>The add answers 201 with the new identifier, and an empty save answers 500 with the save message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Add_AnswersCreatedWithTheNewId_OrSaveFailed()
        {
            _repository.Outcome = 9;
            var created = await Service().AddAsync(new JournalEntryDTO { Entry = "Grateful" });
            _repository.Outcome = 0;
            var failed = await Service().AddAsync(new JournalEntryDTO { Entry = "Grateful" });

            Assert.Equal(ErrorCodes.Created, created.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, created.StatusMessage);
            Assert.Equal(9, created.ResultData);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, failed.StatusMessage);
            Assert.Null(failed.ResultData);
        }

        /// <summary>The delete answers 200 when deleted, 404 when it is not the caller's entry, and a missing identifier never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Delete_AnswersSuccess_OrNotFound_AndGuardsTheId()
        {
            var deleted = await Service().DeleteAsync(1);
            _repository.Outcome = 0;
            var missing = await Service().DeleteAsync(1);
            var none = await Service().DeleteAsync(0);

            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ParishMessages.JournalEntryNotFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal([nameof(IJournalRepository.DeleteAsync), nameof(IJournalRepository.DeleteAsync)], _repository.Calls);
        }
    }
}
