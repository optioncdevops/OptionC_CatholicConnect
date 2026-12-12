namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for <see cref="GeminiAdapter"/> (provider kind 3) against a stub HTTP handler (no network, no real key): the request it builds (the model in the path, the key only in the x-goog-api-key header, never in
    /// the URL, the system instruction, the contents and the generation config), the answer it reads (the joined parts and the token counts with the cached and the thinking tokens), a blocked answer, the error
    /// mapping including the wrong key answered with HTTP 400 INVALID_ARGUMENT, the outbound address guard, the host pin and that neither the key nor any chat text is logged.
    /// </summary>
    public sealed class GeminiAdapterTests: IDisposable
    {
        private const string PlainKey = "AIzaSyTEST-0123456789abcdefghijklmn";
        private const string QuestionText = "secret parish question text 4711";
        private const string OkBody = "{\"candidates\":[{\"content\":{\"role\":\"model\",\"parts\":[{\"text\":\"Hello \"},{\"text\":\"there\"}]},\"finishReason\":\"STOP\"}],\"usageMetadata\":{\"promptTokenCount\":520,\"cachedContentTokenCount\":400,\"candidatesTokenCount\":30,\"thoughtsTokenCount\":70,\"totalTokenCount\":620}}";

        private readonly StubHttpMessageHandler _handler = new() { Body = OkBody };
        private readonly FakeHostResolver _resolver = new();
        private readonly CapturingLogger<GeminiAdapter> _logger = new();

        /// <summary>
        /// Disposes the stub HTTP handler.
        /// </summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        private GeminiAdapter Adapter(AIChatSetting? setting = null)
        {
            var effective = setting ?? new AIChatSetting();
            return new GeminiAdapter(new StubHttpClientFactory(_handler), _resolver, new AIProviderHostPolicy(Options.Create(effective)), Options.Create(effective), _logger);
        }

        private static AIAdapterRequest Request(string? baseUrl = null, string model = "gemini-2.5-flash")
        {
            return new AIAdapterRequest
            {
                ApiKey = PlainKey,
                BaseUrl = baseUrl,
                ModelCode = model,
                MaxOutputTokens = 256,
                SystemBlocks = [new AIPromptBlock { Text = "base rules" }, new AIPromptBlock { Text = "   " }, new AIPromptBlock { Text = "account block", CacheBreakpoint = true }],
                Turns =
                [
                    new AIChatTurn { Role = AIChatLimits.UserRole, Text = "first question" },
                    new AIChatTurn { Role = AIChatLimits.AssistantRole, Text = "first answer" },
                    new AIChatTurn { Role = AIChatLimits.UserRole, Text = QuestionText }
                ]
            };
        }

        /// <summary>
        /// The adapter serves provider kind 3.
        /// </summary>
        [Fact]
        public void Kind_IsGemini()
        {
            Assert.Equal(AIProviderKind.Gemini, Adapter().Kind);
        }

        /// <summary>
        /// A successful call returns the joined text and the normalized counts: the cached tokens leave the input and become the cache read, the output is the candidates plus the thinking tokens, and no cache write is reported.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_Success_ReturnsTextAndTokenCounts()
        {
            var response = await Adapter().SendAsync(Request());

            Assert.True(response.Succeeded);
            Assert.Equal(AIAdapterError.None, response.Error);
            Assert.Equal("Hello there", response.Text);
            Assert.Equal(120, response.InputTokens);
            Assert.Equal(400, response.CacheReadTokens);
            Assert.Equal(100, response.OutputTokens);
            Assert.Equal(0, response.CacheWriteTokens);
            Assert.True(response.LatencyMs >= 0);
        }

        /// <summary>
        /// A body with no usage metadata gives zero counts and a body with no cached or thinking tokens counts the whole prompt as input and only the candidates as output.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_PartialUsage_CountsWhatIsThere()
        {
            _handler.Body = "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"ok\"}]}}]}";
            var none = await Adapter().SendAsync(Request());
            _handler.Body = "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"ok\"}]}}],\"usageMetadata\":{\"promptTokenCount\":50,\"candidatesTokenCount\":9}}";
            var plain = await Adapter().SendAsync(Request());

            Assert.True(none.Succeeded);
            Assert.Equal(0, none.InputTokens + none.OutputTokens + none.CacheReadTokens);
            Assert.Equal(50, plain.InputTokens);
            Assert.Equal(9, plain.OutputTokens);
            Assert.Equal(0, plain.CacheReadTokens);
        }

        /// <summary>
        /// The request goes to the generateContent endpoint of the model, the key is ONLY in the x-goog-api-key header (not in the URL, the query or the body), the system blocks are joined in order into the system
        /// instruction, the turns are the contents with the roles user and model, and the limit is maxOutputTokens.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_Success_BuildsTheGenerateContentRequest()
        {
            await Adapter().SendAsync(Request());

            var sent = Assert.Single(_handler.Requests);
            Assert.Equal(HttpMethod.Post, sent.Method);
            Assert.Equal("https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent", sent.RequestUri!.ToString());
            Assert.Equal(string.Empty, sent.RequestUri.Query);
            Assert.DoesNotContain(PlainKey, sent.RequestUri.ToString(), StringComparison.Ordinal);
            Assert.Equal(PlainKey, sent.Headers.GetValues("x-goog-api-key").Single());
            Assert.Null(sent.Headers.Authorization);
            Assert.Equal("application/json", sent.Content!.Headers.ContentType!.MediaType);
            Assert.DoesNotContain(PlainKey, _handler.RequestBodies[0], StringComparison.Ordinal);
            using var body = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            var root = body.RootElement;
            Assert.Equal("base rules\n\naccount block", root.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
            var contents = root.GetProperty("contents").EnumerateArray().ToList();
            Assert.Equal(["user", "model", "user"], contents.Select(item => item.GetProperty("role").GetString()));
            Assert.Equal(QuestionText, contents[2].GetProperty("parts")[0].GetProperty("text").GetString());
            Assert.Equal(256, root.GetProperty("generationConfig").GetProperty("maxOutputTokens").GetInt32());
        }

        /// <summary>
        /// A request with no system block sends no systemInstruction.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_NoSystemBlocks_SendsNoSystemInstruction()
        {
            var request = Request();
            request.SystemBlocks = [];

            await Adapter().SendAsync(request);

            using var body = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            Assert.False(body.RootElement.TryGetProperty("systemInstruction", out _));
        }

        /// <summary>
        /// A model code with characters that could change the path (a slash, dots, a colon) is escaped into one path segment, so it cannot reach another endpoint of the host.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_ModelCodeWithPathCharacters_StaysOnePathSegment()
        {
            await Adapter().SendAsync(Request(model: "a/../b"));

            var uri = _handler.Requests[0].RequestUri!;
            Assert.Equal("generativelanguage.googleapis.com", uri.Host);
            Assert.StartsWith("/v1beta/models/a%2F..%2Fb", uri.AbsolutePath, StringComparison.Ordinal);
            Assert.EndsWith(":generateContent", uri.AbsolutePath, StringComparison.Ordinal);
        }

        /// <summary>
        /// A base URL of the provider (a company proxy the settings allow) replaces the public endpoint and joins without a double slash.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_BaseUrlOfTheKey_IsUsed()
        {
            var setting = new AIChatSetting { AllowedProviderHosts = new() { ["Gemini"] = ["proxy.example.org"] } };

            await Adapter(setting).SendAsync(Request("https://proxy.example.org/gemini/v1beta/"));

            Assert.Equal("https://proxy.example.org/gemini/v1beta/models/gemini-2.5-flash:generateContent", _handler.Requests[0].RequestUri!.ToString());
        }

        /// <summary>
        /// A prompt Gemini blocks, an answer it stops for safety or recitation and an answer with no text are an Other failure with no text and no provider text, so the chat gives its normal "not available" text.
        /// </summary>
        /// <param name="body">The JSON body of the answer.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("{\"promptFeedback\":{\"blockReason\":\"SAFETY\"}}")]
        [InlineData("{\"candidates\":[{\"finishReason\":\"SAFETY\"}]}")]
        [InlineData("{\"candidates\":[{\"finishReason\":\"RECITATION\",\"content\":{\"parts\":[]}}]}")]
        [InlineData("{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"\"}]}}]}")]
        [InlineData("{\"candidates\":[]}")]
        [InlineData("not json")]
        public async Task SendAsync_NoTextAnswer_IsOtherWithNoText(string body)
        {
            _handler.Body = body;

            var response = await Adapter().SendAsync(Request());

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.Other, response.Error);
            Assert.Equal(string.Empty, response.Text);
        }

        /// <summary>
        /// Every HTTP failure maps to one adapter error and the call is not a success: an unknown model (404) is a bad request.
        /// </summary>
        /// <param name="status">The HTTP status the provider answered.</param>
        /// <param name="expected">The adapter error.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(HttpStatusCode.Unauthorized, AIAdapterError.AuthFailed)]
        [InlineData(HttpStatusCode.Forbidden, AIAdapterError.Forbidden)]
        [InlineData(HttpStatusCode.NotFound, AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.TooManyRequests, AIAdapterError.RateLimited)]
        [InlineData(HttpStatusCode.InternalServerError, AIAdapterError.Unavailable)]
        [InlineData(HttpStatusCode.ServiceUnavailable, AIAdapterError.Unavailable)]
        [InlineData(HttpStatusCode.BadRequest, AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.Redirect, AIAdapterError.Other)]
        public async Task SendAsync_HttpFailure_MapsToTheAdapterError(HttpStatusCode status, AIAdapterError expected)
        {
            _handler.Status = status;
            _handler.Body = "{\"error\":{\"code\":1,\"message\":\"details the user must not see\",\"status\":\"UNKNOWN\"}}";

            var response = await Adapter().SendAsync(Request());

            Assert.False(response.Succeeded);
            Assert.Equal(expected, response.Error);
            Assert.Equal(string.Empty, response.Text);
        }

        /// <summary>
        /// A wrong key is HTTP 400 with the status INVALID_ARGUMENT and a message about the API key: AuthFailed; HTTP 403 PERMISSION_DENIED is Forbidden; a 400 about anything else stays a bad request.
        /// </summary>
        /// <param name="status">The HTTP status.</param>
        /// <param name="body">The JSON body of the error.</param>
        /// <param name="expected">The adapter error.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"code\":400,\"message\":\"API key not valid. Please pass a valid API key.\",\"status\":\"INVALID_ARGUMENT\"}}", AIAdapterError.AuthFailed)]
        [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"code\":400,\"message\":\"API KEY EXPIRED. Please renew the API key.\",\"status\":\"INVALID_ARGUMENT\"}}", AIAdapterError.AuthFailed)]
        [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"code\":400,\"message\":\"Invalid JSON payload received.\",\"status\":\"INVALID_ARGUMENT\"}}", AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"code\":400,\"message\":\"API key not valid.\",\"status\":\"FAILED_PRECONDITION\"}}", AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.Forbidden, "{\"error\":{\"code\":403,\"message\":\"API key not valid.\",\"status\":\"PERMISSION_DENIED\"}}", AIAdapterError.Forbidden)]
        [InlineData(HttpStatusCode.TooManyRequests, "{\"error\":{\"code\":429,\"message\":\"Quota exceeded.\",\"status\":\"RESOURCE_EXHAUSTED\"}}", AIAdapterError.RateLimited)]
        public async Task SendAsync_ErrorBodies_ClassifyTheWrongKey(HttpStatusCode status, string body, AIAdapterError expected)
        {
            _handler.Status = status;
            _handler.Body = body;

            var response = await Adapter().SendAsync(Request());

            Assert.Equal(expected, response.Error);
        }

        /// <summary>
        /// A connection failure is Unavailable and a cancelled or timed out call is Timeout; none throws.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_TransportFailures_MapToErrors()
        {
            _handler.Throw = new HttpRequestException("connection refused for " + PlainKey);
            var unavailable = await Adapter().SendAsync(Request());
            _handler.Throw = new TaskCanceledException("timed out");
            var timeout = await Adapter().SendAsync(Request());

            Assert.Equal(AIAdapterError.Unavailable, unavailable.Error);
            Assert.Equal(AIAdapterError.Timeout, timeout.Error);
        }

        /// <summary>
        /// An answer larger than the setting allows is refused as Other, by its length and while it is read when it has none; nothing of it is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_AnswerLargerThanTheLimit_IsRefused()
        {
            var byLength = await Adapter(new AIChatSetting { MaxResponseBytes = 10 }).SendAsync(Request());
            var stream = new ChunkedStream(Encoding.UTF8.GetBytes(new string('x', 200_000)), 700);
            _handler.ContentFactory = () => new StreamContent(stream);
            var chunked = await Adapter(new AIChatSetting { MaxResponseBytes = 2_000 }).SendAsync(Request());

            Assert.Equal(AIAdapterError.Other, byLength.Error);
            Assert.Equal(AIAdapterError.Other, chunked.Error);
            Assert.True(stream.BytesServed <= 2_000 + 700);
            Assert.All(_logger.Entries, message => Assert.DoesNotContain("xxxx", message, StringComparison.Ordinal));
        }

        /// <summary>
        /// The host pin: any host other than the official one or one the settings add (a look-alike, another provider, a public IP address) is refused before any lookup or request, so the key is never sent.
        /// </summary>
        /// <param name="url">A public https base URL.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("https://evil.example.org/v1beta")]
        [InlineData("https://generativelanguage.googleapis.com.evil.example.org/v1beta")]
        [InlineData("https://api.openai.com/v1")]
        [InlineData("https://93.184.216.34/v1beta")]
        public async Task SendAsync_HostNotPinned_IsRefusedAndNoKeyIsSent(string url)
        {
            var response = await Adapter().SendAsync(Request(url));

            Assert.Equal(AIAdapterError.UrlRefused, response.Error);
            Assert.Empty(_handler.Requests);
            Assert.Empty(_resolver.Hosts);
            Assert.All(_logger.Entries, message => Assert.DoesNotContain(PlainKey, message, StringComparison.Ordinal));
        }

        /// <summary>
        /// A base URL that fails the outbound policy (http, localhost, a private or metadata address, credentials, a query) is refused and no request and no DNS lookup is made.
        /// </summary>
        /// <param name="url">The base URL.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("http://generativelanguage.googleapis.com/v1beta")]
        [InlineData("https://localhost/v1beta")]
        [InlineData("https://127.0.0.1/v1beta")]
        [InlineData("https://10.0.0.5/v1beta")]
        [InlineData("https://169.254.169.254/latest")]
        [InlineData("https://user:pass@generativelanguage.googleapis.com/v1beta")]
        [InlineData("https://generativelanguage.googleapis.com/v1beta?key=abc")]
        public async Task SendAsync_ForbiddenBaseUrl_IsRefusedBeforeAnyCall(string url)
        {
            var response = await Adapter().SendAsync(Request(url));

            Assert.Equal(AIAdapterError.UrlRefused, response.Error);
            Assert.Empty(_handler.Requests);
            Assert.Empty(_resolver.Hosts);
        }

        /// <summary>
        /// A host name that resolves to a private, loopback or link-local address is refused after the name is resolved, before any call; a host that does not resolve is Unavailable.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_ResolvedAddressChecks()
        {
            _resolver.Addresses = [IPAddress.Parse("93.184.216.34"), IPAddress.Parse("10.1.2.3")];
            var rebind = await Adapter().SendAsync(Request());
            _resolver.Addresses = [];
            var unresolved = await Adapter().SendAsync(Request());

            Assert.Equal(AIAdapterError.UrlRefused, rebind.Error);
            Assert.Equal(AIAdapterError.Unavailable, unresolved.Error);
            Assert.Empty(_handler.Requests);
        }

        /// <summary>
        /// A redirect answer is not followed: the adapter fails as Other with a single request.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_RedirectAnswer_IsNotFollowed()
        {
            _handler.Status = HttpStatusCode.MovedPermanently;

            var response = await Adapter().SendAsync(Request());

            Assert.Equal(AIAdapterError.Other, response.Error);
            Assert.Single(_handler.Requests);
        }

        /// <summary>
        /// Neither the key nor the question, the answer nor the exception text reaches the log, on a success and on every failure; the provider's own error text may (cleaned, with the key hidden).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_AnyOutcome_NeverLogsTheKeyOrChatText()
        {
            await Adapter().SendAsync(Request());
            _handler.Status = HttpStatusCode.BadRequest;
            _handler.Body = "{\"error\":{\"message\":\"API key not valid " + PlainKey + " for this team\",\"status\":\"INVALID_ARGUMENT\"}}";
            await Adapter().SendAsync(Request());
            _handler.Throw = new HttpRequestException("failed with " + PlainKey + " " + QuestionText);
            await Adapter().SendAsync(Request());
            await Adapter().SendAsync(Request("https://localhost/v1beta"));

            Assert.NotEmpty(_logger.Entries);
            Assert.All(_logger.Entries, message =>
            {
                Assert.DoesNotContain(PlainKey, message, StringComparison.Ordinal);
                Assert.DoesNotContain(QuestionText, message, StringComparison.Ordinal);
                Assert.DoesNotContain("answer text", message, StringComparison.Ordinal);
                Assert.DoesNotContain("Hello", message, StringComparison.Ordinal);
            });
        }

        /// <summary>
        /// A null request is refused with an exception.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_NullRequest_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Adapter().SendAsync(null!));
        }
    }
}
