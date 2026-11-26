namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrDataSyncClient"/> with a scripted HTTP handler and the real bearer token cache: the sign-in, the bearer header, the one retry on 401 with a forced sign-in, the
    /// mapping of the answers (outcome, error code, body start, never a throw for a non-2xx answer), the typed methods, the body names and the not-configured refusal. No network is used.
    /// </summary>
    public sealed class CfrDataSyncClientTests: IDisposable
    {
        private const string BaseUrl = "https://cfr.example.org";
        private const string Secret = "client-secret-value";
        private const string ParishClientId = "parish-hub-client-2";
        private const string ParishSecret = "parish-secret-value";

        private readonly ScriptedHandler _handler = new();

        /// <summary>
        /// Releases the scripted handler.
        /// </summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        private CfrDataSyncClient Client(string baseUrl = BaseUrl, string clientId = "parish-hub-client", string clientSecret = Secret)
        {
            var setting = new CfrDataSyncSetting { BaseUrl = baseUrl, Diocese = new CfrDataSyncIdentity { ClientId = clientId, ClientSecret = clientSecret }, Parish = new CfrDataSyncIdentity { ClientId = ParishClientId, ClientSecret = ParishSecret } };
            return new CfrDataSyncClient(new ScriptedFactory(_handler), new HttpBearerTokenCache(NullLogger<HttpBearerTokenCache>.Instance), Microsoft.Extensions.Options.Options.Create(setting));
        }

        private static CfrDataSyncRequest Req(CfrSyncKind kind, string path, object payload)
        {
            return new CfrDataSyncRequest { Kind = kind, Method = HttpMethod.Post, Path = path, Payload = payload };
        }

        private static string Login(string token)
        {
            return "{\"statusCode\":200,\"resultData\":{\"token\":\"" + token + "\",\"expiresAt\":\"2099-01-01T00:00:00Z\"}}";
        }

        [Fact]
        public void IsConfigured_AllThreeSettings_IsTrue()
        {
            Assert.True(Client().IsConfigured(CfrSyncKind.Diocese));
        }

        [Theory]
        [InlineData("", "client", "secret")]
        [InlineData(BaseUrl, "", "secret")]
        [InlineData(BaseUrl, "client", "")]
        public void IsConfigured_AnySettingMissing_IsFalse(string baseUrl, string clientId, string clientSecret)
        {
            Assert.False(Client(baseUrl, clientId, clientSecret).IsConfigured(CfrSyncKind.Diocese));
        }

        [Fact]
        public async Task SendAsync_TokenAlreadyCancelled_ThrowsAndMakesNoCall()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("tok")));
            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Client().SendAsync(Req(CfrSyncKind.Diocese, CfrSyncConstants.UpsertDiocesePath, new object()), source.Token));

            Assert.Empty(_handler.Requests);
        }

        [Fact]
        public async Task SendAsync_NotConfigured_ThrowsBeforeAnyCall()
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Client(clientSecret: string.Empty).SendAsync(Req(CfrSyncKind.Diocese, CfrSyncConstants.UpsertDiocesePath, new object())));

            Assert.Equal(ParishAcutisMessages.CfrSyncNotConfigured, exception.Message);
            Assert.Empty(_handler.Requests);
        }

        [Fact]
        public async Task SendAsync_NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Client().SendAsync(null!));
        }

        [Fact]
        public async Task Kinds_SignInWithTheirOwnIdentityAndKeepTheirOwnToken()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-diocese")));
            _handler.Responses.Enqueue((HttpStatusCode.Created, "{\"resultData\":{\"outcome\":\"Created\"}}"));
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-parish")));
            _handler.Responses.Enqueue((HttpStatusCode.Created, "{\"resultData\":{\"outcome\":\"Created\"}}"));
            _handler.Responses.Enqueue((HttpStatusCode.Created, "{\"resultData\":{\"outcome\":\"NoChange\"}}"));
            var client = Client();

            await client.UpsertDioceseAsync(new CfrDioceseUpsertDTO { ProductDioceseId = 5 });
            await client.UpsertParishAsync(new CfrParishUpsertDTO { ProductParishId = 40 });
            await client.UpsertDioceseAsync(new CfrDioceseUpsertDTO { ProductDioceseId = 5 });

            Assert.Contains("\"clientId\":\"parish-hub-client\"", _handler.Requests[0].Body, StringComparison.Ordinal);
            Assert.Contains("\"clientSecret\":\"" + Secret + "\"", _handler.Requests[0].Body, StringComparison.Ordinal);
            Assert.Equal("Bearer token-diocese", _handler.Requests[1].Authorization);
            Assert.Contains("\"clientId\":\"" + ParishClientId + "\"", _handler.Requests[2].Body, StringComparison.Ordinal);
            Assert.Contains("\"clientSecret\":\"" + ParishSecret + "\"", _handler.Requests[2].Body, StringComparison.Ordinal);
            Assert.Equal("Bearer token-parish", _handler.Requests[3].Authorization);
            Assert.Equal("Bearer token-diocese", _handler.Requests[4].Authorization);
            Assert.Equal(5, _handler.Requests.Count);
        }

        [Fact]
        public async Task UpsertUserAsync_ParishKind_SignsInWithTheParishIdentity()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-parish")));
            _handler.Responses.Enqueue((HttpStatusCode.Created, "{\"resultData\":{\"outcome\":\"Created\"}}"));

            await Client().UpsertUserAsync(CfrSyncKind.Parish, new CfrUserUpsertDTO { ExternalUserId = "9", EntityType = "parish" });

            Assert.Contains("\"clientId\":\"" + ParishClientId + "\"", _handler.Requests[0].Body, StringComparison.Ordinal);
            Assert.Equal("Bearer token-parish", _handler.Requests[1].Authorization);
        }

        [Fact]
        public void IsConfigured_IsDecidedPerKind()
        {
            var setting = new CfrDataSyncSetting { BaseUrl = BaseUrl + "/", Diocese = new CfrDataSyncIdentity { ClientId = " d ", ClientSecret = "s" } };

            Assert.True(setting.IsConfigured(CfrSyncKind.Diocese));
            Assert.False(setting.IsConfigured(CfrSyncKind.Parish));
            Assert.Equal(BaseUrl, setting.BaseUrl);
            Assert.Equal("d", setting.Diocese.ClientId);
            Assert.False(new CfrDataSyncSetting { Diocese = setting.Diocese, Parish = setting.Diocese }.IsConfigured(CfrSyncKind.Diocese));
        }

        [Fact]
        public async Task UpsertDioceseAsync_Created_SignsInThenSendsTheBearerTokenAndReadsTheOutcome()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.Created, "{\"statusCode\":201,\"resultData\":{\"outcome\":\"Created\"}}"));

            var result = await Client().UpsertDioceseAsync(new CfrDioceseUpsertDTO { ProductDioceseId = 5, DioceseName = "Diocese Five" });

            Assert.True(result.Success);
            Assert.Equal(201, result.StatusCode);
            Assert.Equal("Created", result.Outcome);
            Assert.Null(result.ErrorCode);
            Assert.Null(result.ErrorBody);
            Assert.Equal(2, _handler.Requests.Count);
            var login = _handler.Requests[0];
            Assert.Equal(HttpMethod.Post, login.Method);
            Assert.Equal(BaseUrl + CfrSyncConstants.LoginPath, login.Url);
            Assert.Contains("\"clientId\":\"parish-hub-client\"", login.Body, StringComparison.Ordinal);
            Assert.Contains("\"clientSecret\":\"" + Secret + "\"", login.Body, StringComparison.Ordinal);
            var upsert = _handler.Requests[1];
            Assert.Equal(HttpMethod.Post, upsert.Method);
            Assert.Equal(BaseUrl + "/api/v1/Dioceses/UpsertDiocese", upsert.Url);
            Assert.Equal("Bearer token-1", upsert.Authorization);
            Assert.Contains("\"productDioceseId\":5", upsert.Body, StringComparison.Ordinal);
            Assert.Contains("\"dioceseName\":\"Diocese Five\"", upsert.Body, StringComparison.Ordinal);
            Assert.DoesNotContain(Secret, upsert.Body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SendAsync_SecondRequest_ReusesTheCachedToken()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.OK, "{\"resultData\":{\"outcome\":\"NoChange\"}}"));
            _handler.Responses.Enqueue((HttpStatusCode.OK, "{\"resultData\":{\"outcome\":\"Updated\"}}"));
            var client = Client();

            var first = await client.UpsertDioceseAsync(new CfrDioceseUpsertDTO());
            var second = await client.UpsertDioceseAsync(new CfrDioceseUpsertDTO());

            Assert.Equal("NoChange", first.Outcome);
            Assert.Equal("Updated", second.Outcome);
            Assert.Equal(3, _handler.Requests.Count);
            Assert.Single(_handler.Requests, request => request.Url.EndsWith(CfrSyncConstants.LoginPath, StringComparison.Ordinal));
        }

        [Fact]
        public async Task SendAsync_Unauthorized_SignsInAgainOnceAndRetriesWithTheNewToken()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-old")));
            _handler.Responses.Enqueue((HttpStatusCode.Unauthorized, "{}"));
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-new")));
            _handler.Responses.Enqueue((HttpStatusCode.OK, "{\"resultData\":{\"outcome\":\"Updated\"}}"));

            var result = await Client().UpsertParishAsync(new CfrParishUpsertDTO { ProductParishId = 40, ProductDioceseId = 5 });

            Assert.True(result.Success);
            Assert.Equal("Updated", result.Outcome);
            Assert.Equal(4, _handler.Requests.Count);
            Assert.Equal("Bearer token-old", _handler.Requests[1].Authorization);
            Assert.Equal("Bearer token-new", _handler.Requests[3].Authorization);
            Assert.Equal(BaseUrl + CfrSyncConstants.UpsertParishPath, _handler.Requests[3].Url);
        }

        [Fact]
        public async Task SendAsync_UnauthorizedTwice_ReturnsThe401WithoutLooping()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-old")));
            _handler.Responses.Enqueue((HttpStatusCode.Unauthorized, "{}"));
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-new")));
            _handler.Responses.Enqueue((HttpStatusCode.Unauthorized, "{\"statusMessage\":\"Nope\"}"));

            var result = await Client().UpsertDioceseAsync(new CfrDioceseUpsertDTO());

            Assert.False(result.Success);
            Assert.Equal(401, result.StatusCode);
            Assert.Equal(4, _handler.Requests.Count);
        }

        [Fact]
        public async Task SendAsync_BusinessRefusal_IsReturnedWithTheCodeOfTheErrorsListAndNotThrown()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.UnprocessableEntity, "{\"statusCode\":422,\"statusMessage\":\"The diocese is not onboarded.\",\"errors\":[{\"field\":\"code\",\"message\":\"DIOCESE_NOT_ONBOARDED\"}]}"));

            var result = await Client().UpsertParishAsync(new CfrParishUpsertDTO());

            Assert.False(result.Success);
            Assert.Equal(422, result.StatusCode);
            Assert.Equal("DIOCESE_NOT_ONBOARDED", result.ErrorCode);
            Assert.Null(result.Outcome);
            Assert.Contains("onboarded", result.ErrorBody, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SendAsync_ValidationRefusalWithoutACodeEntry_HasNoErrorCode()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.BadRequest, "{\"errors\":[{\"field\":\"dioceseName\",\"message\":\"VALIDATION_FAILED\"}]}"));

            var result = await Client().UpsertDioceseAsync(new CfrDioceseUpsertDTO());

            Assert.Equal(400, result.StatusCode);
            Assert.Null(result.ErrorCode);
        }

        [Fact]
        public async Task SendAsync_AnswerThatIsNotJson_IsAFailureResultNotAnException()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.BadGateway, "<html>Bad Gateway</html>"));

            var result = await Client().UpsertUserAsync(CfrSyncKind.Diocese, new CfrUserUpsertDTO());

            Assert.False(result.Success);
            Assert.Equal(502, result.StatusCode);
            Assert.Null(result.ErrorCode);
            Assert.Equal("<html>Bad Gateway</html>", result.ErrorBody);
        }

        [Fact]
        public async Task SendAsync_SuccessWithAnUnreadableBody_HasNoOutcome()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.OK, "ok"));

            var result = await Client().UpsertDioceseAsync(new CfrDioceseUpsertDTO());

            Assert.True(result.Success);
            Assert.Null(result.Outcome);
        }

        [Fact]
        public async Task SendAsync_LongRefusalBody_IsCutToTheBodyLimit()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.InternalServerError, new string('x', 2000)));

            var result = await Client().UpsertDioceseAsync(new CfrDioceseUpsertDTO());

            Assert.Equal(CfrSyncLimits.ErrorBodyMaxLength, result.ErrorBody!.Length);
        }

        [Fact]
        public async Task SendAsync_SignInRefused_ThrowsAnExceptionThatHoldsNoSecret()
        {
            _handler.Responses.Enqueue((HttpStatusCode.Unauthorized, "{}"));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Client().UpsertDioceseAsync(new CfrDioceseUpsertDTO()));

            Assert.DoesNotContain(Secret, exception.Message, StringComparison.Ordinal);
            Assert.Single(_handler.Requests);
        }

        [Fact]
        public async Task UpsertUserAsync_SendsTheUserBodyWithTheNamesCfrReads()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.OK, "{\"resultData\":{\"outcome\":\"Updated\"}}"));

            await Client().UpsertUserAsync(CfrSyncKind.Diocese, new CfrUserUpsertDTO { ExternalUserId = "900", EntityType = "diocese", ProductOrgId = 5, Email = "a@b.org", FirstName = "A", LastName = "B", RoleId = 9, IsActive = true, IsLoginDisabled = false, Password = "pw" });

            var upsert = _handler.Requests[1];
            Assert.Equal(BaseUrl + "/api/v1/Users/CreateUser", upsert.Url);
            foreach (string expected in new[] { "\"externalUserId\":\"900\"", "\"entityType\":\"diocese\"", "\"productOrgId\":5", "\"email\":\"a@b.org\"", "\"firstName\":\"A\"", "\"lastName\":\"B\"", "\"roleId\":9", "\"isActive\":true", "\"isLoginDisabled\":false", "\"password\":\"pw\"" })
            {
                Assert.Contains(expected, upsert.Body, StringComparison.Ordinal);
            }
        }

        [Fact]
        public async Task UpsertParishAsync_SendsTheMainParishOfAMission()
        {
            _handler.Responses.Enqueue((HttpStatusCode.OK, Login("token-1")));
            _handler.Responses.Enqueue((HttpStatusCode.OK, "{}"));

            await Client().UpsertParishAsync(new CfrParishUpsertDTO { ProductParishId = 41, ProductDioceseId = 5, ProductMainParishId = 40, ParishName = "Mission" });

            string body = _handler.Requests[1].Body;
            Assert.Contains("\"productParishId\":41", body, StringComparison.Ordinal);
            Assert.Contains("\"productDioceseId\":5", body, StringComparison.Ordinal);
            Assert.Contains("\"productMainParishId\":40", body, StringComparison.Ordinal);
            Assert.Contains("\"parishName\":\"Mission\"", body, StringComparison.Ordinal);
        }

        /// <summary>
        /// One request the scripted handler saw.
        /// </summary>
        /// <param name="Method">The HTTP method.</param>
        /// <param name="Url">The absolute URL.</param>
        /// <param name="Authorization">The Authorization header, or an empty text.</param>
        /// <param name="Body">The request body text.</param>
        private sealed record SeenRequest(HttpMethod Method, string Url, string Authorization, string Body);

        /// <summary>
        /// An HTTP handler that answers from a queue and records every request.
        /// </summary>
        private sealed class ScriptedHandler: HttpMessageHandler
        {
            /// <summary>Gets the answers to give, in order.</summary>
            public Queue<(HttpStatusCode Status, string Body)> Responses { get; } = new();

            /// <summary>Gets the requests seen, in order.</summary>
            public List<SeenRequest> Requests { get; } = [];

            /// <summary>Records the request and answers from the queue.</summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The scripted answer.</returns>
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
                Requests.Add(new SeenRequest(request.Method, request.RequestUri!.ToString(), request.Headers.Authorization?.ToString() ?? string.Empty, body));
                var (status, text) = Responses.Dequeue();
                return new HttpResponseMessage(status) { Content = new StringContent(text, Encoding.UTF8, "application/json") };
            }
        }

        /// <summary>
        /// An HTTP client factory that hands out clients over the scripted handler.
        /// </summary>
        /// <param name="handler">The handler every client uses.</param>
        private sealed class ScriptedFactory(HttpMessageHandler handler): IHttpClientFactory
        {
            /// <summary>Creates a client over the scripted handler; the handler is not disposed with the client.</summary>
            /// <param name="name">The client name.</param>
            /// <returns>The client.</returns>
            public HttpClient CreateClient(string name)
            {
                return new HttpClient(handler, false);
            }
        }
    }
}
