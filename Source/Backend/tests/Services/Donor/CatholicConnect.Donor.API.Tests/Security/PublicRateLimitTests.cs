namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="PublicRateLimit"/> (phase 8 security review): the client address a call is counted under, the permit limits from the settings,
    /// the 429 registration, the policy each anonymous credential or share-link endpoint carries, and the signed payment callback left unlimited.
    /// </summary>
    public class PublicRateLimitTests
    {
        /// <summary>The default credential limit the tests read against.</summary>
        private const int DefaultLimit = 20;

        /// <summary>Builds an in-memory configuration from the given pairs.</summary>
        /// <param name="pairs">The setting names and values.</param>
        /// <returns>The configuration.</returns>
        private static IConfiguration Settings(params (string Key, string Value)[] pairs)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(pairs.ToDictionary(p => p.Key, p => (string?)p.Value)).Build();
        }

        /// <summary>Reads the rate-limit attribute of a controller (action null) or of one of its actions.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action name, or null for the class.</param>
        /// <returns>The attribute, or null.</returns>
        private static EnableRateLimitingAttribute? Attribute(Type controller, string? action)
        {
            return action is null
                ? controller.GetCustomAttribute<EnableRateLimitingAttribute>()
                : controller.GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetCustomAttribute<EnableRateLimitingAttribute>();
        }

        /// <summary>The first X-Forwarded-For value set by the gateway is the client key.</summary>
        [Fact]
        public void ClientKey_UsesTheFirstForwardedAddress()
        {
            var context = new DefaultHttpContext();
            context.Request.Headers[PublicRateLimit.ForwardedForHeader] = "203.0.113.7, 10.0.0.2";

            Assert.Equal("203.0.113.7", PublicRateLimit.ClientKey(context));
        }

        /// <summary>Without the header the remote address is the key, and without one either the call is counted as unknown.</summary>
        [Fact]
        public void ClientKey_FallsBackToTheRemoteAddressThenUnknown()
        {
            var context = new DefaultHttpContext();
            Assert.Equal(PublicRateLimit.UnknownClient, PublicRateLimit.ClientKey(context));

            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("198.51.100.4");
            Assert.Equal("198.51.100.4", PublicRateLimit.ClientKey(context));
        }

        /// <summary>A null context is refused.</summary>
        [Fact]
        public void ClientKey_NullContext_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PublicRateLimit.ClientKey(null!));
        }

        /// <summary>A positive whole number is read; an absent, empty, non-numeric, zero or negative setting gives the default.</summary>
        /// <param name="value">The setting value, or null when absent.</param>
        /// <param name="expected">The expected permit limit.</param>
        [Theory]
        [InlineData(null, DefaultLimit)]
        [InlineData("", DefaultLimit)]
        [InlineData("abc", DefaultLimit)]
        [InlineData("0", DefaultLimit)]
        [InlineData("-5", DefaultLimit)]
        [InlineData("1000", 1000)]
        public void PermitLimit_ReadsAPositiveNumberElseTheDefault(string? value, int expected)
        {
            var configuration = value is null ? Settings() : Settings((PublicRateLimit.CredentialSettingName, value));

            Assert.Equal(expected, PublicRateLimit.PermitLimit(configuration, PublicRateLimit.CredentialSettingName, DefaultLimit));
        }

        /// <summary>A null configuration is refused.</summary>
        [Fact]
        public void PermitLimit_NullConfiguration_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PublicRateLimit.PermitLimit(null!, PublicRateLimit.CredentialSettingName, DefaultLimit));
        }

        /// <summary>The defaults are the Event ones: 20 credential calls and 300 public reads a minute.</summary>
        [Fact]
        public void Defaults_AreTwentyCredentialCallsAndThreeHundredPublicReadsAMinute()
        {
            Assert.Equal(20, PublicRateLimit.DefaultCredentialPermitLimit);
            Assert.Equal(300, PublicRateLimit.DefaultPublicPermitLimit);
            Assert.Equal(60, PublicRateLimit.WindowSeconds);
        }

        /// <summary>The registration sets the 429 status and the rejection answer.</summary>
        [Fact]
        public void AddPublicRateLimit_RegistersTheLimiterOptions()
        {
            var services = new ServiceCollection();

            services.AddPublicRateLimit(Settings());

            var options = services.BuildServiceProvider().GetRequiredService<IOptions<RateLimiterOptions>>().Value;
            Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
            Assert.NotNull(options.OnRejected);
        }

        /// <summary>A refused call is answered with the ResultArgs envelope: status 429 and the catalog message (the refusal itself, security rules).</summary>
        /// <returns>A task that completes when the answer was written and read back.</returns>
        [Fact]
        public async Task OnRejected_WritesTheTooManyRequestsEnvelope()
        {
            var services = new ServiceCollection();
            services.AddPublicRateLimit(Settings());
            var options = services.BuildServiceProvider().GetRequiredService<IOptions<RateLimiterOptions>>().Value;
            using var limiter = new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = 1, QueueLimit = 0 });
            using var held = limiter.AttemptAcquire();
            using var refused = limiter.AttemptAcquire();
            var http = new DefaultHttpContext();
            using var body = new MemoryStream();
            http.Response.Body = body;

            await options.OnRejected!(new OnRejectedContext { HttpContext = http, Lease = refused }, CancellationToken.None);

            Assert.False(refused.IsAcquired);
            using var answer = JsonDocument.Parse(Encoding.UTF8.GetString(body.ToArray()));
            Assert.Equal(StatusCodes.Status429TooManyRequests, answer.RootElement.GetProperty("statusCode").GetInt32());
            Assert.Equal(DonorMessages.TooManyRequests, answer.RootElement.GetProperty("statusMessage").GetString());
        }

        /// <summary>The registration refuses a null collection or configuration.</summary>
        [Fact]
        public void AddPublicRateLimit_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => PublicRateLimit.AddPublicRateLimit(null!, Settings()));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddPublicRateLimit(null!));
        }

        /// <summary>A window refuses the call after its permit limit.</summary>
        [Fact]
        public void Window_RefusesTheCallAfterThePermitLimit()
        {
            var partition = PublicRateLimit.Window("client", 2);
            using var limiter = partition.Factory("client");

            Assert.True(limiter.AttemptAcquire().IsAcquired);
            Assert.True(limiter.AttemptAcquire().IsAcquired);
            Assert.False(limiter.AttemptAcquire().IsAcquired);
        }

        /// <summary>The 429 message is in the Donor catalog, in Title Case.</summary>
        [Fact]
        public void TooManyRequests_IsTheCatalogMessage()
        {
            Assert.Equal("Too Many Requests. Try Again In A Minute.", DonorMessages.TooManyRequests);
        }

        /// <summary>Every anonymous credential action and both share-link Resolve actions carry their policy.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action name, or null for a class-level attribute.</param>
        /// <param name="policy">The expected policy.</param>
        [Theory]
        [InlineData(typeof(AuthenticationController), nameof(AuthenticationController.SignIn), PublicRateLimit.CredentialsPolicy)]
        [InlineData(typeof(AuthenticationController), nameof(AuthenticationController.ForgotPassword), PublicRateLimit.CredentialsPolicy)]
        [InlineData(typeof(AuthenticationController), nameof(AuthenticationController.ResetPassword), PublicRateLimit.CredentialsPolicy)]
        [InlineData(typeof(RegistrationController), null, PublicRateLimit.CredentialsPolicy)]
        [InlineData(typeof(EventShareController), nameof(EventShareController.Resolve), PublicRateLimit.PublicPolicy)]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.Resolve), PublicRateLimit.PublicPolicy)]
        public void TheAnonymousEndpoints_CarryTheirPolicy(Type controller, string? action, string policy)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var attribute = Attribute(controller, action);

            Assert.NotNull(attribute);
            Assert.Equal(policy, attribute.PolicyName);
        }

        /// <summary>The class-level policy of RegistrationController covers its three actions (organisations, e-mail check, sign-up), which are not overridden.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(RegistrationController.GetOrganizations))]
        [InlineData(nameof(RegistrationController.CheckEmail))]
        [InlineData(nameof(RegistrationController.SignUp))]
        public void Registration_EveryActionIsUnderTheClassPolicy(string action)
        {
            Assert.Null(Attribute(typeof(RegistrationController), action));
            Assert.Null(typeof(RegistrationController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetCustomAttribute<DisableRateLimitingAttribute>());
        }

        /// <summary>MattMoney's webhook is not rate-limited (MattMoney sends an update again on a 429), neither on the class nor on the action.</summary>
        [Fact]
        public void PaymentWebhook_IsNotRateLimited()
        {
            Assert.Null(Attribute(typeof(PaymentController), null));
            Assert.Null(Attribute(typeof(PaymentController), nameof(PaymentController.Webhook)));
        }

        /// <summary>The calls that send a card or bank account to MattMoney are under the per-user Payment policy (card testing, MattMoney's shared quota).</summary>
        [Fact]
        public void PaymentCalls_AreUnderThePaymentPolicy()
        {
            Assert.Equal(PublicRateLimit.PaymentPolicy, Attribute(typeof(PaymentMethodController), nameof(PaymentMethodController.Add))!.PolicyName);
            Assert.Equal(PublicRateLimit.PaymentPolicy, Attribute(typeof(GivingController), nameof(GivingController.SaveDonation))!.PolicyName);
            Assert.Equal(PublicRateLimit.PaymentPolicy, Attribute(typeof(GivingController), nameof(GivingController.UpdateSchedule))!.PolicyName);
        }
    }
}
