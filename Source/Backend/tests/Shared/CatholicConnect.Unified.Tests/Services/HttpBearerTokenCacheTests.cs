namespace CatholicConnect.Unified.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="HttpBearerTokenCache"/>: sign-in to a remote service, token caching, expiry and failure handling.
    /// No test uses the network: every request is answered by a stub <see cref="HttpMessageHandler"/>.
    /// </summary>
    public class HttpBearerTokenCacheTests
    {
        private const string TokenAddress = "https://remote.example/api/login";
        private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

        [Fact]
        public async Task GetTokenAsync_SuccessfulSignIn_PostsTheCredentialsAsJsonAndReturnsTheToken()
        {
            var logger = new RecordingLogger<HttpBearerTokenCache>();
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(logger);

            string token = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal("abc", token);
            var sent = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Post, sent.Method);
            Assert.Equal(TokenAddress, sent.Address);
            Assert.Equal("application/json", sent.MediaType);
            Assert.Contains("\"userName\":\"svc\"", sent.Body, StringComparison.Ordinal);
            Assert.Contains("\"password\":\"p@ss\"", sent.Body, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(/*lang=json,strict*/ "{\"token\":\"t1\"}", "t1")]
        [InlineData(/*lang=json,strict*/ "{\"access_token\":\"t2\"}", "t2")]
        [InlineData(/*lang=json,strict*/ "{\"accessToken\":\"t3\"}", "t3")]
        [InlineData(/*lang=json,strict*/ "{\"Token\":\"t4\"}", "t4")]
        [InlineData(/*lang=json,strict*/ "{\"ACCESS_TOKEN\":\"t5\"}", "t5")]
        [InlineData(/*lang=json,strict*/ "{\"data\":{\"token\":\"t6\"}}", "t6")]
        [InlineData(/*lang=json,strict*/ "{\"result\":{\"accessToken\":\"t7\"}}", "t7")]
        [InlineData(/*lang=json,strict*/ "{\"resultData\":{\"access_token\":\"t8\"}}", "t8")]
        public async Task GetTokenAsync_ResponseShape_FindsTheToken(string body, string expected)
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, body));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            Assert.Equal(expected, await cache.GetTokenAsync(client, CreateRequest()));
        }

        [Fact]
        public async Task GetTokenAsync_SecondCallForTheSameAccount_UsesTheCachedToken()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            string first = await cache.GetTokenAsync(client, CreateRequest());
            string second = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal("abc", first);
            Assert.Equal("abc", second);
            Assert.Equal(1, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_DifferentCredentials_SignInSeparatelyAndKeepSeparateTokens()
        {
            using var handler = new StubHandler(body => Json(HttpStatusCode.OK, body.Contains("one", StringComparison.Ordinal) ? /*lang=json,strict*/ "{\"token\":\"token-one\"}" : /*lang=json,strict*/ "{\"token\":\"token-two\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            string one = await cache.GetTokenAsync(client, CreateRequest("one"));
            string two = await cache.GetTokenAsync(client, CreateRequest("two"));
            string oneAgain = await cache.GetTokenAsync(client, CreateRequest("one"));

            Assert.Equal("token-one", one);
            Assert.Equal("token-two", two);
            Assert.Equal("token-one", oneAgain);
            Assert.Equal(2, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_DifferentTokenAddress_SignsInAgain()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var other = CreateRequest();
            other.TokenUrl = "https://other.example/login";

            _ = await cache.GetTokenAsync(client, CreateRequest());
            _ = await cache.GetTokenAsync(client, other);

            Assert.Equal(2, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_ForceRefresh_IgnoresTheCachedToken()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var forced = CreateRequest();
            forced.ForceRefresh = true;

            _ = await cache.GetTokenAsync(client, CreateRequest());
            _ = await cache.GetTokenAsync(client, forced);

            Assert.Equal(2, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_TokenFarFromExpiry_IsCached()
        {
            string expiry = DateTimeOffset.UtcNow.AddHours(2).ToString("o", CultureInfo.InvariantCulture);
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{\"token\":\"abc\",\"expires_at\":\"" + expiry + "\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            _ = await cache.GetTokenAsync(client, CreateRequest());
            _ = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal(1, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_TokenWithinTheRefreshMargin_IsRenewed()
        {
            string expiry = DateTimeOffset.UtcNow.AddSeconds(30).ToString("o", CultureInfo.InvariantCulture);
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{\"token\":\"abc\",\"expiresAt\":\"" + expiry + "\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            _ = await cache.GetTokenAsync(client, CreateRequest());
            _ = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal(2, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_SameExpiryWithNoRefreshMargin_IsStillCached()
        {
            string expiry = DateTimeOffset.UtcNow.AddSeconds(30).ToString("o", CultureInfo.InvariantCulture);
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{\"token\":\"abc\",\"expires_at\":\"" + expiry + "\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var request = CreateRequest();
            request.RefreshMarginMinutes = 0;

            _ = await cache.GetTokenAsync(client, request);
            _ = await cache.GetTokenAsync(client, request);

            Assert.Equal(1, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_ResponseWithoutExpiry_IsCachedForTheDefaultLifetime()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            _ = await cache.GetTokenAsync(client, CreateRequest());
            _ = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal(1, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_DefaultLifetimeOfZeroHours_IsRenewedEveryTime()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var request = CreateRequest();
            request.DefaultLifetimeHours = 0;

            _ = await cache.GetTokenAsync(client, request);
            _ = await cache.GetTokenAsync(client, request);

            Assert.Equal(2, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_UnparsableExpiry_FallsBackToTheDefaultLifetime()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\",\"expires_at\":\"some day\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            _ = await cache.GetTokenAsync(client, CreateRequest());
            _ = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal(1, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_NoCredentials_ReturnsTheFallbackTokenWithoutARequest()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var request = CreateRequest();
            request.Credentials.Clear();

            Assert.Equal("fallback", await cache.GetTokenAsync(client, request));
            Assert.Equal(0, handler.Calls);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task GetTokenAsync_BlankCredentialValue_ReturnsTheFallbackTokenWithoutARequest(string password)
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            Assert.Equal("fallback", await cache.GetTokenAsync(client, CreateRequest(password)));
            Assert.Equal(0, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_RelativeTokenAddress_ThrowsArgumentExceptionWithTheCatalogText()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var request = CreateRequest();
            request.TokenUrl = "/api/login";

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => cache.GetTokenAsync(client, request));

            Assert.Equal("request", exception.ParamName);
            Assert.Contains(ExceptionMessages.TokenUrlNotAbsolute, exception.Message, StringComparison.Ordinal);
            Assert.Equal(0, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_RelativeTokenAddressWithoutCredentials_ReturnsTheFallbackToken()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var request = new BearerTokenRequest { TokenUrl = "/api/login", FallbackToken = "fallback" };

            Assert.Equal("fallback", await cache.GetTokenAsync(client, request));
        }

        [Fact]
        public async Task GetTokenAsync_SignInRefused_ReturnsTheFallbackTokenAndLogsOnlyTheStatusCode()
        {
            var logger = new RecordingLogger<HttpBearerTokenCache>();
            using var handler = new StubHandler(_ => Json(HttpStatusCode.Unauthorized, /*lang=json,strict*/ "{\"error\":\"bad credentials for svc with p@ss\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(logger);

            string token = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal("fallback", token);
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(HttpClientLogMessages.TokenRequestFailed.Replace("{StatusCode}", "401", StringComparison.Ordinal), entry.Message);
        }

        [Fact]
        public async Task GetTokenAsync_SignInRefused_IsNotCachedAndTriesAgain()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.InternalServerError, "{}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            _ = await cache.GetTokenAsync(client, CreateRequest());
            _ = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal(2, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_SignInRefusedAndThrowOnFailure_ThrowsWithTheStatusCode()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.Unauthorized, "{}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var request = CreateRequest();
            request.ThrowOnFailure = true;

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => cache.GetTokenAsync(client, request));

            Assert.Equal(ErrorMessages.HttpTokenLoginFailed.Replace("{0}", "401", StringComparison.Ordinal), exception.Message);
        }

        [Theory]
        [InlineData("{}")]
        [InlineData(/*lang=json,strict*/ "{\"token\":\"\"}")]
        [InlineData(/*lang=json,strict*/ "{\"token\":\"   \"}")]
        [InlineData(/*lang=json,strict*/ "{\"token\":null}")]
        [InlineData(/*lang=json,strict*/ "{\"token\":{\"inner\":\"x\"}}")]
        [InlineData(/*lang=json,strict*/ "{\"data\":\"text\"}")]
        [InlineData("[\"abc\"]")]
        [InlineData("not json at all")]
        [InlineData("")]
        public async Task GetTokenAsync_SuccessWithoutAToken_ReturnsTheFallbackTokenAndLogsIt(string body)
        {
            var logger = new RecordingLogger<HttpBearerTokenCache>();
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, body));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(logger);

            string token = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Equal("fallback", token);
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(HttpClientLogMessages.TokenMissingInResponse.Replace("{StatusCode}", "200", StringComparison.Ordinal), entry.Message);
        }

        [Fact]
        public async Task GetTokenAsync_SuccessWithoutATokenAndThrowOnFailure_ThrowsWithTheStatusCode()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            var request = CreateRequest();
            request.ThrowOnFailure = true;

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => cache.GetTokenAsync(client, request));

            Assert.Equal(ErrorMessages.HttpTokenLoginFailed.Replace("{0}", "200", StringComparison.Ordinal), exception.Message);
        }

        [Fact]
        public async Task GetTokenAsync_SuccessfulSignInAndCachedCall_LogNothing()
        {
            var logger = new RecordingLogger<HttpBearerTokenCache>();
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"super-secret-token\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(logger);

            _ = await cache.GetTokenAsync(client, CreateRequest());
            _ = await cache.GetTokenAsync(client, CreateRequest());

            Assert.Empty(logger.Entries);
        }

        [Fact]
        public async Task GetTokenAsync_ConcurrentCallsForTheSameAccount_SignInOnlyOnce()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var handler = new StubHandler(async _ =>
            {
                entered.TrySetResult();
                await gate.Task;
                return await Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}");
            });
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            Task<string>[] calls = [.. Enumerable.Range(0, 5).Select(_ => cache.GetTokenAsync(client, CreateRequest()))];
            await entered.Task.WaitAsync(_timeout);
            gate.SetResult();
            string[] tokens = await Task.WhenAll(calls).WaitAsync(_timeout);

            Assert.All(tokens, token => Assert.Equal("abc", token));
            Assert.Equal(1, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_SlowSignInOfOneAccount_DoesNotHoldUpAnotherAccount()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var slowEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var handler = new StubHandler(async body =>
            {
                if (body.Contains("slow", StringComparison.Ordinal))
                {
                    _ = slowEntered.TrySetResult();
                    await gate.Task;
                }

                return await Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}");
            });
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            var slow = cache.GetTokenAsync(client, CreateRequest("slow"));
            await slowEntered.Task.WaitAsync(_timeout);
            string fast = await cache.GetTokenAsync(client, CreateRequest("fast")).WaitAsync(_timeout);

            Assert.Equal("abc", fast);
            Assert.False(slow.IsCompleted);
            gate.SetResult();
            Assert.Equal("abc", await slow.WaitAsync(_timeout));
        }

        [Fact]
        public async Task GetTokenAsync_AlreadyCancelled_ThrowsOperationCanceledExceptionWithoutARequest()
        {
            using var handler = new StubHandler(_ => Json(HttpStatusCode.OK, /*lang=json,strict*/ "{\"token\":\"abc\"}"));
            using var client = new HttpClient(handler);
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());
            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cache.GetTokenAsync(client, CreateRequest(), source.Token));

            Assert.Equal(0, handler.Calls);
        }

        [Fact]
        public async Task GetTokenAsync_NullClientOrRequest_ThrowsArgumentNullException()
        {
            using var client = new HttpClient(new StubHandler(_ => Json(HttpStatusCode.OK, "{}")));
            var cache = new HttpBearerTokenCache(new RecordingLogger<HttpBearerTokenCache>());

            await Assert.ThrowsAsync<ArgumentNullException>(() => cache.GetTokenAsync(null!, CreateRequest()));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cache.GetTokenAsync(client, null!));
        }

        private static BearerTokenRequest CreateRequest(string password = "p@ss")
        {
            return new BearerTokenRequest
            {
                TokenUrl = TokenAddress,
                Credentials = { ["userName"] = "svc", ["password"] = password },
                FallbackToken = "fallback"
            };
        }

        private static Task<HttpResponseMessage> Json(HttpStatusCode status, string json)
        {
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }

        private sealed record RecordedRequest(HttpMethod Method, string Address, string? MediaType, string Body);

        private sealed class StubHandler(Func<string, Task<HttpResponseMessage>> respond): HttpMessageHandler
        {
            private int _calls;

            public int Calls => Volatile.Read(ref _calls);

            public ConcurrentQueue<RecordedRequest> Requests { get; } = new();

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                _ = Interlocked.Increment(ref _calls);
                string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
                Requests.Enqueue(new RecordedRequest(request.Method, request.RequestUri?.ToString() ?? string.Empty, request.Content?.Headers.ContentType?.MediaType, body));
                return await respond(body);
            }
        }
    }
}
