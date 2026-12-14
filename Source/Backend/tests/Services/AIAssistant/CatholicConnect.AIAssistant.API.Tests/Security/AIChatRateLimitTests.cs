namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// Tests for the per-user rate limit of the portal chat (<see cref="AIChatRateLimit"/> and <see cref="AIChatSendLimiter"/>): the limiter itself (messages in flight and messages per minute), the
    /// partition (the user of the token, never a request value), the 429 answer in English or Spanish, the two policies run through the real rate limiting middleware, and that the two chat actions carry them.
    /// </summary>
    public class AIChatRateLimitTests
    {
        private static ClaimsPrincipal User(int userId)
        {
            return new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, userId.ToString(System.Globalization.CultureInfo.InvariantCulture))], "test"));
        }

        private static RequestDelegate Pipeline(AIChatSetting setting, RequestDelegate terminal)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(Options.Create(setting));
            services.AddAIChatRateLimit();
            var app = new ApplicationBuilder(services.BuildServiceProvider());
            app.UseRateLimiter();
            app.Run(terminal);
            return app.Build();
        }

        private static DefaultHttpContext Call(string policy, ClaimsPrincipal? user, string? acceptLanguage = null)
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            if (user is not null)
            {
                context.User = user;
            }

            if (acceptLanguage is not null)
            {
                context.Request.Headers.AcceptLanguage = acceptLanguage;
            }

            context.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(new EnableRateLimitingAttribute(policy)), "test"));
            return context;
        }

        private static string Body(DefaultHttpContext context)
        {
            context.Response.Body.Position = 0;
            return new StreamReader(context.Response.Body).ReadToEnd();
        }

        // ---- the limiter ----

        /// <summary>
        /// One message may be in flight per user: a second one is refused while the first is held and allowed again when it is released.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendLimiter_SecondMessageInFlight_IsRefusedUntilTheFirstEnds()
        {
            using var limiter = new AIChatSendLimiter(1, 100);

            var first = limiter.AttemptAcquire();
            var second = limiter.AttemptAcquire();
            var secondAsync = await limiter.AcquireAsync();
            first.Dispose();
            var third = limiter.AttemptAcquire();

            Assert.True(first.IsAcquired);
            Assert.False(second.IsAcquired);
            Assert.False(secondAsync.IsAcquired);
            Assert.True(third.IsAcquired);
            third.Dispose();
        }

        /// <summary>
        /// The number of messages per minute is limited too, and a message refused because another one is in flight does not use up a minute permit.
        /// </summary>
        [Fact]
        public void SendLimiter_PerMinuteLimit_CountsOnlyGrantedMessages()
        {
            using var limiter = new AIChatSendLimiter(1, 2);

            var first = limiter.AttemptAcquire();
            var refusedInFlight = limiter.AttemptAcquire();
            first.Dispose();
            var second = limiter.AttemptAcquire();
            second.Dispose();
            var refusedPerMinute = limiter.AttemptAcquire();

            Assert.True(first.IsAcquired);
            Assert.False(refusedInFlight.IsAcquired);
            Assert.True(second.IsAcquired);
            Assert.False(refusedPerMinute.IsAcquired);
        }

        /// <summary>
        /// A message refused by the per-minute limit gives its in-flight permit back, so the user is not locked out after the window passes.
        /// </summary>
        [Fact]
        public void SendLimiter_RefusedByTheMinuteLimit_ReleasesTheInFlightPermit()
        {
            using var limiter = new AIChatSendLimiter(2, 1);

            var first = limiter.AttemptAcquire();
            var refused = limiter.AttemptAcquire();
            var stats = limiter.GetStatistics();

            Assert.False(refused.IsAcquired);
            Assert.Equal(1, stats!.CurrentAvailablePermits);
            first.Dispose();
        }

        /// <summary>
        /// The lease carries no metadata, is idempotent to dispose and the limiter reports no idle time while a message is in flight.
        /// </summary>
        [Fact]
        public void SendLimiter_Lease_HasNoMetadataAndTheLimiterIsBusyWhileHeld()
        {
            using var limiter = new AIChatSendLimiter(1, 5);

            using var lease = limiter.AttemptAcquire();

            Assert.True(lease.IsAcquired);
            Assert.Empty(lease.MetadataNames);
            Assert.False(lease.TryGetMetadata("RETRY_AFTER", out object? value));
            Assert.Null(value);
            Assert.Null(limiter.IdleDuration);
            lease.Dispose();
        }

        // ---- the partition and the answer ----

        /// <summary>
        /// A signed-in call is counted under the user id of the token; two users have two partitions; a call with no user is counted under its client address and a call with no address under "unknown".
        /// </summary>
        [Fact]
        public void PartitionKey_UserOfTheToken_ElseTheClientAddress()
        {
            var seven = new DefaultHttpContext { User = User(7) };
            var eight = new DefaultHttpContext { User = User(8) };
            var anonymous = new DefaultHttpContext();
            var withAddress = new DefaultHttpContext();
            withAddress.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.9");

            Assert.Equal("user:7", AIChatRateLimit.PartitionKey(seven));
            Assert.Equal("user:8", AIChatRateLimit.PartitionKey(eight));
            Assert.Equal("client:unknown", AIChatRateLimit.PartitionKey(anonymous));
            Assert.Equal("client:203.0.113.9", AIChatRateLimit.PartitionKey(withAddress));
            Assert.Throws<ArgumentNullException>(() => AIChatRateLimit.PartitionKey(null!));
        }

        /// <summary>
        /// A client-sent header or query value cannot change the partition: only the verified user claim does.
        /// </summary>
        [Fact]
        public void PartitionKey_RequestValues_DoNotChangeThePartition()
        {
            var context = new DefaultHttpContext { User = User(7) };
            context.Request.Headers["X-Forwarded-For"] = "198.51.100.1";
            context.Request.Headers["UserId"] = "999";
            context.Request.QueryString = new QueryString("?userId=999");

            Assert.Equal("user:7", AIChatRateLimit.PartitionKey(context));
        }

        /// <summary>
        /// The registration sets the 429 status code and an answer; the answer is the ResultArgs envelope with the English text, or the Spanish one when the first language of the request is Spanish.
        /// </summary>
        /// <param name="acceptLanguage">The Accept-Language header, or null.</param>
        /// <param name="expected">The expected text.</param>
        /// <returns>A task that completes when the answer was written and read back.</returns>
        [Theory]
        [InlineData(null, AIChatMessages.TooManyRequestsEn)]
        [InlineData("en-US,en;q=0.9", AIChatMessages.TooManyRequestsEn)]
        [InlineData("es-MX,es;q=0.9", AIChatMessages.TooManyRequestsEs)]
        public async Task OnRejected_WritesTheEnvelopeInTheLanguageOfTheRequest(string? acceptLanguage, string expected)
        {
            var services = new ServiceCollection();
            services.AddSingleton(Options.Create(new AIChatSetting()));
            services.AddAIChatRateLimit();
            var options = services.BuildServiceProvider().GetRequiredService<IOptions<RateLimiterOptions>>().Value;
            using var limiter = new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = 1, QueueLimit = 0 });
            using var held = limiter.AttemptAcquire();
            using var refused = limiter.AttemptAcquire();
            var http = Call(AIChatRateLimit.SendPolicyName, User(7), acceptLanguage);

            await options.OnRejected!(new OnRejectedContext { HttpContext = http, Lease = refused }, CancellationToken.None);

            Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
            using var answer = System.Text.Json.JsonDocument.Parse(Body(http));
            Assert.Equal(StatusCodes.Status429TooManyRequests, answer.RootElement.GetProperty("statusCode").GetInt32());
            Assert.Equal(expected, answer.RootElement.GetProperty("statusMessage").GetString());
        }

        /// <summary>
        /// The registration refuses a null collection.
        /// </summary>
        [Fact]
        public void AddAIChatRateLimit_NullServices_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => AIChatRateLimit.AddAIChatRateLimit(null!));
        }

        // ---- the policies through the real middleware ----

        /// <summary>
        /// Through the rate limiting middleware: while one message of a user is being answered, a second message of the same user is refused with 429 and the message text in English or Spanish, another user
        /// is not affected, and the same user can send again when the first has its answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendPolicy_OneMessageInFlightPerUser_Gives429ForTheSecond()
        {
            var gate = new TaskCompletionSource();
            int reached = 0;
            var pipeline = Pipeline(new AIChatSetting(), async _ =>
            {
                Interlocked.Increment(ref reached);
                await gate.Task;
            });
            var first = Call(AIChatRateLimit.SendPolicyName, User(7));
            var firstRun = pipeline(first);
            var second = Call(AIChatRateLimit.SendPolicyName, User(7), "es");
            var otherUser = Call(AIChatRateLimit.SendPolicyName, User(8));
            var otherRun = pipeline(otherUser);

            await pipeline(second);
            Assert.Equal(StatusCodes.Status429TooManyRequests, second.Response.StatusCode);
            using (var answer = System.Text.Json.JsonDocument.Parse(Body(second)))
            {
                Assert.Equal(AIChatMessages.TooManyRequestsEs, answer.RootElement.GetProperty("statusMessage").GetString());
            }

            Assert.Equal(2, Volatile.Read(ref reached));
            gate.SetResult();
            await Task.WhenAll(firstRun, otherRun);
            var again = Call(AIChatRateLimit.SendPolicyName, User(7));
            await pipeline(again);

            Assert.Equal(StatusCodes.Status200OK, first.Response.StatusCode);
            Assert.Equal(StatusCodes.Status200OK, otherUser.Response.StatusCode);
            Assert.Equal(StatusCodes.Status200OK, again.Response.StatusCode);
        }

        /// <summary>
        /// The number of messages per minute is limited per user: with a limit of three the fourth message of a user is refused, while another user still sends.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendPolicy_MessagesPerMinute_Gives429AfterTheLimit()
        {
            var pipeline = Pipeline(new AIChatSetting { SendsPerMinutePerUser = 3 }, _ => Task.CompletedTask);
            var results = new List<int>();
            for (int index = 0; index < 4; index++)
            {
                var context = Call(AIChatRateLimit.SendPolicyName, User(7));
                await pipeline(context);
                results.Add(context.Response.StatusCode);
            }

            var other = Call(AIChatRateLimit.SendPolicyName, User(8));
            await pipeline(other);

            Assert.Equal([200, 200, 200, 429], results);
            Assert.Equal(StatusCodes.Status200OK, other.Response.StatusCode);
        }

        /// <summary>
        /// The number of conversations started per minute is limited per user; the two policies count separately.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StartPolicy_ConversationsPerMinute_Gives429AfterTheLimitAndIsSeparateFromSend()
        {
            var pipeline = Pipeline(new AIChatSetting { ConversationStartsPerMinutePerUser = 2 }, _ => Task.CompletedTask);
            var results = new List<int>();
            for (int index = 0; index < 3; index++)
            {
                var context = Call(AIChatRateLimit.StartPolicyName, User(7));
                await pipeline(context);
                results.Add(context.Response.StatusCode);
            }

            var send = Call(AIChatRateLimit.SendPolicyName, User(7));
            await pipeline(send);

            Assert.Equal([200, 200, 429], results);
            Assert.Equal(StatusCodes.Status200OK, send.Response.StatusCode);
        }

        // ---- the actions carry the policies ----

        /// <summary>
        /// SendAIChatMessage carries the send policy and StartAIChatConversation the start policy; no other chat action is limited by name (the reads are cheap and not provider calls).
        /// </summary>
        [Fact]
        public void ChatController_TheTwoProviderActions_CarryTheirPolicy()
        {
            Assert.Equal(AIChatRateLimit.SendPolicyName, typeof(AIChatController).GetMethod(nameof(AIChatController.SendAIChatMessage))!.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName);
            Assert.Equal(AIChatRateLimit.StartPolicyName, typeof(AIChatController).GetMethod(nameof(AIChatController.StartAIChatConversation))!.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName);
            Assert.Null(typeof(AIChatController).GetMethod(nameof(AIChatController.GetAIChatConversationList))!.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName);
            Assert.Null(typeof(AIChatController).GetMethod(nameof(AIChatController.GetAIChatConversationById))!.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName);
        }
    }
}
