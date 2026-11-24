namespace CatholicConnect.DPCommon.Application.Tests.Services.CfrLaunch
{
    /// <summary>
    /// Tests for <see cref="CfrLaunchClient"/> with a hand-written HTTP handler: the request it sends, the answer it reads and every case in which it returns null or throws.
    /// </summary>
    public class CfrLaunchClientTests
    {
        private const string BaseUrl = "https://cfr.example.org";
        private const string OkBody = "{\"statusCode\":200,\"statusMessage\":\"ok\",\"resultData\":{\"cfrUserId\":\"11111111-1111-1111-1111-111111111111\",\"email\":\"user@example.org\",\"token\":\"cfr-token\",\"productId\":\"22222222-2222-2222-2222-222222222222\"}}";

        /// <summary>
        /// Handler that answers the queued responses in order and records every request it received.
        /// </summary>
        private sealed class QueueHandler(params (HttpStatusCode Status, string Body)[] answers): HttpMessageHandler
        {
            private int _next;

            /// <summary>Gets the requests received, in order.</summary>
            public List<HttpRequestMessage> Requests { get; } = [];

            /// <summary>Gets the bodies of the requests received, in order.</summary>
            public List<string> Bodies { get; } = [];

            /// <summary>Records the request and answers the next queued response.</summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The next queued response.</returns>
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request);
                Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
                var (status, content) = answers[Math.Min(_next++, answers.Length - 1)];
                return new HttpResponseMessage(status) { Content = new StringContent(content, Encoding.UTF8, "application/json") };
            }
        }

        /// <summary>
        /// Factory that always hands out a client over the given handler.
        /// </summary>
        private sealed class HandlerFactory(HttpMessageHandler handler): IHttpClientFactory
        {
            /// <summary>Creates a client over the handler.</summary>
            /// <param name="name">The client name.</param>
            /// <returns>The client.</returns>
            public HttpClient CreateClient(string name)
            {
                return new HttpClient(handler, disposeHandler: false);
            }
        }

        /// <summary>
        /// Token cache that returns a fixed token and counts how often a refresh was forced.
        /// </summary>
        private sealed class FixedTokenCache: IHttpBearerTokenCache
        {
            /// <summary>Gets the number of calls that asked for a refresh.</summary>
            public int Refreshes { get; private set; }

            /// <summary>Gets the sign-in URL of the last call.</summary>
            public string? LastTokenUrl { get; private set; }

            /// <summary>Returns the fixed token.</summary>
            /// <param name="client">The client.</param>
            /// <param name="request">The sign-in request.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The fixed token.</returns>
            public Task<string> GetTokenAsync(HttpClient client, BearerTokenRequest request, CancellationToken cancellationToken = default)
            {
                ArgumentNullException.ThrowIfNull(request);
                LastTokenUrl = request.TokenUrl;
                if (request.ForceRefresh)
                {
                    Refreshes++;
                }

                return Task.FromResult("access-token");
            }
        }

        private static CfrLaunchClient Client(QueueHandler handler, FixedTokenCache cache, string baseUrl = BaseUrl)
        {
            var setting = new CfrSyncSetting { BaseUrl = baseUrl, ClientId = "client", ClientSecret = "secret" };
            return new CfrLaunchClient(new HandlerFactory(handler), cache, Microsoft.Extensions.Options.Options.Create(setting));
        }

        [Fact]
        public async Task ExchangeCodeAsync_NotConfigured_ThrowsBeforeAnyCall()
        {
            var handler = new QueueHandler((HttpStatusCode.OK, OkBody));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Client(handler, new FixedTokenCache(), string.Empty).ExchangeCodeAsync("code"));

            Assert.Equal(DPCommonMessages.CfrLaunchNotConfigured, exception.Message);
            Assert.Empty(handler.Requests);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task ExchangeCodeAsync_BlankCode_ThrowsArgumentException(string code)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => Client(new QueueHandler((HttpStatusCode.OK, OkBody)), new FixedTokenCache()).ExchangeCodeAsync(code));
        }

        [Fact]
        public async Task ExchangeCodeAsync_Accepted_PostsTheCodeWithTheBearerTokenAndReadsTheAnswer()
        {
            var handler = new QueueHandler((HttpStatusCode.OK, OkBody));
            var cache = new FixedTokenCache();

            var result = await Client(handler, cache).ExchangeCodeAsync("one-time");

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(BaseUrl + CfrLaunchConstants.ExchangeTokenPath, request.RequestUri!.ToString());
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.Equal("access-token", request.Headers.Authorization.Parameter);
            Assert.Equal("{\"code\":\"one-time\"}", Assert.Single(handler.Bodies));
            Assert.Equal(BaseUrl + CfrLaunchConstants.LoginPath, cache.LastTokenUrl);
            Assert.NotNull(result);
            Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), result.CfrUserId);
            Assert.Equal("user@example.org", result.Email);
            Assert.Equal("cfr-token", result.Token);
            Assert.Equal(Guid.Parse("22222222-2222-2222-2222-222222222222"), result.ProductId);
        }

        [Fact]
        public async Task ExchangeCodeAsync_FirstAnswerIsUnauthorized_SignsInAgainAndRetriesOnce()
        {
            var handler = new QueueHandler((HttpStatusCode.Unauthorized, string.Empty), (HttpStatusCode.OK, OkBody));
            var cache = new FixedTokenCache();

            var result = await Client(handler, cache).ExchangeCodeAsync("code");

            Assert.NotNull(result);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Equal(1, cache.Refreshes);
        }

        [Fact]
        public async Task ExchangeCodeAsync_CodeRefusedTwice_ReturnsNullAfterOneRetry()
        {
            var handler = new QueueHandler((HttpStatusCode.Unauthorized, string.Empty));

            var result = await Client(handler, new FixedTokenCache()).ExchangeCodeAsync("code");

            Assert.Null(result);
            Assert.Equal(2, handler.Requests.Count);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest, "{}")]
        [InlineData(HttpStatusCode.InternalServerError, "")]
        [InlineData(HttpStatusCode.OK, "not json")]
        [InlineData(HttpStatusCode.OK, "{}")]
        [InlineData(HttpStatusCode.OK, "{\"resultData\":{\"cfrUserId\":\"11111111-1111-1111-1111-111111111111\",\"email\":\"  \",\"token\":\"t\",\"productId\":\"22222222-2222-2222-2222-222222222222\"}}")]
        [InlineData(HttpStatusCode.OK, "{\"resultData\":{\"cfrUserId\":\"00000000-0000-0000-0000-000000000000\",\"email\":\"user@example.org\",\"token\":\"t\",\"productId\":\"22222222-2222-2222-2222-222222222222\"}}")]
        [InlineData(HttpStatusCode.OK, "{\"resultData\":{\"cfrUserId\":\"not-a-guid\",\"email\":\"user@example.org\"}}")]
        public async Task ExchangeCodeAsync_UnusableAnswer_ReturnsNull(HttpStatusCode status, string body)
        {
            var result = await Client(new QueueHandler((status, body)), new FixedTokenCache()).ExchangeCodeAsync("code");

            Assert.Null(result);
        }

        [Fact]
        public async Task ExchangeCodeAsync_AnswerNamesTheChosenEntity_ReadsTheTypeTheIdsAndTheName()
        {
            string body = "{\"resultData\":{\"cfrUserId\":\"11111111-1111-1111-1111-111111111111\",\"email\":\"user@example.org\",\"token\":\"t\",\"productId\":\"22222222-2222-2222-2222-222222222222\",\"entityType\":\"parish\",\"entityId\":900,\"entityName\":\"St Mary\",\"productEntityId\":12}}";

            var result = await Client(new QueueHandler((HttpStatusCode.OK, body)), new FixedTokenCache()).ExchangeCodeAsync("code");

            Assert.NotNull(result);
            Assert.Equal("parish", result.EntityType);
            Assert.Equal(900, result.EntityId);
            Assert.Equal("St Mary", result.EntityName);
            Assert.Equal(12, result.ProductEntityId);
        }

        [Fact]
        public async Task ExchangeCodeAsync_AnswerWithoutAnEntity_LeavesTheEntityFieldsNull()
        {
            var result = await Client(new QueueHandler((HttpStatusCode.OK, OkBody)), new FixedTokenCache()).ExchangeCodeAsync("code");

            Assert.NotNull(result);
            Assert.Null(result.EntityType);
            Assert.Null(result.ProductEntityId);
        }

        [Theory]
        [InlineData("diocese", CfrLaunchEntityType.Diocese)]
        [InlineData(" DIOCESE ", CfrLaunchEntityType.Diocese)]
        [InlineData("2", CfrLaunchEntityType.Diocese)]
        [InlineData("parish", CfrLaunchEntityType.Parish)]
        [InlineData("3", CfrLaunchEntityType.Parish)]
        [InlineData("organization", CfrLaunchEntityType.Organization)]
        [InlineData("1", CfrLaunchEntityType.Organization)]
        [InlineData("", CfrLaunchEntityType.None)]
        [InlineData(null, CfrLaunchEntityType.None)]
        [InlineData("school", CfrLaunchEntityType.None)]
        public void ToEntityType_ReadsNamesAndNumbers(string? text, CfrLaunchEntityType expected)
        {
            Assert.Equal(expected, CfrLaunchConstants.ToEntityType(text));
        }
    }
}
