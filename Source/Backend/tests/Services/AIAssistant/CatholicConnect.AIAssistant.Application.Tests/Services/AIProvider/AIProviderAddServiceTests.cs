namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for the provider add of <see cref="AIProviderService"/> (owner decision 2026-12-08: staff add any OpenAI compatible provider): every outcome with its exact status code and message, the SSRF screen of the base URL
    /// in the service, that the kind is never taken from the request, and the exception path.
    /// </summary>
    public class AIProviderAddServiceTests
    {
        private readonly FakeAIProviderRepository _repository = new();
        private readonly CapturingLogger<AIProviderService> _logger = new();

        private AIProviderService Service(UserContextData? user = null)
        {
            return new AIProviderService(_repository, new AIProviderHostPolicy(Options.Create(new AIChatSetting())), user ?? TestUsers.SignedIn(), _logger);
        }

        private static AIProviderAddDTO Input(string baseUrl = "https://api.x.ai/v1")
        {
            return new AIProviderAddDTO { Name = "  xAI Grok  ", Code = " xai ", BaseUrl = baseUrl };
        }

        /// <summary>
        /// A valid provider answers 201 "Saved successfully." with the new id; the name, code and base URL are trimmed before they reach the repository.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIProviderAsync_Valid_ReturnsCreated()
        {
            var result = await Service().AddAIProviderAsync(Input());

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(5, result.ResultData);
            Assert.Equal(("xAI Grok", "xai", "https://api.x.ai/v1"), (_repository.AddedProvider!.Name, _repository.AddedProvider.Code, _repository.AddedProvider.BaseUrl));
        }

        /// <summary>
        /// A code that exists answers 409 with its message; a value the procedure refuses answers 400; neither returns an id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIProviderAsync_RefusedByTheProcedure_ReturnsConflictOrBadRequest()
        {
            _repository.ProviderAdded = new AIIdResult { Id = AIProviderAddOutcome.CodeExists };
            var exists = await Service().AddAIProviderAsync(Input());
            _repository.ProviderAdded = new AIIdResult { Id = AIProviderAddOutcome.Invalid };
            var invalid = await Service().AddAIProviderAsync(Input());

            Assert.Equal((ErrorCodes.Conflict, AIProviderMessages.CodeExists), (exists.StatusCode, exists.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, AIProviderMessages.ProviderNotAcceptable), (invalid.StatusCode, invalid.StatusMessage));
            Assert.Null(exists.ResultData);
            Assert.Null(invalid.ResultData);
        }

        /// <summary>
        /// The service screens the base URL again (defence in depth): http, credentials, a query, localhost, a private and a metadata address are refused with their messages before the repository is called.
        /// </summary>
        /// <param name="url">The base URL.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("http://api.x.ai/v1", AIProviderMessages.BaseUrlNotHttps)]
        [InlineData("https://u:p@api.x.ai/v1", AIProviderMessages.BaseUrlHasCredentials)]
        [InlineData("https://api.x.ai/v1?a=1", AIProviderMessages.BaseUrlHasQueryOrFragment)]
        [InlineData("https://localhost/v1", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("https://192.168.1.5/v1", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("https://169.254.169.254/v1", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("not a url", AIProviderMessages.BaseUrlNotAbsolute)]
        public async Task AddAIProviderAsync_UnsafeBaseUrl_IsRefusedBeforeTheRepository(string url, string message)
        {
            var result = await Service().AddAIProviderAsync(Input(url));

            Assert.Equal((ErrorCodes.BadRequest, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(_repository.AddedProvider);
        }

        /// <summary>
        /// No user answers 401, a repository failure answers 500 with the standard text and is logged; a null input throws.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIProviderAsync_NoUserFailureOrNull_AreHandled()
        {
            var anonymous = await Service(TestUsers.Anonymous()).AddAIProviderAsync(Input());
            _repository.Throws = true;
            var failed = await Service().AddAIProviderAsync(Input());

            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (anonymous.StatusCode, anonymous.StatusMessage));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
            Assert.NotEmpty(_logger.Entries);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAIProviderAsync(null!));
        }

        /// <summary>
        /// The input has only a name, a code and a base URL: no kind, no adapter flag, no active flag and no audit column can come from the request.
        /// </summary>
        [Fact]
        public void Input_HasNoKindOrFlags()
        {
            Assert.Equal(["BaseUrl", "Code", "Name"], typeof(AIProviderAddDTO).GetProperties().Select(property => property.Name).Order().ToList());
        }
    }
}