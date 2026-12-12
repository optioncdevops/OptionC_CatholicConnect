namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="AdorationService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws; the day passes through; the sign-up
    /// maps its three outcomes; the cancel answers 200 or 404 and a missing identifier never reaches the repository.
    /// </summary>
    public class AdorationServiceTests
    {
        private readonly FakeLivestreamRepository _repository = new();
        private readonly RecordingLogger<AdorationService> _logger = new();

        /// <summary>Every method of the service.</summary>
        public static TheoryData<string> Methods { get; } = ["Get", "SignUp", "Cancel"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private AdorationService Service(UserContextData? user = null)
        {
            return new AdorationService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(AdorationService service, string method)
        {
            return method switch
            {
                "Get" => service.GetAdorationAsync(new AdorationQueryDTO()),
                "SignUp" => service.SignUpAsync(new AdorationDTO { Id = 1 }),
                _ => service.CancelAsync(1)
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

        /// <summary>The day returns the repository result with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_ReturnsTheDay()
        {
            var result = await Service().GetAdorationAsync(new AdorationQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(3, Assert.Single(Assert.IsType<AdorationResult>(result.ResultData).Hours).Adorers);
        }

        /// <summary>The sign-up maps signed up, already signed up and not found.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData((int)AdorationOutcome.SignedUp, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData((int)AdorationOutcome.AlreadySignedUp, ErrorCodes.Conflict, ParishMessages.AdorationAlreadySignedUp)]
        [InlineData((int)AdorationOutcome.NotFound, ErrorCodes.NotFound, ParishMessages.AdorationHourNotFound)]
        public async Task SignUp_MapsTheOutcomes(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SignUpAsync(new AdorationDTO { Id = 1 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>The cancel answers 200 when cancelled, 404 when the caller was not signed up, and a missing identifier never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Cancel_AnswersSuccess_OrNotFound_AndGuardsTheId()
        {
            var cancelled = await Service().CancelAsync(1);
            _repository.Outcome = 0;
            var missing = await Service().CancelAsync(1);
            var none = await Service().CancelAsync(0);

            Assert.Equal(ErrorCodes.Success, cancelled.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, cancelled.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ParishMessages.AdorationNotSignedUp, missing.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal([nameof(IAdorationRepository.CancelAsync), nameof(IAdorationRepository.CancelAsync)], _repository.Calls);
        }
    }
}
