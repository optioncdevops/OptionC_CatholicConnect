namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAssistant
{
    /// <summary>
    /// Tests for <see cref="AIAssistantService"/>: the status answer for every reason code of the access procedure, the token with no diocese (no database call), the values taken from
    /// the user context, the language choice and the failure paths.
    /// </summary>
    public class AIAssistantServiceTests
    {
        private readonly FakeAIAssistantRepository _repository = new();
        private readonly CapturingLogger<AIAssistantService> _logger = new();

        private AIAssistantService Service(UserContextData? user = null)
        {
            return new AIAssistantService(_repository, user ?? PortalUser(), _logger);
        }

        private static UserContextData PortalUser(int dioceseId = 2, int parishId = 11)
        {
            return new UserContextData { UserId = 111, DioceseId = dioceseId, ParishId = parishId, Portal = parishId > 0 ? AIChatLimits.ParishPortal : AIChatLimits.DiocesePortal };
        }

        private static AIAssistantStatusResult StatusOf(ResultArgs result)
        {
            return Assert.IsType<AIAssistantStatusResult>(result.ResultData);
        }

        /// <summary>
        /// Ok and LimitReached show the assistant (the limit message comes later in the chat); every other reason hides it with empty texts.
        /// </summary>
        /// <param name="reason">The reason code of the procedure.</param>
        /// <param name="expectedAvailable">Whether the icon is shown.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(0, true)]
        [InlineData(1, false)]
        [InlineData(2, false)]
        [InlineData(3, false)]
        [InlineData(4, false)]
        [InlineData(5, false)]
        [InlineData(6, true)]
        [InlineData(7, false)]
        [InlineData(8, false)]
        [InlineData(99, false)]
        public async Task GetAIAssistantStatusAsync_ReasonCode_MapsToAvailability(int reason, bool expectedAvailable)
        {
            _repository.Resolved = new AIAssistantResult { ReasonCode = reason, AssistantName = "Sophia", Greeting = "Hello", DefaultLanguage = "es", UserLanguage = null };

            var result = await Service().GetAIAssistantStatusAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var status = StatusOf(result);
            Assert.Equal(expectedAvailable, status.IsAvailable);
            Assert.Equal(expectedAvailable ? "Sophia" : string.Empty, status.AssistantName);
            Assert.Equal(expectedAvailable ? "Hello" : string.Empty, status.Greeting);
            Assert.Equal(expectedAvailable ? "es" : string.Empty, status.Language);
        }

        /// <summary>
        /// The diocese, parish and user passed to the database are the claims of the verified token.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAssistantStatusAsync_PortalUser_ResolvesWithTheTokenValues()
        {
            _repository.Resolved = new AIAssistantResult { ReasonCode = 0 };

            await Service(PortalUser(dioceseId: 2, parishId: 11)).GetAIAssistantStatusAsync();

            Assert.Equal(2, _repository.Received!.DioceseId);
            Assert.Equal(11, _repository.Received.ParishId);
            Assert.Equal(111, _repository.Received.UserId);
        }

        /// <summary>
        /// A diocese-level user (no parish in the token) is resolved with no parish.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAssistantStatusAsync_DioceseUser_ResolvesWithNoParish()
        {
            _repository.Resolved = new AIAssistantResult { ReasonCode = 0 };

            await Service(PortalUser(dioceseId: 2, parishId: 0)).GetAIAssistantStatusAsync();

            Assert.Null(_repository.Received!.ParishId);
        }

        /// <summary>
        /// A token with no diocese (an Acutis staff token) is not available and the database is not called.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAssistantStatusAsync_DioceseZeroToken_IsNotAvailableWithoutCallingTheDatabase()
        {
            var result = await Service(PortalUser(dioceseId: 0, parishId: 0)).GetAIAssistantStatusAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var status = StatusOf(result);
            Assert.False(status.IsAvailable);
            Assert.Equal(string.Empty, status.AssistantName);
            Assert.Equal(string.Empty, status.Greeting);
            Assert.Equal(string.Empty, status.Language);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A request without a user is refused before any data is read.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAssistantStatusAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetAIAssistantStatusAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// When the procedure returns no row the assistant is not available.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAssistantStatusAsync_NoRow_IsNotAvailable()
        {
            _repository.Resolved = null;

            var result = await Service().GetAIAssistantStatusAsync();

            Assert.False(StatusOf(result).IsAvailable);
        }

        /// <summary>
        /// The language is the user's own, else the account default, and en when it is automatic or unknown.
        /// </summary>
        /// <param name="userLanguage">The language of the user.</param>
        /// <param name="defaultLanguage">The default language of the account.</param>
        /// <param name="expected">The language of the answer.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("es", "en", "es")]
        [InlineData(null, "es", "es")]
        [InlineData("", "es", "es")]
        [InlineData(null, "auto", "en")]
        [InlineData(null, "en", "en")]
        [InlineData(null, null, "en")]
        [InlineData("en", "es", "en")]
        public async Task GetAIAssistantStatusAsync_Language_UserThenAccountThenEnglish(string? userLanguage, string? defaultLanguage, string expected)
        {
            _repository.Resolved = new AIAssistantResult { ReasonCode = 0, UserLanguage = userLanguage, DefaultLanguage = defaultLanguage };

            var result = await Service().GetAIAssistantStatusAsync();

            Assert.Equal(expected, StatusOf(result).Language);
        }

        /// <summary>
        /// A missing assistant name or greeting is an empty text, never null.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAssistantStatusAsync_NoNameOrGreeting_GivesEmptyTexts()
        {
            _repository.Resolved = new AIAssistantResult { ReasonCode = 0, AssistantName = null, Greeting = null, DefaultLanguage = "en" };

            var status = StatusOf(await Service().GetAIAssistantStatusAsync());

            Assert.True(status.IsAvailable);
            Assert.Equal(string.Empty, status.AssistantName);
            Assert.Equal(string.Empty, status.Greeting);
        }

        /// <summary>
        /// The answer carries exactly four values: nothing about the reason, key, provider, model, budget or account.
        /// </summary>
        [Fact]
        public void StatusResult_HoldsOnlyTheFourPublicValues()
        {
            string[] names = [.. typeof(AIAssistantStatusResult).GetProperties().Select(property => property.Name)];

            string[] expected = ["AssistantName", "Greeting", "IsAvailable", "Language"];
            Assert.Equal(expected, names.Order());
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and no exception text, and is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAssistantStatusAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAIAssistantStatusAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.DoesNotContain("fake failure", result.StatusMessage, StringComparison.Ordinal);
            Assert.Single(_logger.Entries);
        }
    }
}
