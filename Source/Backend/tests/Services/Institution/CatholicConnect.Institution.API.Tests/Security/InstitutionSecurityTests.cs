namespace CatholicConnect.Institution.API.Tests.Security
{
    /// <summary>
    /// Security tests of the Institution service (Institutions phase IN2): the audience rule (the default scheme of this service, configured with its own audience, refuses staff
    /// and congregation tokens and a staff service refuses an institution token), the token carries the institution and role claims and no other scope, a choice token carries 0,
    /// the host refuses to start without an institution audience, every controller requires a token (anonymous only for the credential actions), and FeatureAccessFilter runs the
    /// fresh check with the feature and the verb and answers the refusal without running the action.
    /// </summary>
    public class InstitutionSecurityTests
    {
        private const string Key = "unit-test-signing-key-of-at-least-32-characters";
        private const string Issuer = "CatholicConnect";
        private const string StaffAudience = "CatholicConnect.Clients";
        private const string CongregationAudience = "CatholicConnect.Clients.Congregation";
        private const string InstitutionAudienceValue = "CatholicConnect.Clients.Institution";
        private readonly FakeAuthenticationService _service = new();

        private static IConfiguration Configuration(string? audience)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWTSetting:SecurityKey"] = Key,
                ["JWTSetting:Issuer"] = Issuer,
                ["JWTSetting:Audience"] = audience,
                ["JWTSetting:AccessTokenMinutes"] = "30"
            }).Build();
        }

        private static TokenValidationParameters DefaultScheme(string audience)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAuthenticationSetup(Configuration(audience));
            return services.BuildServiceProvider().GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme).TokenValidationParameters;
        }

        private static string InstitutionToken(int institutionId, int role)
        {
            return Generator().CreateToken(new SessionUserResult { UserId = 52, Email = "admin@example.org", FirstName = "Ada", LastName = "Lee", InstitutionId = institutionId, RoleId = role }).Token;
        }

        private static JwtTokenGenerator Generator(int choiceTokenMinutes = InstitutionPortalSetting.DefaultChoiceTokenMinutes)
        {
            return new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = Key, Issuer = Issuer, Audience = InstitutionAudienceValue, AccessTokenMinutes = 30 }), Options.Create(new InstitutionPortalSetting { ChoiceTokenMinutes = choiceTokenMinutes }));
        }

        private static string OtherToken(string audience)
        {
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = audience,
                Expires = DateTime.UtcNow.AddMinutes(30),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(Key)), SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "7"), new Claim(Constant.SessionField.DioceseId, "3"), new Claim(Constant.SessionField.RoleId, "1")])
            };
            return new JsonWebTokenHandler().CreateToken(descriptor);
        }

        private static ActionExecutingContext Context(string method, params object[] metadata)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = method;
            var action = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = [.. metadata] });
            return new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
        }

        [Fact]
        public async Task InstitutionToken_IsRefusedByAStaffService()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(InstitutionToken(14, 1), DefaultScheme(StaffAudience));

            Assert.False(validation.IsValid);
            Assert.IsType<SecurityTokenInvalidAudienceException>(validation.Exception);
        }

        [Theory]
        [InlineData(StaffAudience)]
        [InlineData(CongregationAudience)]
        public async Task OtherPortalTokens_AreRefusedByTheInstitutionService(string audience)
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(OtherToken(audience), DefaultScheme(InstitutionAudienceValue));

            Assert.False(validation.IsValid);
            Assert.IsType<SecurityTokenInvalidAudienceException>(validation.Exception);
        }

        [Fact]
        public async Task InstitutionToken_CarriesTheInstitutionAndRoleAndNoOtherScope()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(InstitutionToken(14, 2), DefaultScheme(InstitutionAudienceValue));

            Assert.True(validation.IsValid);
            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(52, user.UserId);
            Assert.Equal(14, user.InstitutionId);
            Assert.Equal(2, user.PortalRole);
            Assert.Equal(0, user.RoleId);
            Assert.Equal(0, user.DioceseId);
            Assert.Equal(0, user.ParishId);
            Assert.Equal(0, user.CongregationId);
        }

        [Fact]
        public async Task ChoiceToken_CarriesNoInstitutionAndNoRole()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(InstitutionToken(0, 0), DefaultScheme(InstitutionAudienceValue));

            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(52, user.UserId);
            Assert.Equal(0, user.InstitutionId);
            Assert.Equal(0, user.PortalRole);
        }

        [Fact]
        public void ChoiceToken_LivesTheShortChoiceTokenMinutes()
        {
            var before = DateTime.UtcNow;

            var token = Generator(7).CreateToken(new SessionUserResult { UserId = 52, Email = "admin@example.org", FirstName = "Ada", LastName = "Lee", InstitutionId = 0, RoleId = 0 });

            Assert.InRange(token.ExpiresAt, before.AddMinutes(7), DateTime.UtcNow.AddMinutes(7));
        }

        [Fact]
        public void InstitutionToken_LivesTheAccessTokenMinutes()
        {
            var before = DateTime.UtcNow;

            var token = Generator(7).CreateToken(new SessionUserResult { UserId = 52, Email = "admin@example.org", FirstName = "Ada", LastName = "Lee", InstitutionId = 14, RoleId = 1 });

            Assert.InRange(token.ExpiresAt, before.AddMinutes(30), DateTime.UtcNow.AddMinutes(30));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void ChoiceTokenMinutes_ZeroOrLess_FallsBackToTheDefault(int minutes)
        {
            Assert.Equal(InstitutionPortalSetting.DefaultChoiceTokenMinutes, new InstitutionPortalSetting { ChoiceTokenMinutes = minutes }.ChoiceTokenMinutes);
        }

        [Fact]
        public void TokenGenerator_NoKey_Throws()
        {
            var generator = new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = null, Audience = InstitutionAudienceValue }), Options.Create(new InstitutionPortalSetting()));

            Assert.Throws<InvalidOperationException>(() => generator.CreateToken(new SessionUserResult()));
        }

        [Theory]
        [InlineData("")]
        [InlineData(StaffAudience)]
        [InlineData(CongregationAudience)]
        public void AudienceCheck_WithoutAnInstitutionAudience_RefusesToStart(string audience)
        {
            var exception = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddInstitutionAudienceCheck(Configuration(audience)));

            Assert.Equal(InstitutionMessages.JwtAudienceMissing, exception.Message);
        }

        [Fact]
        public void AudienceCheck_WithTheInstitutionAudience_Starts()
        {
            var services = new ServiceCollection();

            Assert.Same(services, services.AddInstitutionAudienceCheck(Configuration(InstitutionAudienceValue)));
        }

        [Fact]
        public void Controllers_EveryControllerWithActionsRequiresAToken()
        {
            var controllers = typeof(AuthenticationController).Assembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type) && type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length > 0).ToList();

            Assert.Subset(controllers.ToHashSet(), new HashSet<Type> { typeof(AuthenticationController), typeof(ProfileController), typeof(MenuController), typeof(InstitutionController), typeof(JobRoleController), typeof(InstitutionDocumentController) });
            foreach (var controller in controllers)
            {
                var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();
                Assert.NotNull(authorize);
                Assert.Null(authorize.AuthenticationSchemes);
            }
        }

        [Fact]
        public async Task Filter_ActionWithoutAccessAttribute_RunsWithoutACheck()
        {
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(HttpMethods.Get), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            Assert.Empty(_service.Calls);
        }

        [Theory]
        [InlineData("GET", false)]
        [InlineData("HEAD", false)]
        [InlineData("POST", true)]
        [InlineData("PUT", true)]
        [InlineData("DELETE", true)]
        public async Task Filter_AsksForTheFeatureAndTheVerb(string method, bool write)
        {
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(method, new FeatureAccessAttribute(InstitutionFeature.MyProfile)), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            var request = Assert.Single(_service.CheckedRequests);
            Assert.Equal(InstitutionFeature.MyProfile, request.Feature);
            Assert.Equal(write, request.RequiresWrite);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(403)]
        public async Task Filter_Refused_AnswersWithTheRefusalAndDoesNotRunTheAction(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = InstitutionMessages.SessionOutdated };
            bool ran = false;
            var context = Context(HttpMethods.Put, new FeatureAccessAttribute(InstitutionFeature.MyProfile));

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.False(ran);
            var result = Assert.IsType<ObjectResult>(context.Result);
            Assert.Equal(status, result.StatusCode);
            Assert.Same(_service.Answer, result.Value);
        }

        [Fact]
        public async Task Filter_ActionLevelAttribute_WinsOverTheControllerLevel()
        {
            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(HttpMethods.Get, new FeatureAccessAttribute(InstitutionFeature.MyProfile), new FeatureAccessAttribute(InstitutionFeature.ChangePassword)), () => Task.FromResult<ActionExecutedContext>(null!));

            Assert.Equal(InstitutionFeature.ChangePassword, Assert.Single(_service.CheckedRequests).Feature);
        }

        [Fact]
        public void FilterOrder_RunsBeforeTheValidationFilter()
        {
            Assert.True(FeatureAccessFilter.FilterOrder < 0);
        }

        [Fact]
        public void RateLimit_ClientKey_UsesTheFirstForwardedAddress()
        {
            var http = new DefaultHttpContext();
            http.Request.Headers[InstitutionRateLimit.ForwardedForHeader] = "203.0.113.5, 10.0.0.1";

            Assert.Equal("203.0.113.5", InstitutionRateLimit.ClientKey(http));
            Assert.Equal(InstitutionRateLimit.UnknownClient, InstitutionRateLimit.ClientKey(new DefaultHttpContext()));
        }

        [Fact]
        public void RateLimit_Registration_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();

            Assert.Same(services, services.AddInstitutionRateLimit());
        }
    }
}
