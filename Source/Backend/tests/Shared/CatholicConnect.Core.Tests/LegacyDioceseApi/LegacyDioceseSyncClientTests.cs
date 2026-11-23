namespace CatholicConnect.Core.Tests.LegacyDioceseApi
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseSyncClient"/> (owner decisions O16 and O17): the address and body of each sync call (create, update, user, delete), the sync token (signed with the legacy
    /// key, claim CatholicConnectSync = "true", UserId "0", no DioceseID), the ids read from the answer whatever their case, no call without settings,
    /// every failure (error status, incomplete answer, unreachable host, timeout) answered with null / false, and the password never written to the log.
    /// </summary>
    public sealed class LegacyDioceseSyncClientTests: IDisposable
    {
        private const string Key = "legacy-test-sync-signing-key-of-at-least-32-chars";
        private const string SharedKey = "legacy-test-shared-key-that-the-sync-never-uses";
        private readonly RecordingHandler _handler = new();
        private readonly CapturingLogger<LegacyDioceseSyncClient> _logger = new();

        /// <summary>Disposes the recording handler.</summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        private LegacyDioceseSyncClient Client(string baseUrl = "http://legacy.test", string key = Key)
        {
            var setting = new LegacyDioceseApiSetting { BaseUrl = baseUrl, SigningKey = SharedKey, SyncSigningKey = key, TokenMinutes = 5, SyncTimeoutSeconds = 5 };
            return new LegacyDioceseSyncClient(new HttpClient(_handler), Options.Create(setting), _logger);
        }

        private static LegacyDioceseCreateRequest DioceseRequest()
        {
            return new LegacyDioceseCreateRequest { Name = "E2E Diocese", AdminFirstName = "Ada", AdminLastName = "Admin", AdminEmail = "ada@e2e.local", Password = "Secret1!Value" };
        }

        [Fact]
        public async Task CreateDioceseAsync_Success_PostsTheBodyWithASyncTokenAndReadsTheIds()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"statusCode\":200,\"resultData\":{\"legacyDioceseId\":201,\"legacyUserId\":637,\"legacyUserRowId\":4410}}");

            var link = await Client().CreateDioceseAsync(DioceseRequest());

            Assert.NotNull(link);
            Assert.Equal(201, link.LegacyDioceseId);
            Assert.Equal(637, link.LegacySiteLoginId);
            Assert.Equal(4410, link.LegacyUserId);
            var request = Assert.Single(_handler.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("http://legacy.test/api/v1/CatholicConnectSync/CreateDiocese", request.Uri);
            using var body = JsonDocument.Parse(request.Body);
            Assert.Equal("E2E Diocese", body.RootElement.GetProperty("name").GetString());
            Assert.Equal("ada@e2e.local", body.RootElement.GetProperty("adminEmail").GetString());
            Assert.Equal("Secret1!Value", body.RootElement.GetProperty("password").GetString());
            Assert.Equal("Bearer", request.Scheme);
        }

        [Fact]
        public async Task SyncToken_IsSignedWithTheLegacyKeyAndCarriesOnlyTheSyncClaims()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":{}}");

            _ = await Client().DeleteDioceseAsync(201);

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(Assert.Single(_handler.Requests).Token, new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(Key)),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero
            });
            Assert.True(result.IsValid);
            Assert.Equal("true", result.ClaimsIdentity.FindFirst("CatholicConnectSync")?.Value);
            Assert.Equal("0", result.ClaimsIdentity.FindFirst("UserId")?.Value);
            Assert.Null(result.ClaimsIdentity.FindFirst("DioceseID"));
            Assert.Null(result.ClaimsIdentity.FindFirst("SiteLoginID"));
        }

        [Fact]
        public async Task SyncToken_IsNeverSignedWithTheSharedKey()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":{}}");

            _ = await Client().DeleteDioceseAsync(201);

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(Assert.Single(_handler.Requests).Token, new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(SharedKey)),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero
            });
            Assert.False(result.IsValid);
        }

        [Fact]
        public void IsConfigured_SharedKeyWithoutTheSyncKey_IsFalse()
        {
            var setting = new LegacyDioceseApiSetting { BaseUrl = "http://legacy.test", SigningKey = SharedKey };

            Assert.False(new LegacyDioceseSyncClient(new HttpClient(_handler), Options.Create(setting), _logger).IsConfigured);
        }

        [Fact]
        public async Task CreateDioceseAsync_PascalCaseAnswer_ReadsTheIds()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"ResultData\":{\"LegacyDioceseId\":5,\"LegacyUserId\":6}}");

            var link = await Client().CreateDioceseAsync(DioceseRequest());

            Assert.Equal(5, link?.LegacyDioceseId);
            Assert.Equal(6, link?.LegacySiteLoginId);
            Assert.Equal(0, link?.LegacyUserId);
        }

        [Fact]
        public async Task UpdateDioceseAsync_Success_PostsTheValuesAndTheClosedState()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":null}");

            Assert.True(await Client().UpdateDioceseAsync(new LegacyDioceseUpdateRequest { LegacyDioceseId = 201, Name = "E2E Diocese", City = "Town", IsClosed = true }));

            var request = Assert.Single(_handler.Requests);
            Assert.Equal("http://legacy.test/api/v1/CatholicConnectSync/UpdateDiocese", request.Uri);
            using var body = JsonDocument.Parse(request.Body);
            Assert.Equal(201, body.RootElement.GetProperty("legacyDioceseId").GetInt32());
            Assert.Equal("E2E Diocese", body.RootElement.GetProperty("name").GetString());
            Assert.True(body.RootElement.GetProperty("isClosed").GetBoolean());
        }

        [Fact]
        public async Task UpdateParishAsync_Success_PostsBothLegacyIdsAndTheValues()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":null}");

            Assert.True(await Client().UpdateParishAsync(new LegacyParishUpdateRequest { LegacyDioceseId = 201, LegacyParishId = -22990, Name = "St. Mary", Code = "P1" }));

            var request = Assert.Single(_handler.Requests);
            Assert.Equal("http://legacy.test/api/v1/CatholicConnectSync/UpdateParish", request.Uri);
            using var body = JsonDocument.Parse(request.Body);
            Assert.Equal(-22990, body.RootElement.GetProperty("legacyParishId").GetInt32());
            Assert.Equal(201, body.RootElement.GetProperty("legacyDioceseId").GetInt32());
            Assert.Equal("P1", body.RootElement.GetProperty("code").GetString());
        }

        [Fact]
        public async Task SyncUserAsync_Success_PostsTheAccountAndReadsTheLogin()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":{\"legacySiteLoginId\":812,\"legacyUserId\":4411,\"outcome\":1}}");

            var link = await Client().SyncUserAsync(new LegacyUserSyncRequest { LegacyDioceseId = 201, LegacySiteLoginId = 0, FirstName = "Bea", LastName = "Brown", Email = "bea@e2e.local" });

            Assert.Equal(812, link?.LegacySiteLoginId);
            Assert.Equal(4411, link?.LegacyUserId);
            var request = Assert.Single(_handler.Requests);
            Assert.Equal("http://legacy.test/api/v1/CatholicConnectSync/SyncUser", request.Uri);
            using var body = JsonDocument.Parse(request.Body);
            Assert.Equal("bea@e2e.local", body.RootElement.GetProperty("email").GetString());
            Assert.Equal(0, body.RootElement.GetProperty("legacySiteLoginId").GetInt32());
            Assert.False(body.RootElement.GetProperty("reEnable").GetBoolean());
            Assert.False(body.RootElement.TryGetProperty("password", out _));
        }

        [Theory]
        [InlineData("{\"resultData\":{\"legacyUserId\":4411}}")]
        [InlineData("{\"resultData\":{\"legacySiteLoginId\":0}}")]
        public async Task SyncUserAsync_AnswerWithoutLogin_ReturnsNull(string answer)
        {
            _handler.Answer = (HttpStatusCode.OK, answer);

            Assert.Null(await Client().SyncUserAsync(new LegacyUserSyncRequest { LegacyDioceseId = 201, Email = "bea@e2e.local" }));
        }

        [Fact]
        public async Task DisableUserAsync_Success_PostsTheLegacyDioceseAndLogin()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":null}");

            Assert.True(await Client().DisableUserAsync(201, 812));
            var request = Assert.Single(_handler.Requests);
            Assert.Equal("http://legacy.test/api/v1/CatholicConnectSync/DisableUser", request.Uri);
            Assert.Equal("{\"legacyDioceseId\":201,\"legacySiteLoginId\":812}", request.Body);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.NotFound)]
        [InlineData(HttpStatusCode.Conflict)]
        public async Task NewCalls_Refused_ReturnFalseOrARefusedLogin(HttpStatusCode status)
        {
            _handler.Answer = (status, "{}");

            Assert.False(await Client().UpdateDioceseAsync(new LegacyDioceseUpdateRequest { LegacyDioceseId = 1, Name = "D" }));
            Assert.False(await Client().UpdateParishAsync(new LegacyParishUpdateRequest { LegacyDioceseId = 1, LegacyParishId = -2, Name = "P" }));
            var link = await Client().SyncUserAsync(new LegacyUserSyncRequest { LegacyDioceseId = 1, Email = "a@b.c" });
            Assert.NotNull(link);
            Assert.Equal(0, link.LegacySiteLoginId);
            Assert.False(await Client().DisableUserAsync(1, 2));
        }

        [Fact]
        public async Task SyncUserAsync_ServerError_ReturnsNullSoTheCallerMayKeepItsLogin()
        {
            _handler.Answer = (HttpStatusCode.InternalServerError, "{}");

            Assert.Null(await Client().SyncUserAsync(new LegacyUserSyncRequest { LegacyDioceseId = 1, Email = "a@b.c" }));
        }

        [Fact]
        public async Task CreateDioceseAsync_AnswerWithoutIds_ReturnsNull()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":{\"legacyDioceseId\":5}}");

            Assert.Null(await Client().CreateDioceseAsync(DioceseRequest()));
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.Conflict)]
        [InlineData(HttpStatusCode.InternalServerError)]
        public async Task EveryCall_ErrorStatus_ReturnsNullOrFalseAndLogsWithoutThePassword(HttpStatusCode status)
        {
            _handler.Answer = (status, "{\"statusMessage\":\"refused\"}");

            Assert.Null(await Client().CreateDioceseAsync(DioceseRequest()));
            Assert.False(await Client().DeleteDioceseAsync(1));
            Assert.Null(await Client().CreateParishAsync(new LegacyParishCreateRequest { LegacyDioceseId = 1, Name = "P" }));
            Assert.False(await Client().DeleteParishAsync(1, -2));
            Assert.Equal(4, _logger.Entries.Count(entry => entry.Level == LogLevel.Warning));
            Assert.DoesNotContain(_logger.Entries, entry => entry.Message.Contains("Secret1!Value", StringComparison.Ordinal));
        }

        [Fact]
        public async Task EveryCall_HostUnreachable_ReturnsNullOrFalse()
        {
            _handler.Failure = new HttpRequestException("unreachable");

            Assert.Null(await Client().CreateDioceseAsync(DioceseRequest()));
            Assert.False(await Client().DeleteParishAsync(1, -2));
            Assert.DoesNotContain(_logger.Entries, entry => entry.Message.Contains("Secret1!Value", StringComparison.Ordinal));
        }

        [Fact]
        public async Task CreateParishAsync_Timeout_ReturnsNull()
        {
            _handler.Failure = new TaskCanceledException("timeout");

            Assert.Null(await Client().CreateParishAsync(new LegacyParishCreateRequest { LegacyDioceseId = 1, Name = "P" }));
        }

        [Fact]
        public async Task CreateParishAsync_Success_PostsTheParishAndReadsTheNegativeId()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":{\"legacyParishId\":-22990,\"isCreated\":true}}");

            int? id = await Client().CreateParishAsync(new LegacyParishCreateRequest { LegacyDioceseId = 201, Name = "E2E Parish", Code = "P1", State = "DE" });

            Assert.Equal(-22990, id);
            var request = Assert.Single(_handler.Requests);
            Assert.Equal("http://legacy.test/api/v1/CatholicConnectSync/CreateParish", request.Uri);
            using var body = JsonDocument.Parse(request.Body);
            Assert.Equal(201, body.RootElement.GetProperty("legacyDioceseId").GetInt32());
            Assert.False(body.RootElement.TryGetProperty("dioceseId", out _));
        }

        [Fact]
        public async Task DeleteParishAsync_Success_PostsBothLegacyIds()
        {
            _handler.Answer = (HttpStatusCode.OK, "{\"resultData\":null}");

            Assert.True(await Client().DeleteParishAsync(201, -22990));
            var request = Assert.Single(_handler.Requests);
            Assert.Equal("http://legacy.test/api/v1/CatholicConnectSync/DeleteParish", request.Uri);
            Assert.Equal("{\"legacyDioceseId\":201,\"legacyParishId\":-22990}", request.Body);
        }

        [Theory]
        [InlineData("", Key)]
        [InlineData("<set-at-deployment>", Key)]
        [InlineData("ftp://legacy.test", Key)]
        [InlineData("http://legacy.test", "")]
        public async Task EveryCall_NotConfigured_MakesNoCall(string baseUrl, string key)
        {
            var client = Client(baseUrl, key);

            Assert.False(client.IsConfigured);
            Assert.Null(await client.CreateDioceseAsync(DioceseRequest()));
            Assert.False(await client.DeleteDioceseAsync(1));
            Assert.False(await client.UpdateDioceseAsync(new LegacyDioceseUpdateRequest { LegacyDioceseId = 1 }));
            Assert.False(await client.UpdateParishAsync(new LegacyParishUpdateRequest { LegacyDioceseId = 1, LegacyParishId = -2 }));
            Assert.Null(await client.SyncUserAsync(new LegacyUserSyncRequest { LegacyDioceseId = 1 }));
            Assert.False(await client.DisableUserAsync(1, 2));
            Assert.Empty(_handler.Requests);
        }

        [Fact]
        public void IsConfigured_HttpsAddressAndKey_IsTrue()
        {
            Assert.True(Client("https://legacy.test").IsConfigured);
        }

        [Fact]
        public void AddLegacyDioceseSyncSetup_RegistersTheClientAndBindsTheSection()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["LegacyDioceseApi:BaseUrl"] = "http://legacy.test", ["LegacyDioceseApi:SyncTimeoutSeconds"] = "7" }).Build();
            var services = new ServiceCollection().AddLogging();

            services.AddLegacyDioceseSyncSetup(configuration);
            using var provider = services.BuildServiceProvider();

            Assert.IsType<LegacyDioceseSyncClient>(provider.GetRequiredService<ILegacyDioceseSyncClient>());
            Assert.Equal(7, provider.GetRequiredService<IOptions<LegacyDioceseApiSetting>>().Value.SyncTimeoutSeconds);
        }

        /// <summary>
        /// One request seen by <see cref="RecordingHandler"/>.
        /// </summary>
        /// <param name="Method">The HTTP method.</param>
        /// <param name="Uri">The absolute address.</param>
        /// <param name="Scheme">The authorization scheme.</param>
        /// <param name="Token">The bearer token.</param>
        /// <param name="Body">The body text.</param>
        private sealed record SeenRequest(HttpMethod Method, string Uri, string? Scheme, string Token, string Body);

        /// <summary>
        /// HTTP handler that records every request and answers the configured status and body, or throws the configured failure.
        /// </summary>
        private sealed class RecordingHandler: HttpMessageHandler
        {
            /// <summary>Gets the requests seen, oldest first.</summary>
            public List<SeenRequest> Requests { get; } = [];

            /// <summary>Gets or sets the status and body of every answer.</summary>
            public (HttpStatusCode Status, string Body) Answer { get; set; } = (HttpStatusCode.OK, "{}");

            /// <summary>Gets or sets an exception thrown instead of answering.</summary>
            public Exception? Failure { get; set; }

            /// <summary>Records the request and answers, or throws the failure.</summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">Cancels the call.</param>
            /// <returns>The answer.</returns>
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
                Requests.Add(new SeenRequest(request.Method, request.RequestUri?.ToString() ?? string.Empty, request.Headers.Authorization?.Scheme, request.Headers.Authorization?.Parameter ?? string.Empty, body));
                if (Failure is not null)
                {
                    throw Failure;
                }

                return new HttpResponseMessage(Answer.Status) { Content = new StringContent(Answer.Body, Encoding.UTF8, "application/json") };
            }
        }
    }
}
