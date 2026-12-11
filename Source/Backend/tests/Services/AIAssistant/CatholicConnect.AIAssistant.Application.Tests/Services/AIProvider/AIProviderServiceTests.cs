namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for <see cref="AIProviderService"/>: the reads, the exact status code and message of every add and update outcome, and above all the base URL rule of the provider kind (SSRF defence):
    /// a public provider needs https and a public address, an OpenAI compatible provider needs a URL and may be local, and the kind comes from the database, not from the request.
    /// </summary>
    public class AIProviderServiceTests
    {
        private readonly FakeAIProviderRepository _repository = new();
        private readonly CapturingLogger<AIProviderService> _logger = new();

        private AIProviderService Service(UserContextData? user = null, AIChatSetting? setting = null)
        {
            return new AIProviderService(_repository, new AIProviderHostPolicy(Options.Create(setting ?? new AIChatSetting())), user ?? TestUsers.SignedIn(), _logger);
        }

        private static AIProviderUpdateDTO Update(string? baseUrl)
        {
            return new AIProviderUpdateDTO { Id = 1, Name = "  Provider name  ", BaseUrl = baseUrl, IsActive = true };
        }

        /// <summary>
        /// Each list read answers Success with its list.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reads_ReturnSuccessWithTheLists()
        {
            var service = Service();

            var providers = await service.GetAIProviderCatalogListAsync();
            var models = await service.GetAIModelListAsync(new AIModelQueryDTO());
            var weights = await service.GetAITokenWeightListAsync();

            ResultArgs[] answers = [providers, models, weights];
            Assert.All(answers, answer => Assert.Equal(ErrorCodes.Success, answer.StatusCode));
            Assert.All(answers, answer => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, answer.StatusMessage));
        }

        /// <summary>
        /// Every read and write refuses a request without a user before it touches the repository.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AnyAction_NoUser_ReturnsUnAuthorizedWithoutCallingTheRepository()
        {
            var service = Service(TestUsers.Anonymous());

            var answers = new[]
            {
                await service.GetAIProviderCatalogListAsync(),
                await service.GetAIModelListAsync(new AIModelQueryDTO()),
                await service.GetAITokenWeightListAsync(),
                await service.SaveAIModelAsync(new AIModelDTO()),
                await service.UpdateAIProviderAsync(Update("https://api.example.com")),
                await service.UpdateAIModelAsync(new AIModelUpdateDTO()),
                await service.UpdateAITokenWeightAsync(new AITokenWeightDTO())
            };

            Assert.All(answers, answer => Assert.Equal(ErrorCodes.UnAuthorized, answer.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message on every action.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AnyAction_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            var answers = new[]
            {
                await service.GetAIProviderCatalogListAsync(),
                await service.GetAIModelListAsync(new AIModelQueryDTO()),
                await service.GetAITokenWeightListAsync(),
                await service.SaveAIModelAsync(new AIModelDTO()),
                await service.UpdateAIProviderAsync(Update("https://api.example.com")),
                await service.UpdateAIModelAsync(new AIModelUpdateDTO()),
                await service.UpdateAITokenWeightAsync(new AITokenWeightDTO())
            };

            Assert.All(answers, answer => Assert.Equal(ErrorCodes.InternalServerError, answer.StatusCode));
            Assert.All(answers, answer => Assert.Equal(ErrorMessages.InternalServerError, answer.StatusMessage));
            Assert.Equal(answers.Length, _logger.Entries.Count);
        }

        /// <summary>
        /// A public provider with a public https base URL is updated; the name is trimmed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIProviderAsync_PublicProviderWithPublicHttpsUrl_Succeeds()
        {
            var result = await Service().UpdateAIProviderAsync(Update("https://api.anthropic.com"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Provider name", _repository.ProviderInput!.Name);
        }

        /// <summary>
        /// A public provider with no base URL uses its own public endpoint: the update succeeds and the URL stays null.
        /// </summary>
        /// <param name="baseUrl">An empty URL.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task UpdateAIProviderAsync_PublicProviderWithoutUrl_SucceedsWithANullUrl(string? baseUrl)
        {
            var result = await Service().UpdateAIProviderAsync(Update(baseUrl));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(_repository.ProviderInput!.BaseUrl);
        }

        /// <summary>
        /// A public provider refuses every local, private, plain http or never-allowed base URL with 400 and the matching message, and nothing is saved.
        /// </summary>
        /// <param name="baseUrl">The base URL.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("http://api.example.com", AIProviderMessages.BaseUrlNotHttps)]
        [InlineData("https://localhost", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("https://127.0.0.1", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("https://10.0.0.5", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("https://192.168.1.7", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("https://172.16.0.1", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("https://[::1]", AIProviderMessages.BaseUrlNotPublic)]
        [InlineData("https://169.254.169.254", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("https://user:pass@api.example.com", AIProviderMessages.BaseUrlHasCredentials)]
        [InlineData("ftp://api.example.com", AIProviderMessages.BaseUrlUnsupportedScheme)]
        [InlineData("not a url", AIProviderMessages.BaseUrlNotAbsolute)]
        public async Task UpdateAIProviderAsync_PublicProviderWithUnsafeUrl_ReturnsBadRequest(string baseUrl, string message)
        {
            var result = await Service().UpdateAIProviderAsync(Update(baseUrl));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(_repository.ProviderInput);
        }

        /// <summary>
        /// An OpenAI compatible provider may use a local or private address over http, because it is a model server on a local network.
        /// </summary>
        /// <param name="baseUrl">The base URL.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("http://localhost:11434")]
        [InlineData("http://192.168.1.50:8000/v1")]
        [InlineData("https://10.1.2.3")]
        [InlineData("https://models.example.com")]
        public async Task UpdateAIProviderAsync_LocalKindWithLocalUrl_Succeeds(string baseUrl)
        {
            _repository.Provider = new AIProviderBaseResult { Id = 1, Code = "local", Name = "Local", Kind = AIProviderKind.OpenAICompatible };

            var result = await Service().UpdateAIProviderAsync(Update(baseUrl));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(baseUrl, _repository.ProviderInput!.BaseUrl);
        }

        /// <summary>
        /// An OpenAI compatible provider still refuses the addresses that are never allowed (link-local, the cloud metadata address) and a missing URL.
        /// </summary>
        /// <param name="baseUrl">The base URL.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("http://169.254.169.254/latest", AIProviderMessages.BaseUrlForbidden)]
        [InlineData("http://0.0.0.0", AIProviderMessages.BaseUrlForbidden)]
        [InlineData(null, AIProviderMessages.BaseUrlRequired)]
        [InlineData("  ", AIProviderMessages.BaseUrlRequired)]
        public async Task UpdateAIProviderAsync_LocalKindWithForbiddenOrMissingUrl_ReturnsBadRequest(string? baseUrl, string message)
        {
            _repository.Provider = new AIProviderBaseResult { Id = 1, Code = "local", Name = "Local", Kind = AIProviderKind.OpenAICompatible };

            var result = await Service().UpdateAIProviderAsync(Update(baseUrl));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(_repository.ProviderInput);
        }

        /// <summary>
        /// A public provider is pinned to its official host: any other public https host answers 400 with the host message (sentence case, English), nothing is saved and the refusal is logged without the URL.
        /// </summary>
        /// <param name="baseUrl">A public https URL on another host.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("https://api.example.com")]
        [InlineData("https://evil.example.org/v1")]
        [InlineData("https://api.anthropic.com.evil.example.org")]
        [InlineData("https://93.184.216.34")]
        public async Task UpdateAIProviderAsync_PublicProviderWithAnotherHost_ReturnsBadRequestAndSavesNothing(string baseUrl)
        {
            var result = await Service().UpdateAIProviderAsync(Update(baseUrl));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(AIProviderMessages.BaseUrlHostNotAllowed, result.StatusMessage);
            Assert.Null(_repository.ProviderInput);
            Assert.All(_logger.Entries, entry => Assert.DoesNotContain(baseUrl, entry, StringComparison.Ordinal));
        }

        /// <summary>
        /// The official host (also with a path and another case) and a host the settings add for the kind are accepted; the setting of another kind does not widen this one.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIProviderAsync_OfficialOrConfiguredHost_Succeeds()
        {
            var official = await Service().UpdateAIProviderAsync(Update("https://API.Anthropic.com/v1"));
            var setting = new AIChatSetting { AllowedProviderHosts = new() { ["Anthropic"] = ["proxy.example.org"], ["OpenAI"] = ["other.example.org"] } };
            var configured = await Service(setting: setting).UpdateAIProviderAsync(Update("https://proxy.example.org/anthropic"));
            var otherKind = await Service(setting: setting).UpdateAIProviderAsync(Update("https://other.example.org"));

            Assert.Equal(ErrorCodes.Success, official.StatusCode);
            Assert.Equal(ErrorCodes.Success, configured.StatusCode);
            Assert.Equal(ErrorCodes.BadRequest, otherKind.StatusCode);
            Assert.Equal(AIProviderMessages.BaseUrlHostNotAllowed, otherKind.StatusMessage);
        }

        /// <summary>
        /// The pin follows the kind read from the database: an OpenAI provider is pinned to its own host, and an OpenAI compatible provider is not pinned.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIProviderAsync_PinFollowsTheKindOfTheDatabase()
        {
            _repository.Provider = new AIProviderBaseResult { Id = 1, Code = "openai", Name = "OpenAI", Kind = AIProviderKind.OpenAI };
            var ownHost = await Service().UpdateAIProviderAsync(Update("https://api.openai.com/v1"));
            var anthropicHost = await Service().UpdateAIProviderAsync(Update("https://api.anthropic.com"));
            _repository.Provider = new AIProviderBaseResult { Id = 1, Code = "local", Name = "Local", Kind = AIProviderKind.OpenAICompatible };
            var compatible = await Service().UpdateAIProviderAsync(Update("https://models.example.com"));

            Assert.Equal(ErrorCodes.Success, ownHost.StatusCode);
            Assert.Equal(ErrorCodes.BadRequest, anthropicHost.StatusCode);
            Assert.Equal(ErrorCodes.Success, compatible.StatusCode);
        }

        /// <summary>
        /// A provider that does not exist answers NotFound, both when the read finds nothing and when no row changed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIProviderAsync_UnknownProvider_ReturnsNotFound()
        {
            _repository.Provider = null;
            var missing = await Service().UpdateAIProviderAsync(Update("https://api.anthropic.com"));
            _repository.Provider = new AIProviderBaseResult { Id = 1, Kind = AIProviderKind.Anthropic };
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = 0 };
            var raced = await Service().UpdateAIProviderAsync(Update("https://api.anthropic.com"));

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(AIProviderMessages.ProviderNotFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, raced.StatusCode);
        }

        /// <summary>
        /// A model add maps the procedure outcome: created, provider not found (-1) and duplicate code (-2).
        /// </summary>
        /// <param name="id">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(12, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(AIOutcome.ParentNotFound, ErrorCodes.NotFound, AIProviderMessages.ProviderNotFound)]
        [InlineData(AIOutcome.Conflict, ErrorCodes.Conflict, AIProviderMessages.ModelCodeExists)]
        public async Task SaveAIModelAsync_MapsTheOutcome(int id, int code, string message)
        {
            _repository.Added = new AIIdResult { Id = id };

            var result = await Service().SaveAIModelAsync(new AIModelDTO { ProviderId = 1, ModelCode = "model-x", DisplayName = "  Model X  " });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(id > 0 ? id : null, result.ResultData);
            Assert.Equal("Model X", _repository.ModelInput!.DisplayName);
        }

        /// <summary>
        /// A model update answers Success when a row changed and NotFound when none did.
        /// </summary>
        /// <param name="rows">The rows the procedure changed.</param>
        /// <param name="code">The expected status code.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(1, ErrorCodes.Success)]
        [InlineData(0, ErrorCodes.NotFound)]
        public async Task UpdateAIModelAsync_MapsTheRowCount(int rows, int code)
        {
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = rows };

            var result = await Service().UpdateAIModelAsync(new AIModelUpdateDTO { Id = 4, DisplayName = "Model" });

            Assert.Equal(code, result.StatusCode);
        }

        /// <summary>
        /// A token weight save answers Success with the row id, and NotFound for an unknown model (-1).
        /// </summary>
        /// <param name="id">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(2, ErrorCodes.Success)]
        [InlineData(AIOutcome.ParentNotFound, ErrorCodes.NotFound)]
        public async Task UpdateAITokenWeightAsync_MapsTheOutcome(int id, int code)
        {
            _repository.Added = new AIIdResult { Id = id };

            var result = await Service().UpdateAITokenWeightAsync(new AITokenWeightDTO { ModelId = 4 });

            Assert.Equal(code, result.StatusCode);
        }
    }
}
