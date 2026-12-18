namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for <see cref="OpenAIChatAdapter"/> (provider kinds 2 and 4) against a stub HTTP handler (no network, no real key): the request it builds (URL join, Bearer header, one system message, turns,
    /// max_completion_tokens or max_tokens), the answer it reads (text and token counts with the cached tokens), the error mapping including the wrong key answered with HTTP 400, the outbound address guard,
    /// the host pin and that neither the key nor any chat text is logged.
    /// </summary>
    public sealed class OpenAIChatAdapterTests: IDisposable
    {
        private const string PlainKey = "xai-test-0123456789abcdefghijkl";
        private const string QuestionText = "secret parish question text 4711";
        private const string OkBody = "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"Hello there\"}}],\"usage\":{\"prompt_tokens\":520,\"completion_tokens\":30,\"prompt_tokens_details\":{\"cached_tokens\":400}}}";

        private readonly StubHttpMessageHandler _handler = new() { Body = OkBody };
        private readonly FakeHostResolver _resolver = new();
        private readonly CapturingLogger<OpenAIChatAdapter> _logger = new();

        /// <summary>
        /// Disposes the stub HTTP handler.
        /// </summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        private OpenAIChatAdapter Adapter(int kind, AIChatSetting? setting = null)
        {
            var effective = setting ?? new AIChatSetting();
            return new OpenAIChatAdapter(kind, new StubHttpClientFactory(_handler), _resolver, new AIProviderHostPolicy(Options.Create(effective)), Options.Create(effective), _logger);
        }

        private static AIAdapterRequest Request(string? baseUrl = null)
        {
            return new AIAdapterRequest
            {
                ApiKey = PlainKey,
                BaseUrl = baseUrl,
                ModelCode = "model-from-the-database",
                MaxOutputTokens = 256,
                SystemBlocks = [new AIPromptBlock { Text = "base rules" }, new AIPromptBlock { Text = "rules pack", CacheBreakpoint = true }, new AIPromptBlock { Text = "   " }, new AIPromptBlock { Text = "account block" }],
                Turns =
                [
                    new AIChatTurn { Role = AIChatLimits.UserRole, Text = "first question" },
                    new AIChatTurn { Role = AIChatLimits.AssistantRole, Text = "first answer" },
                    new AIChatTurn { Role = AIChatLimits.UserRole, Text = QuestionText }
                ]
            };
        }

        /// <summary>
        /// One instance serves the kind it is built with: 2 OpenAI or 4 OpenAI compatible.
        /// </summary>
        [Fact]
        public void Kind_IsTheKindOfTheInstance()
        {
            Assert.Equal(AIProviderKind.OpenAI, Adapter(AIProviderKind.OpenAI).Kind);
            Assert.Equal(AIProviderKind.OpenAICompatible, Adapter(AIProviderKind.OpenAICompatible).Kind);
        }

        /// <summary>
        /// A successful call returns the text and the normalized counts: the cached tokens leave the input and become the cache read, the output is completion_tokens, and no cache write is ever reported.
        /// </summary>
        /// <param name="kind">The provider kind.</param>
        /// <param name="baseUrl">The base URL of the provider.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIProviderKind.OpenAI, null)]
        [InlineData(AIProviderKind.OpenAICompatible, "https://api.x.ai/v1")]
        public async Task SendAsync_Success_ReturnsTextAndTokenCounts(int kind, string? baseUrl)
        {
            var response = await Adapter(kind).SendAsync(Request(baseUrl));

            Assert.True(response.Succeeded);
            Assert.Equal(AIAdapterError.None, response.Error);
            Assert.Equal("Hello there", response.Text);
            Assert.Equal(120, response.InputTokens);
            Assert.Equal(400, response.CacheReadTokens);
            Assert.Equal(30, response.OutputTokens);
            Assert.Equal(0, response.CacheWriteTokens);
            Assert.True(response.LatencyMs >= 0);
        }

        /// <summary>
        /// A body without usage details counts the whole prompt as input; reasoning tokens are already inside completion_tokens, so the output is that number as it is.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_NoCachedDetails_CountsThePromptAsInput()
        {
            _handler.Body = "{\"choices\":[{\"message\":{\"content\":\"ok\"}}],\"usage\":{\"prompt_tokens\":50,\"completion_tokens\":900,\"completion_tokens_details\":{\"reasoning_tokens\":800}}}";

            var response = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());

            Assert.Equal(50, response.InputTokens);
            Assert.Equal(0, response.CacheReadTokens);
            Assert.Equal(900, response.OutputTokens);
        }

        /// <summary>
        /// Kind 2 defaults to the public OpenAI endpoint and sends max_completion_tokens; the Bearer header carries the key, the system blocks are joined in order into one system message, the turns follow in
        /// order and stream is false; the key is not in the body.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_OpenAI_BuildsTheCompletionsRequest()
        {
            await Adapter(AIProviderKind.OpenAI).SendAsync(Request());

            var sent = Assert.Single(_handler.Requests);
            Assert.Equal(HttpMethod.Post, sent.Method);
            Assert.Equal("https://api.openai.com/v1/chat/completions", sent.RequestUri!.ToString());
            Assert.Equal("Bearer " + PlainKey, sent.Headers.GetValues("Authorization").Single());
            Assert.Equal("application/json", sent.Content!.Headers.ContentType!.MediaType);
            using var body = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            var root = body.RootElement;
            Assert.Equal("model-from-the-database", root.GetProperty("model").GetString());
            Assert.Equal(256, root.GetProperty("max_completion_tokens").GetInt32());
            Assert.False(root.TryGetProperty("max_tokens", out _));
            Assert.False(root.GetProperty("stream").GetBoolean());
            var messages = root.GetProperty("messages").EnumerateArray().ToList();
            Assert.Equal(["system", "user", "assistant", "user"], messages.Select(item => item.GetProperty("role").GetString()));
            Assert.Equal("base rules\n\nrules pack\n\naccount block", messages[0].GetProperty("content").GetString());
            Assert.Equal(QuestionText, messages[3].GetProperty("content").GetString());
            Assert.DoesNotContain(PlainKey, _handler.RequestBodies[0], StringComparison.Ordinal);
            Assert.DoesNotContain("cache_control", _handler.RequestBodies[0], StringComparison.Ordinal);
        }

        /// <summary>
        /// Kind 4 sends max_tokens and joins the staff base URL with /chat/completions without a double slash, with or without a trailing slash and with a version path.
        /// </summary>
        /// <param name="baseUrl">The base URL of the provider.</param>
        /// <param name="expected">The URL that is called.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("https://api.x.ai/v1", "https://api.x.ai/v1/chat/completions")]
        [InlineData("https://api.x.ai/v1/", "https://api.x.ai/v1/chat/completions")]
        [InlineData("https://api.groq.com/openai/v1", "https://api.groq.com/openai/v1/chat/completions")]
        [InlineData("https://openrouter.ai/api/v1/", "https://openrouter.ai/api/v1/chat/completions")]
        public async Task SendAsync_OpenAICompatible_JoinsTheBaseUrlAndSendsMaxTokens(string baseUrl, string expected)
        {
            await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request(baseUrl));

            Assert.Equal(expected, _handler.Requests[0].RequestUri!.ToString());
            using var body = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            Assert.Equal(256, body.RootElement.GetProperty("max_tokens").GetInt32());
            Assert.False(body.RootElement.TryGetProperty("max_completion_tokens", out _));
        }

        /// <summary>
        /// A request with no system block sends no system message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_NoSystemBlocks_SendsNoSystemMessage()
        {
            var request = Request();
            request.SystemBlocks = [];

            await Adapter(AIProviderKind.OpenAI).SendAsync(request);

            using var body = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            Assert.DoesNotContain(body.RootElement.GetProperty("messages").EnumerateArray(), item => item.GetProperty("role").GetString() == "system");
        }

        /// <summary>
        /// A kind 4 provider with no base URL is refused before any call: the staff-entered address is required.
        /// </summary>
        /// <param name="baseUrl">No base URL: null or blank.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public async Task SendAsync_OpenAICompatibleWithoutBaseUrl_IsRefused(string? baseUrl)
        {
            var response = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request(baseUrl));

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.UrlRefused, response.Error);
            Assert.Empty(_handler.Requests);
            Assert.Empty(_resolver.Hosts);
        }

        /// <summary>
        /// Every HTTP failure maps to one adapter error and the call is not a success.
        /// </summary>
        /// <param name="status">The HTTP status the provider answered.</param>
        /// <param name="expected">The adapter error.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(HttpStatusCode.Unauthorized, AIAdapterError.AuthFailed)]
        [InlineData(HttpStatusCode.Forbidden, AIAdapterError.Forbidden)]
        [InlineData(HttpStatusCode.TooManyRequests, AIAdapterError.RateLimited)]
        [InlineData(HttpStatusCode.InternalServerError, AIAdapterError.Unavailable)]
        [InlineData(HttpStatusCode.ServiceUnavailable, AIAdapterError.Unavailable)]
        [InlineData(HttpStatusCode.BadRequest, AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.NotFound, AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.UnprocessableEntity, AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.Redirect, AIAdapterError.Other)]
        public async Task SendAsync_HttpFailure_MapsToTheAdapterError(HttpStatusCode status, AIAdapterError expected)
        {
            _handler.Status = status;
            _handler.Body = "{\"error\":{\"message\":\"details the user must not see\"}}";

            var response = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());

            Assert.False(response.Succeeded);
            Assert.Equal(expected, response.Error);
            Assert.Equal(string.Empty, response.Text);
        }

        /// <summary>
        /// A wrong key answered with HTTP 400 or 422 (xAI and others) is AuthFailed when the error text names the API key, in any case and in both error shapes; any other 400 stays BadRequest.
        /// </summary>
        /// <param name="status">The HTTP status.</param>
        /// <param name="body">The JSON body of the error.</param>
        /// <param name="expected">The adapter error.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(HttpStatusCode.BadRequest, "{\"code\":\"Client specified an invalid argument\",\"error\":\"Incorrect API key provided: xai-****.\"}", AIAdapterError.AuthFailed)]
        [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"message\":\"Incorrect API key provided: sk-****\",\"type\":\"invalid_request_error\"}}", AIAdapterError.AuthFailed)]
        [InlineData(HttpStatusCode.UnprocessableEntity, "{\"error\":{\"message\":\"INVALID API KEY\"}}", AIAdapterError.AuthFailed)]
        [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"message\":\"Invalid api key supplied\"}}", AIAdapterError.AuthFailed)]
        [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"message\":\"max_tokens is too large\"}}", AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.BadRequest, "not json", AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.BadRequest, "[]", AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.NotFound, "{\"error\":{\"message\":\"api key\"}}", AIAdapterError.BadRequest)]
        public async Task SendAsync_BadRequestNamingTheKey_IsAuthFailed(HttpStatusCode status, string body, AIAdapterError expected)
        {
            _handler.Status = status;
            _handler.Body = body;

            var response = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request("https://api.x.ai/v1"));

            Assert.Equal(expected, response.Error);
            Assert.False(response.Succeeded);
        }

        /// <summary>
        /// An answer with no text (an empty choice, no choices, a null content, or a body that is not JSON) is an Other failure, and a connection failure, a timeout and a bad body map to Unavailable, Timeout and Other.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_EmptyAnswerAndTransportFailures_MapToErrors()
        {
            _handler.Body = "{\"choices\":[{\"message\":{\"content\":\"\"}}]}";
            var empty = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());
            _handler.Body = "{\"choices\":[]}";
            var none = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());
            _handler.Body = "{\"choices\":[{\"message\":{\"content\":null}}]}";
            var nullContent = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());
            _handler.Throw = new HttpRequestException("connection refused for " + PlainKey);
            var unavailable = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());
            _handler.Throw = new TaskCanceledException("timed out");
            var timeout = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());
            _handler.Throw = null;
            _handler.Body = "this is not json";
            var notJson = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());

            Assert.Equal(AIAdapterError.Other, empty.Error);
            Assert.Equal(AIAdapterError.Other, none.Error);
            Assert.Equal(AIAdapterError.Other, nullContent.Error);
            Assert.Equal(AIAdapterError.Unavailable, unavailable.Error);
            Assert.Equal(AIAdapterError.Timeout, timeout.Error);
            Assert.Equal(AIAdapterError.Other, notJson.Error);
            Assert.All([empty, none, nullContent, unavailable, timeout, notJson], response => Assert.False(response.Succeeded));
        }

        /// <summary>
        /// An answer larger than the setting allows is refused as Other, by its length and while it is read when it has none; nothing of it is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_AnswerLargerThanTheLimit_IsRefused()
        {
            var byLength = await Adapter(AIProviderKind.OpenAI, new AIChatSetting { MaxResponseBytes = 10 }).SendAsync(Request());
            var stream = new ChunkedStream(Encoding.UTF8.GetBytes(new string('x', 200_000)), 700);
            _handler.ContentFactory = () => new StreamContent(stream);
            var chunked = await Adapter(AIProviderKind.OpenAI, new AIChatSetting { MaxResponseBytes = 2_000 }).SendAsync(Request());

            Assert.Equal(AIAdapterError.Other, byLength.Error);
            Assert.Equal(AIAdapterError.Other, chunked.Error);
            Assert.True(stream.BytesServed <= 2_000 + 700);
            Assert.All(_logger.Entries, message => Assert.DoesNotContain("xxxx", message, StringComparison.Ordinal));
        }

        /// <summary>
        /// A chunked answer within the limit is read to the end and parsed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_ChunkedAnswerWithinTheLimit_IsParsed()
        {
            _handler.ContentFactory = () => new StreamContent(new ChunkedStream(Encoding.UTF8.GetBytes(OkBody), 13));

            var response = await Adapter(AIProviderKind.OpenAI).SendAsync(Request());

            Assert.True(response.Succeeded);
            Assert.Equal("Hello there", response.Text);
        }

        /// <summary>
        /// The host pin of kind 2: another host, a look-alike and a public address are refused before any lookup or request, so the key is never sent; the official host and a host the settings add are called.
        /// </summary>
        /// <param name="url">A public https base URL.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("https://evil.example.org/v1")]
        [InlineData("https://api.openai.com.evil.example.org/v1")]
        [InlineData("https://api.anthropic.com/v1")]
        [InlineData("https://93.184.216.34/v1")]
        public async Task SendAsync_OpenAIHostNotPinned_IsRefusedAndNoKeyIsSent(string url)
        {
            var response = await Adapter(AIProviderKind.OpenAI).SendAsync(Request(url));

            Assert.Equal(AIAdapterError.UrlRefused, response.Error);
            Assert.Empty(_handler.Requests);
            Assert.Empty(_resolver.Hosts);
            Assert.All(_logger.Entries, message => Assert.DoesNotContain(PlainKey, message, StringComparison.Ordinal));
        }

        /// <summary>
        /// Kind 2 calls the official host and a host the settings add.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_OpenAIOfficialOrAddedHost_IsCalled()
        {
            var setting = new AIChatSetting { AllowedProviderHosts = new() { ["OpenAI"] = ["proxy.example.org"] } };

            var official = await Adapter(AIProviderKind.OpenAI, setting).SendAsync(Request("https://api.openai.com/v1"));
            var added = await Adapter(AIProviderKind.OpenAI, setting).SendAsync(Request("https://proxy.example.org/openai/v1"));

            Assert.True(official.Succeeded);
            Assert.True(added.Succeeded);
            Assert.Equal(["https://api.openai.com/v1/chat/completions", "https://proxy.example.org/openai/v1/chat/completions"], _handler.Requests.Select(request => request.RequestUri!.ToString()));
        }

        /// <summary>
        /// A base URL that fails the outbound policy (http, localhost, a private or metadata address, credentials, a query, a name with no dot) is refused for both kinds and no request and no DNS lookup is made.
        /// </summary>
        /// <param name="url">The base URL.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("http://api.x.ai/v1")]
        [InlineData("https://localhost/v1")]
        [InlineData("https://127.0.0.1/v1")]
        [InlineData("https://10.0.0.5/v1")]
        [InlineData("https://192.168.1.10/v1")]
        [InlineData("https://169.254.169.254/latest")]
        [InlineData("https://[::1]/v1")]
        [InlineData("https://user:pass@api.x.ai/v1")]
        [InlineData("https://api.x.ai/v1?x=1")]
        [InlineData("ftp://api.x.ai/v1")]
        [InlineData("https://intranet-host/v1")]
        public async Task SendAsync_ForbiddenBaseUrl_IsRefusedBeforeAnyCall(string url)
        {
            var kind4 = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request(url));
            var kind2 = await Adapter(AIProviderKind.OpenAI).SendAsync(Request(url));

            Assert.Equal(AIAdapterError.UrlRefused, kind4.Error);
            Assert.Equal(AIAdapterError.UrlRefused, kind2.Error);
            Assert.Empty(_handler.Requests);
            Assert.Empty(_resolver.Hosts);
        }

        /// <summary>
        /// A kind 4 host name that resolves to a private, loopback, link-local or non-public address (even when one of several addresses is public) is refused after the name is resolved, before any call.
        /// </summary>
        /// <param name="address">The address the name resolves to.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("10.1.2.3")]
        [InlineData("127.0.0.1")]
        [InlineData("192.168.0.9")]
        [InlineData("169.254.169.254")]
        [InlineData("100.64.0.1")]
        [InlineData("::1")]
        [InlineData("fd00::1")]
        [InlineData("::ffff:10.0.0.1")]
        public async Task SendAsync_HostResolvesToANonPublicAddress_IsRefused(string address)
        {
            _resolver.Addresses = [IPAddress.Parse("93.184.216.34"), IPAddress.Parse(address)];

            var response = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request("https://rebind.example.org/v1"));

            Assert.Equal(AIAdapterError.UrlRefused, response.Error);
            Assert.Empty(_handler.Requests);
            Assert.Equal(["rebind.example.org"], _resolver.Hosts);
        }

        /// <summary>
        /// A host that does not resolve is Unavailable and no call is made; a public IP address as the host is used directly with no DNS lookup.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_UnresolvedHostIsUnavailable_PublicIpNeedsNoLookup()
        {
            _resolver.Addresses = [];
            var unresolved = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request("https://nowhere.example.org/v1"));
            var literal = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request("https://93.184.216.34/v1"));

            Assert.Equal(AIAdapterError.Unavailable, unresolved.Error);
            Assert.True(literal.Succeeded);
            Assert.Single(_handler.Requests);
            Assert.Equal(["nowhere.example.org"], _resolver.Hosts);
        }

        /// <summary>
        /// A redirect answer is not followed: the adapter sees the 3xx status (the HttpClient of the host never follows one) and fails as Other with a single request.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_RedirectAnswer_IsNotFollowed()
        {
            _handler.Status = HttpStatusCode.TemporaryRedirect;

            var response = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request("https://api.x.ai/v1"));

            Assert.Equal(AIAdapterError.Other, response.Error);
            Assert.Single(_handler.Requests);
        }

        /// <summary>
        /// The HttpClient the host registers for the adapters never follows a redirect.
        /// </summary>
        [Fact]
        public void OutboundHandler_DoesNotFollowRedirects()
        {
            using var handler = AIOutboundConnection.CreateHandler();

            Assert.False(handler.AllowAutoRedirect);
        }

        /// <summary>
        /// Neither the key nor the question, the answer nor the exception text reaches the log, on a success and on every failure; the provider's own error text may (cleaned, with the key hidden).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_AnyOutcome_NeverLogsTheKeyOrChatText()
        {
            var adapter = Adapter(AIProviderKind.OpenAICompatible);
            await adapter.SendAsync(Request("https://api.x.ai/v1"));
            _handler.Status = HttpStatusCode.BadRequest;
            _handler.Body = "{\"error\":\"Incorrect API key provided: " + PlainKey + " for this team\"}";
            await adapter.SendAsync(Request("https://api.x.ai/v1"));
            _handler.Throw = new HttpRequestException("failed with " + PlainKey + " " + QuestionText);
            await adapter.SendAsync(Request("https://api.x.ai/v1"));
            await adapter.SendAsync(Request("https://localhost/v1"));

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
            await Assert.ThrowsAsync<ArgumentNullException>(() => Adapter(AIProviderKind.OpenAI).SendAsync(null!));
        }

        /// <summary>
        /// A reasoning model that spent the whole answer limit on hidden reasoning (content null, finish_reason length) is asked once more with the limit multiplied by the retry factor; the answer of the second
        /// call is returned and the tokens of BOTH calls are added up, so the usage ledger shows what was really spent. The wire request of the second call carries the larger limit and the same messages.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_ReasoningUsedTheLimit_RetriesOnceWithALargerLimitAndAddsUpTheTokens()
        {
            const string cutShort = "{\"choices\":[{\"finish_reason\":\"length\",\"message\":{\"role\":\"assistant\",\"content\":null,\"reasoning\":\"thinking\"}}],\"usage\":{\"prompt_tokens\":100,\"completion_tokens\":256}}";
            const string answered = "{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"role\":\"assistant\",\"content\":\"OK\"}}],\"usage\":{\"prompt_tokens\":100,\"completion_tokens\":300}}";
            int calls = 0;
            _handler.ContentFactory = () => new StringContent(calls++ == 0 ? cutShort : answered, System.Text.Encoding.UTF8, "application/json");

            var response = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request("https://openrouter.ai/api/v1"));

            Assert.True(response.Succeeded);
            Assert.Equal("OK", response.Text);
            Assert.Equal(2, _handler.Requests.Count);
            Assert.Equal(200, response.InputTokens);
            Assert.Equal(556, response.OutputTokens);
            using var first = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            using var second = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[1]);
            Assert.Equal(256, first.RootElement.GetProperty("max_tokens").GetInt32());
            Assert.Equal(1024, second.RootElement.GetProperty("max_tokens").GetInt32());
            Assert.Equal(first.RootElement.GetProperty("messages").GetRawText(), second.RootElement.GetProperty("messages").GetRawText());
        }

        /// <summary>
        /// The repeat happens only once and never goes past the ceiling: a model that is cut short again fails with Other after two calls, and the larger limit is capped by the maximum setting.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_StillCutShort_FailsAfterOneRepeatAndRespectsTheCeiling()
        {
            _handler.Body = "{\"choices\":[{\"finish_reason\":\"length\",\"message\":{\"content\":\"\"}}],\"usage\":{\"prompt_tokens\":10,\"completion_tokens\":256}}";

            var response = await Adapter(AIProviderKind.OpenAICompatible, new AIChatSetting { TruncatedAnswerRetryMaxTokens = 600 }).SendAsync(Request("https://openrouter.ai/api/v1"));

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.Other, response.Error);
            Assert.Equal(2, _handler.Requests.Count);
            using var second = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[1]);
            Assert.Equal(600, second.RootElement.GetProperty("max_tokens").GetInt32());
        }

        /// <summary>
        /// An empty answer that was NOT cut by the limit (finish_reason stop), a factor of 1 and a limit that is already at the ceiling are not repeated: one call, Other.
        /// </summary>
        /// <param name="finishReason">The finish_reason of the empty answer.</param>
        /// <param name="factor">The retry factor.</param>
        /// <param name="ceiling">The retry ceiling.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("stop", 4, 8192)]
        [InlineData("length", 1, 8192)]
        [InlineData("length", 4, 256)]
        public async Task SendAsync_EmptyAnswerThatCannotBeHelpedByALargerLimit_IsNotRepeated(string finishReason, int factor, int ceiling)
        {
            _handler.Body = "{\"choices\":[{\"finish_reason\":\"" + finishReason + "\",\"message\":{\"content\":null}}]}";

            var response = await Adapter(AIProviderKind.OpenAICompatible, new AIChatSetting { TruncatedAnswerRetryFactor = factor, TruncatedAnswerRetryMaxTokens = ceiling }).SendAsync(Request("https://openrouter.ai/api/v1"));

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.Other, response.Error);
            Assert.Single(_handler.Requests);
        }

        /// <summary>
        /// A content given as a list of text parts (some gateways do this) is read as the parts joined in order; a part that is not text is skipped.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_ContentAsTextParts_IsJoined()
        {
            _handler.Body = "{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"Hello \"},{\"type\":\"image\"},{\"type\":\"text\",\"text\":\"there\"}]}}],\"usage\":{\"prompt_tokens\":5,\"completion_tokens\":2}}";

            var response = await Adapter(AIProviderKind.OpenAICompatible).SendAsync(Request("https://openrouter.ai/api/v1"));

            Assert.True(response.Succeeded);
            Assert.Equal("Hello there", response.Text);
            Assert.Equal(5, response.InputTokens);
            Assert.Equal(2, response.OutputTokens);
        }
    }
}
