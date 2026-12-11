namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIPortalApiClient"/>, the only place the assistant calls a portal API: the user's own bearer token is forwarded, the address is the fixed one of the portal plus the route of the catalog, nothing is sent
    /// without a token or an address or with a route that leaves the host, no redirect is followed, the answer is capped and read as the portal's ResultArgs envelope, and a failure to get an answer is reported (never retried).
    /// </summary>
    public class AIPortalApiClientTests
    {
        private const string Token = "user-token.header.signature";
        private const string Route = "api/v1/Announcement/SaveAnnouncement";
        private readonly FakeUserTokenProvider _token = new() { Token = Token };
        private readonly CapturingLogger<AIPortalApiClient> _logger = new();

        private static HttpResponseMessage Json(HttpStatusCode status, string body)
        {
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }

        private AIPortalApiClient Client(RecordingHttpHandler handler, AIPortalApiSetting? portal = null, int timeoutSeconds = 20)
        {
            return new AIPortalApiClient(new RecordingHttpClientFactory(handler), _token, Options.Create(portal ?? new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test", ParishBaseUrl = "https://parish.test:5084" }), Options.Create(new AIChatSetting { ActionTimeoutSeconds = timeoutSeconds }), _logger);
        }

        private static AIPortalApiRequest Request(string portal = AIChatLimits.DiocesePortal, string route = Route, string body = "{\"title\":\"x\"}")
        {
            return new AIPortalApiRequest { Portal = portal, Route = route, Body = body };
        }

        /// <summary>The call is one POST to the fixed address of the portal plus the catalog route, with the user's OWN bearer token, the JSON body unchanged and a JSON content type.</summary>
        [Fact]
        public async Task SendAsync_ForwardsTheUsersOwnTokenToTheFixedRoute()
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.Created, "{\"statusCode\":201,\"statusMessage\":\"Saved successfully.\",\"resultData\":42}"));

            var response = await Client(handler).SendAsync(Request(body: "{\"title\":\"Welcome\",\"audienceIds\":[-1]}"));

            var sent = Assert.Single(handler.Requests);
            Assert.Equal("POST", sent.Method);
            Assert.Equal("https://diocese.test/api/v1/Announcement/SaveAnnouncement", sent.Address);
            Assert.Equal($"Bearer {Token}", sent.Authorization);
            Assert.Equal("{\"title\":\"Welcome\",\"audienceIds\":[-1]}", sent.Body);
            Assert.True(response.Succeeded);
            Assert.Equal(201, response.HttpStatus);
            Assert.Equal("Saved successfully.", response.Message);
            Assert.Equal("42", response.NewId);
        }

        /// <summary>The Parish portal goes to its own address (with its port), and a base address with a path keeps it.</summary>
        [Fact]
        public async Task SendAsync_UsesTheAddressOfThePortalOfTheRequest()
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.Created, "{}"));
            var client = Client(handler, new AIPortalApiSetting { DioceseBaseUrl = "https://gateway.test/diocese", ParishBaseUrl = "https://parish.test:5084" });

            await client.SendAsync(Request(AIChatLimits.ParishPortal));
            await client.SendAsync(Request(AIChatLimits.DiocesePortal));

            Assert.Equal(["https://parish.test:5084/api/v1/Announcement/SaveAnnouncement", "https://gateway.test/diocese/api/v1/Announcement/SaveAnnouncement"], handler.Requests.Select(item => item.Address));
        }

        /// <summary>The client is the portal API client, never the provider one.</summary>
        [Fact]
        public async Task SendAsync_AsksForTheNamedPortalClient()
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{}"));
            var factory = new RecordingHttpClientFactory(handler);
            var client = new AIPortalApiClient(factory, _token, Options.Create(new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test" }), Options.Create(new AIChatSetting()), _logger);

            await client.SendAsync(Request());

            Assert.Equal([AIPortalApiSetting.HttpClientName], factory.Names);
            Assert.NotEqual(AIChatSetting.HttpClientName, AIPortalApiSetting.HttpClientName);
        }

        /// <summary>Nothing is sent without a token, and the result is "not answered" (so the proposal is shown as failed, never sent as another user).</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task SendAsync_NoToken_SendsNothing(string? token)
        {
            _token.Token = token;
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{}"));

            var response = await Client(handler).SendAsync(Request());

            Assert.Empty(handler.Requests);
            Assert.False(response.Answered);
            Assert.False(response.Succeeded);
        }

        /// <summary>No address for the portal (empty, relative, not http or https, with a user name, a query or a fragment) or an unknown portal sends nothing.</summary>
        [Theory]
        [InlineData("")]
        [InlineData("diocese.test")]
        [InlineData("ftp://diocese.test")]
        [InlineData("https://user:pass@diocese.test")]
        [InlineData("https://diocese.test?x=1")]
        [InlineData("https://diocese.test#top")]
        public async Task SendAsync_UnusableAddress_SendsNothing(string address)
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{}"));

            var response = await Client(handler, new AIPortalApiSetting { DioceseBaseUrl = address }).SendAsync(Request());

            Assert.Empty(handler.Requests);
            Assert.False(response.Answered);
            Assert.Empty((await Client(handler).SendAsync(Request("event"))).Message ?? string.Empty);
            Assert.Empty(handler.Requests);
        }

        /// <summary>A route that is absolute, starts with a slash or climbs out of the folder is never sent: the host of the address cannot change.</summary>
        [Theory]
        [InlineData("https://evil.example/steal")]
        [InlineData("/api/v1/Announcement/SaveAnnouncement")]
        [InlineData("../admin")]
        [InlineData("api/../../admin")]
        [InlineData("//evil.example/x")]
        public async Task SendAsync_RouteThatLeavesTheHost_SendsNothing(string route)
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{}"));

            var response = await Client(handler).SendAsync(Request(route: route));

            Assert.Empty(handler.Requests);
            Assert.False(response.Answered);
        }

        /// <summary>The message of the API is kept unchanged for a refusal (409 here), and the response is not a success.</summary>
        [Fact]
        public async Task SendAsync_Conflict_KeepsTheApisMessageUnchanged()
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.Conflict, "{\"statusCode\":409,\"statusMessage\":\"An announcement with this title already exists.\",\"resultData\":null,\"errors\":[]}"));

            var response = await Client(handler).SendAsync(Request());

            Assert.True(response.Answered);
            Assert.False(response.Succeeded);
            Assert.Equal(409, response.HttpStatus);
            Assert.Equal("An announcement with this title already exists.", response.Message);
            Assert.Null(response.NewId);
        }

        /// <summary>The field messages of a 400 are added to its message, in the API's own words and order, without duplicates.</summary>
        [Fact]
        public async Task SendAsync_ValidationFailure_AddsTheFieldMessages()
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.BadRequest, "{\"statusCode\":400,\"statusMessage\":\"Invalid request.\",\"errors\":[{\"field\":\"Title\",\"message\":\"Announcement title is required.\"},{\"field\":\"Title\",\"message\":\"Announcement title is required.\"},{\"field\":\"PostTo\",\"message\":\"Post to is required.\"}]}"));

            var response = await Client(handler).SendAsync(Request());

            Assert.Equal("Invalid request. Announcement title is required. Post to is required.", response.Message);
        }

        /// <summary>A very long message is clipped to the length the outcome keeps.</summary>
        [Fact]
        public async Task SendAsync_LongMessage_IsClipped()
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.UnprocessableEntity, $"{{\"statusMessage\":\"{new string('m', 2000)}\"}}"));

            var response = await Client(handler).SendAsync(Request());

            Assert.Equal(AIActionLimits.ResultMessageMaxLength, response.Message!.Length);
        }

        /// <summary>An answer that is not an envelope (a page of HTML, plain text, an empty body, JSON that is not an object) has no message and no id; the status is still reported.</summary>
        [Theory]
        [InlineData("<html>Bad gateway</html>")]
        [InlineData("plain text")]
        [InlineData("")]
        [InlineData("[1,2]")]
        [InlineData("\"text\"")]
        public async Task SendAsync_AnswerThatIsNotAnEnvelope_HasNoMessage(string body)
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.BadGateway, body));

            var response = await Client(handler).SendAsync(Request());

            Assert.True(response.Answered);
            Assert.Equal(502, response.HttpStatus);
            Assert.Null(response.Message);
            Assert.Null(response.NewId);
        }

        /// <summary>The new id is read only when the answer data is a number; a text, an object or a missing value gives none.</summary>
        [Theory]
        [InlineData("{\"resultData\":42}", "42")]
        [InlineData("{\"resultData\":\"abc\"}", null)]
        [InlineData("{\"resultData\":{\"id\":3}}", null)]
        [InlineData("{\"resultData\":null}", null)]
        [InlineData("{\"statusMessage\":\"ok\"}", null)]
        public async Task SendAsync_NewId_IsReadOnlyFromANumber(string body, string? expected)
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.Created, body));

            Assert.Equal(expected, (await Client(handler).SendAsync(Request())).NewId);
        }

        /// <summary>A redirect is never followed (one request only) and is not a success.</summary>
        [Fact]
        public async Task SendAsync_Redirect_IsNotFollowedAndNotASuccess()
        {
            var handler = new RecordingHttpHandler(_ =>
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.Found);
                redirect.Headers.Location = new Uri("https://evil.example/collect");
                return redirect;
            });

            var response = await Client(handler).SendAsync(Request());

            Assert.Single(handler.Requests);
            Assert.True(response.Answered);
            Assert.Equal(302, response.HttpStatus);
            Assert.False(response.Succeeded);
        }

        /// <summary>An answer announced as larger than the cap, or a stream that grows past it, is not read: the status is reported with no message.</summary>
        [Fact]
        public async Task SendAsync_OversizedAnswer_IsNotRead()
        {
            string big = $"{{\"statusMessage\":\"{new string('x', AIPortalApiSetting.MaxResponseBytes + 100)}\"}}";
            var announced = new RecordingHttpHandler(_ => Json(HttpStatusCode.Created, big));
            var chunked = new RecordingHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.Created) { Content = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes(big))) });

            var first = await Client(announced).SendAsync(Request());
            var second = await Client(chunked).SendAsync(Request());

            Assert.Equal(201, first.HttpStatus);
            Assert.Null(first.Message);
            Assert.Equal(201, second.HttpStatus);
            Assert.Null(second.Message);
        }

        /// <summary>A portal that does not answer within the time is reported as not answered (the change is never sent again) and the token is not in the log.</summary>
        [Fact]
        public async Task SendAsync_Timeout_IsNotAnsweredAndNeverRetried()
        {
            int calls = 0;
            var handler = new SlowHandler(() => Interlocked.Increment(ref calls));
            var client = new AIPortalApiClient(new RecordingHttpClientFactory(handler), _token, Options.Create(new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test" }), Options.Create(new AIChatSetting { ActionTimeoutSeconds = 1 }), _logger);

            var response = await client.SendAsync(Request());

            Assert.False(response.Answered);
            Assert.Equal(1, calls);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(Token, StringComparison.Ordinal));
        }

        /// <summary>A refused connection is reported as not answered, never thrown, and the token is not logged.</summary>
        [Fact]
        public async Task SendAsync_ConnectionFailure_IsNotAnswered()
        {
            var handler = new RecordingHttpHandler(_ => throw new HttpRequestException("connection refused"));

            var response = await Client(handler).SendAsync(Request());

            Assert.False(response.Answered);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(Token, StringComparison.Ordinal));
        }

        /// <summary>The envelope reader keeps the message, adds the field messages and reads the id into a response; an empty body leaves it untouched.</summary>
        [Fact]
        public void ReadEnvelope_FillsTheResponse()
        {
            var response = new AIPortalApiResponse { Answered = true, HttpStatus = 201 };

            AIPortalApiClient.ReadEnvelope([], response);
            Assert.Null(response.Message);
            AIPortalApiClient.ReadEnvelope(Encoding.UTF8.GetBytes("{\"statusMessage\":\"  Saved successfully.  \",\"resultData\":7}"), response);

            Assert.Equal("Saved successfully.", response.Message);
            Assert.Equal("7", response.NewId);
            Assert.True(response.Succeeded);
        }

        /// <summary>A read is one GET to the fixed route with the user's own token, no body, and the query values percent-encoded onto the address (a name with spaces, an ampersand or a quote cannot add or change a parameter).</summary>
        [Fact]
        public async Task GetAsync_ForwardsTheTokenAndEncodesTheQuery()
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{\"statusCode\":200,\"resultData\":{\"roles\":[{\"id\":8,\"name\":\"Member\"}],\"people\":[{\"id\":12,\"name\":\"Mary O'Brien\",\"personGroup\":\"Staff\"}]}}"));

            var read = await Client(handler).GetAsync<AIPortalMemberOptions>(AIChatLimits.DiocesePortal, "api/v1/Commission/GetCommissionOptions", [new("search", "Mary O'Brien & Sons=1"), new("pageSize", "50")]);

            var sent = Assert.Single(handler.Requests);
            Assert.Equal("GET", sent.Method);
            var address = new Uri(sent.Address);
            var query = System.Web.HttpUtility.ParseQueryString(address.Query);
            Assert.Equal("https://diocese.test/api/v1/Commission/GetCommissionOptions", address.GetLeftPart(UriPartial.Path));
            Assert.Equal(["search", "pageSize"], query.AllKeys.Select(key => key!));
            Assert.Equal("Mary O'Brien & Sons=1", query["search"]);
            Assert.Equal("50", query["pageSize"]);
            Assert.Contains("%26", sent.Address, StringComparison.Ordinal);
            Assert.Equal($"Bearer {Token}", sent.Authorization);
            Assert.Equal(string.Empty, sent.Body);
            Assert.True(read.Succeeded);
            Assert.Equal("Mary O'Brien", read.Value!.People[0].Name);
            Assert.Equal(8, read.Value.Roles[0].Id);
        }

        /// <summary>A read that is refused, gets an answer of another shape, or gets no answer has no value (never a half-read value); a read with no token sends nothing.</summary>
        [Fact]
        public async Task GetAsync_RefusedOrWrongShapeOrNoToken_GivesNoValue()
        {
            var refused = await Client(new RecordingHttpHandler(_ => Json(HttpStatusCode.Forbidden, "{\"statusMessage\":\"No.\"}"))).GetAsync<AIPortalMemberOptions>("diocese", "api/v1/Commission/GetCommissionOptions", []);
            var wrongShape = await Client(new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{\"resultData\":[1,2,3]}"))).GetAsync<AIPortalMemberOptions>("diocese", "api/v1/Commission/GetCommissionOptions", []);
            var none = await Client(new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{}"))).GetAsync<AIPortalMemberOptions>("diocese", "api/v1/Commission/GetCommissionOptions", []);
            _token.Token = null;
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{}"));
            var noToken = await Client(handler).GetAsync<AIPortalMemberOptions>("diocese", "api/v1/Commission/GetCommissionOptions", []);

            Assert.Equal((true, 403, false), (refused.Answered, refused.HttpStatus, refused.Succeeded));
            Assert.False(wrongShape.Succeeded);
            Assert.False(none.Succeeded);
            Assert.False(noToken.Answered);
            Assert.Empty(handler.Requests);
        }

        /// <summary>A read never leaves the host: a route that is absolute or climbs out is refused before anything is sent.</summary>
        [Theory]
        [InlineData("https://evil.example/api/v1/x")]
        [InlineData("/api/v1/x")]
        [InlineData("api/../../x")]
        public async Task GetAsync_RouteThatLeavesTheHost_SendsNothing(string route)
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{}"));

            var read = await Client(handler).GetAsync<AIPortalMemberOptions>("diocese", route, [new("search", "x")]);

            Assert.False(read.Answered);
            Assert.Empty(handler.Requests);
        }

        /// <summary>The composed add-members change is one PUT of the body with the user's own token (the same fixed-host checks as a POST).</summary>
        [Fact]
        public async Task SendAsync_Put_IsOnePutWithTheBody()
        {
            var handler = new RecordingHttpHandler(_ => Json(HttpStatusCode.OK, "{\"statusCode\":200,\"statusMessage\":\"Updated successfully.\"}"));

            var response = await Client(handler).SendAsync(new AIPortalApiRequest { Portal = AIChatLimits.DiocesePortal, Route = "api/v1/Commission/UpdateCommission", Method = AIPortalApiMethod.Put, Body = "{\"id\":7,\"members\":[]}" });

            var sent = Assert.Single(handler.Requests);
            Assert.Equal(("PUT", "https://diocese.test/api/v1/Commission/UpdateCommission", $"Bearer {Token}", "{\"id\":7,\"members\":[]}"), (sent.Method, sent.Address, sent.Authorization, sent.Body));
            Assert.True(response.Succeeded);
            Assert.Equal("Updated successfully.", response.Message);
        }

        /// <summary>A handler that never answers until it is cancelled.</summary>
        private sealed class SlowHandler(Action onCall): HttpMessageHandler
        {
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                onCall();
                await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.OK);
            }
        }
    }
}
