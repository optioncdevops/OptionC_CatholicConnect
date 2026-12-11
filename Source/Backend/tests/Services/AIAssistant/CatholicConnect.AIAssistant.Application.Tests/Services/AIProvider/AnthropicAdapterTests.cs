namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for <see cref="AnthropicAdapter"/> against a stub HTTP handler (no network, no real key): the request it builds (URL, headers, system blocks with cache_control, turns), the answer it
    /// reads (text and the four token counts), the error mapping, the outbound address guard and that neither the key nor any chat text is logged.
    /// </summary>
    public sealed class AnthropicAdapterTests: IDisposable
    {
        private const string PlainKey = "sk-ant-test-0123456789abcdefghijkl";
        private const string QuestionText = "secret parish question text 4711";
        private const string OkBody = "{\"content\":[{\"type\":\"text\",\"text\":\"Hello \"},{\"type\":\"text\",\"text\":\"there\"}],\"usage\":{\"input_tokens\":120,\"output_tokens\":30,\"cache_read_input_tokens\":400,\"cache_creation_input_tokens\":50}}";

        private readonly StubHttpMessageHandler _handler = new() { Body = OkBody };
        private readonly FakeHostResolver _resolver = new();
        private readonly CapturingLogger<AnthropicAdapter> _logger = new();

        /// <summary>
        /// Disposes the stub HTTP handler.
        /// </summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        private AnthropicAdapter Adapter(AIChatSetting? setting = null)
        {
            var effective = setting ?? new AIChatSetting();
            return new AnthropicAdapter(new StubHttpClientFactory(_handler), _resolver, new AIProviderHostPolicy(Options.Create(effective)), Options.Create(effective), _logger);
        }

        private static AIChatSetting Allowing(params string[] hosts)
        {
            return new AIChatSetting { AllowedProviderHosts = new() { ["Anthropic"] = hosts } };
        }

        private static AIAdapterRequest Request(string? baseUrl = null)
        {
            return new AIAdapterRequest
            {
                ApiKey = PlainKey,
                BaseUrl = baseUrl,
                ModelCode = "model-from-the-database",
                MaxOutputTokens = 256,
                SystemBlocks =
                [
                    new AIPromptBlock { Text = "base rules" },
                    new AIPromptBlock { Text = "rules pack", CacheBreakpoint = true },
                    new AIPromptBlock { Text = "page pack", CacheBreakpoint = true },
                    new AIPromptBlock { Text = "   " }
                ],
                Turns =
                [
                    new AIChatTurn { Role = AIChatLimits.UserRole, Text = "first question" },
                    new AIChatTurn { Role = AIChatLimits.AssistantRole, Text = "first answer" },
                    new AIChatTurn { Role = AIChatLimits.UserRole, Text = QuestionText }
                ]
            };
        }

        /// <summary>
        /// The adapter serves provider kind 1.
        /// </summary>
        [Fact]
        public void Kind_IsAnthropic()
        {
            Assert.Equal(AIProviderKind.Anthropic, Adapter().Kind);
        }

        /// <summary>
        /// A successful call returns the joined text and the four normalized token counts.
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
            Assert.Equal(30, response.OutputTokens);
            Assert.Equal(400, response.CacheReadTokens);
            Assert.Equal(50, response.CacheWriteTokens);
            Assert.True(response.LatencyMs >= 0);
        }

        /// <summary>
        /// The request goes to the Messages endpoint of the public base URL with the key and version headers and a JSON content type, and carries the model, the max tokens and the turns in order.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_Success_BuildsTheMessagesRequest()
        {
            await Adapter().SendAsync(Request());

            var sent = Assert.Single(_handler.Requests);
            Assert.Equal(HttpMethod.Post, sent.Method);
            Assert.Equal("https://api.anthropic.com/v1/messages", sent.RequestUri!.ToString());
            Assert.Equal(PlainKey, sent.Headers.GetValues("x-api-key").Single());
            Assert.Equal("2023-06-01", sent.Headers.GetValues("anthropic-version").Single());
            Assert.Equal("application/json", sent.Content!.Headers.ContentType!.MediaType);
            using var body = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            var root = body.RootElement;
            Assert.Equal("model-from-the-database", root.GetProperty("model").GetString());
            Assert.Equal(256, root.GetProperty("max_tokens").GetInt32());
            var messages = root.GetProperty("messages").EnumerateArray().ToList();
            Assert.Equal(3, messages.Count);
            Assert.Equal(["user", "assistant", "user"], messages.Select(message => message.GetProperty("role").GetString()));
            Assert.Equal(QuestionText, messages[2].GetProperty("content").GetString());
        }

        /// <summary>
        /// The system prompt is sent as text blocks; only the blocks marked as cache breakpoints carry cache_control ephemeral, and a blank block is left out.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_SystemBlocks_CarryCacheControlOnTheMarkedBlocksOnly()
        {
            await Adapter().SendAsync(Request());

            using var body = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            var blocks = body.RootElement.GetProperty("system").EnumerateArray().ToList();
            Assert.Equal(3, blocks.Count);
            Assert.Equal(["base rules", "rules pack", "page pack"], blocks.Select(block => block.GetProperty("text").GetString()));
            Assert.False(blocks[0].TryGetProperty("cache_control", out _));
            Assert.Equal("ephemeral", blocks[1].GetProperty("cache_control").GetProperty("type").GetString());
            Assert.Equal("ephemeral", blocks[2].GetProperty("cache_control").GetProperty("type").GetString());
            Assert.All(blocks, block => Assert.Equal("text", block.GetProperty("type").GetString()));
        }

        /// <summary>
        /// The prompt as the chat builds it (the fixed instructions, the rules pack, the page pack, then the small account block) keeps its order, the two packs carry the cache marker and the account block
        /// after the last marker carries none, so nothing that differs per account is part of a cached prefix; with no marker set (the stable start is too small) no block carries cache_control.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_ChatPromptLayout_MarksOnlyTheSharedPrefixAndNeverTheAccountBlock()
        {
            var request = Request();
            request.SystemBlocks = [new AIPromptBlock { Text = "instructions" }, new AIPromptBlock { Text = "rules pack", CacheBreakpoint = true }, new AIPromptBlock { Text = "page pack", CacheBreakpoint = true }, new AIPromptBlock { Text = "Your name is Maria. Reply in English." }];
            var unmarked = Request();
            unmarked.SystemBlocks = [new AIPromptBlock { Text = "instructions" }, new AIPromptBlock { Text = "rules pack" }, new AIPromptBlock { Text = "page pack" }, new AIPromptBlock { Text = "Your name is Maria. Reply in English." }];

            await Adapter().SendAsync(request);
            await Adapter().SendAsync(unmarked);

            using var marked = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            var blocks = marked.RootElement.GetProperty("system").EnumerateArray().ToList();
            Assert.Equal(["instructions", "rules pack", "page pack", "Your name is Maria. Reply in English."], blocks.Select(block => block.GetProperty("text").GetString()));
            Assert.Equal([false, true, true, false], blocks.Select(block => block.TryGetProperty("cache_control", out _)));
            Assert.InRange(blocks.Count(block => block.TryGetProperty("cache_control", out _)), 0, 4);
            using var plain = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[1]);
            Assert.DoesNotContain(plain.RootElement.GetProperty("system").EnumerateArray(), block => block.TryGetProperty("cache_control", out _));
        }

        /// <summary>
        /// A request with no system block sends no system field at all.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_NoSystemBlocks_SendsNoSystemField()
        {
            var request = Request();
            request.SystemBlocks = [];

            await Adapter().SendAsync(request);

            using var body = System.Text.Json.JsonDocument.Parse(_handler.RequestBodies[0]);
            Assert.False(body.RootElement.TryGetProperty("system", out _));
        }

        /// <summary>
        /// The key is only in the header: it is not in the body of the request.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_Success_KeepsTheKeyOutOfTheBody()
        {
            await Adapter().SendAsync(Request());

            Assert.DoesNotContain(PlainKey, _handler.RequestBodies[0], StringComparison.Ordinal);
        }

        /// <summary>
        /// A base URL given by the key or provider replaces the public endpoint of the setting, and a trailing slash does not double.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_BaseUrlOfTheKey_IsUsed()
        {
            await Adapter(Allowing("proxy.example.org")).SendAsync(Request("https://proxy.example.org/anthropic/"));

            Assert.Equal("https://proxy.example.org/anthropic/v1/messages", _handler.Requests[0].RequestUri!.ToString());
            Assert.Equal(["proxy.example.org"], _resolver.Hosts);
        }

        /// <summary>
        /// A body that has no usage block or no text answers a success with zero counts and an empty text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_NoUsageAndNoContent_GivesEmptyTextAndZeroCounts()
        {
            _handler.Body = "{\"id\":\"x\"}";

            var response = await Adapter().SendAsync(Request());

            Assert.True(response.Succeeded);
            Assert.Equal(string.Empty, response.Text);
            Assert.Equal(0, response.InputTokens + response.OutputTokens + response.CacheReadTokens + response.CacheWriteTokens);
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
        [InlineData((HttpStatusCode)529, AIAdapterError.Unavailable)]
        [InlineData(HttpStatusCode.BadRequest, AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.NotFound, AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.UnprocessableEntity, AIAdapterError.BadRequest)]
        [InlineData(HttpStatusCode.Redirect, AIAdapterError.Other)]
        public async Task SendAsync_HttpFailure_MapsToTheAdapterError(HttpStatusCode status, AIAdapterError expected)
        {
            _handler.Status = status;
            _handler.Body = "{\"error\":{\"message\":\"details the user must not see\"}}";

            var response = await Adapter().SendAsync(Request());

            Assert.False(response.Succeeded);
            Assert.Equal(expected, response.Error);
            Assert.Equal(string.Empty, response.Text);
        }

        /// <summary>
        /// A connection failure is Unavailable, a cancelled or timed out call is Timeout and an answer that is not JSON is Other; none throws.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_TransportFailures_MapToErrors()
        {
            _handler.Throw = new HttpRequestException("connection refused for " + PlainKey);
            var unavailable = await Adapter().SendAsync(Request());
            _handler.Throw = new TaskCanceledException("timed out");
            var timeout = await Adapter().SendAsync(Request());
            _handler.Throw = null;
            _handler.Body = "this is not json";
            var other = await Adapter().SendAsync(Request());

            Assert.Equal(AIAdapterError.Unavailable, unavailable.Error);
            Assert.Equal(AIAdapterError.Timeout, timeout.Error);
            Assert.Equal(AIAdapterError.Other, other.Error);
        }

        /// <summary>
        /// An answer larger than the setting allows is refused as Other.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_AnswerLargerThanTheLimit_IsRefused()
        {
            var response = await Adapter(new AIChatSetting { MaxResponseBytes = 10 }).SendAsync(Request());

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.Other, response.Error);
        }

        /// <summary>
        /// An answer with no length (chunked) that is larger than the setting allows is cut off while it is read: the call fails as Other, the adapter stops reading near the limit instead of
        /// reading the whole body, and nothing of the body is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_ChunkedAnswerLargerThanTheLimit_IsCutOffWhileReading()
        {
            var stream = new ChunkedStream(System.Text.Encoding.UTF8.GetBytes(new string('x', 200_000)), 700);
            _handler.ContentFactory = () => new StreamContent(stream);

            var response = await Adapter(new AIChatSetting { MaxResponseBytes = 2_000 }).SendAsync(Request());

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.Other, response.Error);
            Assert.True(stream.BytesServed <= 2_000 + 700);
            Assert.All(_logger.Entries, message => Assert.DoesNotContain("xxxx", message, StringComparison.Ordinal));
        }

        /// <summary>
        /// A chunked answer within the limit is read to the end and parsed like any other, and an answer exactly at the limit is accepted.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_ChunkedAnswerWithinTheLimit_IsParsed()
        {
            byte[] body = System.Text.Encoding.UTF8.GetBytes(OkBody);
            _handler.ContentFactory = () => new StreamContent(new ChunkedStream(body, 13));

            var within = await Adapter().SendAsync(Request());
            _handler.ContentFactory = () => new StreamContent(new ChunkedStream(body, 13));
            var exact = await Adapter(new AIChatSetting { MaxResponseBytes = body.Length }).SendAsync(Request());

            Assert.True(within.Succeeded);
            Assert.Equal("Hello there", within.Text);
            Assert.Equal(120, within.InputTokens);
            Assert.True(exact.Succeeded);
        }

        /// <summary>
        /// The host pin: a public https base URL on any host other than the official host (a look-alike, another provider, a public IP address) is refused before any DNS lookup or request, so the key
        /// is never sent; a host the settings add, and the official host, are called.
        /// </summary>
        /// <param name="url">A public https base URL.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("https://evil.example.org")]
        [InlineData("https://api.anthropic.com.evil.example.org")]
        [InlineData("https://api.openai.com")]
        [InlineData("https://93.184.216.34")]
        [InlineData("https://proxy.example.org/anthropic")]
        public async Task SendAsync_HostNotPinnedForTheKind_IsRefusedAndNoKeyIsSent(string url)
        {
            var response = await Adapter().SendAsync(Request(url));

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.UrlRefused, response.Error);
            Assert.Empty(_handler.Requests);
            Assert.Empty(_resolver.Hosts);
            Assert.All(_logger.Entries, message => Assert.DoesNotContain(PlainKey, message, StringComparison.Ordinal));
        }

        /// <summary>
        /// The pin also covers the setting AnthropicBaseUrl: the official host, the host of that setting and a host the settings add are called.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_OfficialConfiguredOrAddedHost_IsCalled()
        {
            var official = await Adapter().SendAsync(Request());
            var viaSetting = await Adapter(new AIChatSetting { AnthropicBaseUrl = "https://gateway.example.org" }).SendAsync(Request());
            var added = await Adapter(Allowing("proxy.example.org")).SendAsync(Request("https://proxy.example.org"));

            Assert.True(official.Succeeded);
            Assert.True(viaSetting.Succeeded);
            Assert.True(added.Succeeded);
            Assert.Equal(["https://api.anthropic.com/v1/messages", "https://gateway.example.org/v1/messages", "https://proxy.example.org/v1/messages"], _handler.Requests.Select(request => request.RequestUri!.ToString()));
        }

        /// <summary>
        /// Only HTTP 401 is AuthFailed (the one answer that proves a key invalid); HTTP 403 is its own error so a key is never marked Invalid for it.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_401And403_AreDifferentErrors()
        {
            _handler.Status = HttpStatusCode.Unauthorized;
            var unauthorized = await Adapter().SendAsync(Request());
            _handler.Status = HttpStatusCode.Forbidden;
            var forbidden = await Adapter().SendAsync(Request());

            Assert.Equal(AIAdapterError.AuthFailed, unauthorized.Error);
            Assert.Equal(AIAdapterError.Forbidden, forbidden.Error);
        }

        /// <summary>
        /// A base URL that fails the outbound policy (http, localhost, a private or metadata address, credentials, a query) is refused and no request and no DNS lookup is made.
        /// </summary>
        /// <param name="url">The base URL.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("http://api.anthropic.com")]
        [InlineData("https://localhost")]
        [InlineData("https://127.0.0.1")]
        [InlineData("https://10.0.0.5/api")]
        [InlineData("https://192.168.1.10")]
        [InlineData("https://169.254.169.254/latest")]
        [InlineData("https://[::1]/")]
        [InlineData("https://user:pass@api.example.org")]
        [InlineData("https://api.example.org/?x=1")]
        [InlineData("ftp://api.example.org")]
        [InlineData("https://intranet-host")]
        public async Task SendAsync_ForbiddenBaseUrl_IsRefusedBeforeAnyCall(string url)
        {
            var response = await Adapter().SendAsync(Request(url));

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.UrlRefused, response.Error);
            Assert.Empty(_handler.Requests);
            Assert.Empty(_resolver.Hosts);
        }

        /// <summary>
        /// A host name that resolves to a private, loopback, link-local or any non-public address (even when one of several addresses is public) is refused after the name is resolved, before any call.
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
        public async Task SendAsync_HostResolvesToANonPublicAddress_IsRefused(string address)
        {
            _resolver.Addresses = [IPAddress.Parse("93.184.216.34"), IPAddress.Parse(address)];

            var response = await Adapter(Allowing("rebind.example.org")).SendAsync(Request("https://rebind.example.org"));

            Assert.Equal(AIAdapterError.UrlRefused, response.Error);
            Assert.Empty(_handler.Requests);
            Assert.Equal(["rebind.example.org"], _resolver.Hosts);
        }

        /// <summary>
        /// A host that does not resolve is Unavailable and no call is made.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_HostDoesNotResolve_IsUnavailable()
        {
            _resolver.Addresses = [];

            var response = await Adapter().SendAsync(Request());

            Assert.Equal(AIAdapterError.Unavailable, response.Error);
            Assert.Empty(_handler.Requests);
        }

        /// <summary>
        /// A public IP address as the host is used directly with no DNS lookup.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_PublicIpHost_NeedsNoLookup()
        {
            var response = await Adapter(Allowing("93.184.216.34")).SendAsync(Request("https://93.184.216.34"));

            Assert.True(response.Succeeded);
            Assert.Empty(_resolver.Hosts);
        }

        /// <summary>
        /// Neither the key nor the question, the answer, the provider message nor the exception text reaches the log, on a success and on every failure.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAsync_AnyOutcome_NeverLogsTheKeyOrChatText()
        {
            await Adapter().SendAsync(Request());
            _handler.Status = HttpStatusCode.Unauthorized;
            _handler.Body = "{\"error\":{\"message\":\"invalid x-api-key " + PlainKey + " answer text\"}}";
            await Adapter().SendAsync(Request());
            _handler.Throw = new HttpRequestException("failed with " + PlainKey + " " + QuestionText);
            await Adapter().SendAsync(Request());
            await Adapter().SendAsync(Request("https://localhost"));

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
