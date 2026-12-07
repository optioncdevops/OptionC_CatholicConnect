namespace CatholicConnect.Seminary.API.Tests.Security
{
    /// <summary>
    /// Security tests of the Seminary service: the audience rule (a Seminary Portal token is refused by a staff service and a staff token by this service), the token carries the
    /// seminary claims and no staff scope, the host refuses to start without a Seminary audience, and FeatureAccessFilter runs the fresh check with the feature, the verb and the
    /// permission group of the action, and answers the refusal instead of running the action.
    /// </summary>
    public class SeminarySecurityTests
    {
        private const string Key = "unit-test-signing-key-of-at-least-32-characters";
        private const string Issuer = "CatholicConnect";
        private const string StaffAudience = "CatholicConnect.Clients";
        private const string SeminaryAudienceValue = "CatholicConnect.Clients.Seminary";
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

        private static string SeminaryToken()
        {
            var generator = new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = Key, Issuer = Issuer, Audience = SeminaryAudienceValue, AccessTokenMinutes = 30 }));
            return generator.CreateToken(new SessionUserResult { UserId = 41, Email = "john@example.org", FirstName = "John", LastName = "Kent", SeminaryId = 3, StaffId = 70, PortalRole = 1 }).Token;
        }

        private static string StaffToken()
        {
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = StaffAudience,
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
        public async Task SeminaryToken_IsRefusedByAStaffService()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(SeminaryToken(), DefaultScheme(StaffAudience));

            Assert.False(validation.IsValid);
            Assert.IsType<SecurityTokenInvalidAudienceException>(validation.Exception);
        }

        [Fact]
        public async Task StaffToken_IsRefusedByTheSeminaryService()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(StaffToken(), DefaultScheme(SeminaryAudienceValue));

            Assert.False(validation.IsValid);
            Assert.IsType<SecurityTokenInvalidAudienceException>(validation.Exception);
        }

        [Fact]
        public async Task SeminaryToken_CarriesTheSeminaryClaimsAndNoStaffScope()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(SeminaryToken(), DefaultScheme(SeminaryAudienceValue));

            Assert.True(validation.IsValid);
            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(41, user.UserId);
            Assert.Equal(3, user.SeminaryId);
            Assert.Equal(70, user.StaffId);
            Assert.Equal(0, user.SeminarianId);
            Assert.Equal(1, user.PortalRole);
            Assert.Equal(0, user.RoleId);
            Assert.Equal(0, user.DioceseId);
            Assert.Equal(0, user.CongregationId);
        }

        [Fact]
        public void TokenGenerator_NoKey_Throws()
        {
            var generator = new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = null, Audience = SeminaryAudienceValue }));

            Assert.Throws<InvalidOperationException>(() => generator.CreateToken(new SessionUserResult()));
        }

        [Theory]
        [InlineData("")]
        [InlineData(StaffAudience)]
        [InlineData("CatholicConnect.Clients.Congregation")]
        public void AudienceCheck_WithoutASeminaryAudience_RefusesToStart(string audience)
        {
            var exception = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddSeminaryAudienceCheck(Configuration(audience)));

            Assert.Equal(SeminaryMessages.JwtAudienceMissing, exception.Message);
        }

        [Fact]
        public void AudienceCheck_WithTheSeminaryAudience_Starts()
        {
            var services = new ServiceCollection();

            Assert.Same(services, services.AddSeminaryAudienceCheck(Configuration(SeminaryAudienceValue)));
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
        public async Task Filter_AsksForTheFeatureTheVerbAndTheGroup(string method, bool write)
        {
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(method, new FeatureAccessAttribute(SeminaryFeature.Admissions) { Group = PermissionGroup.FormationDecisions }), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            var request = Assert.Single(_service.CheckedRequests);
            Assert.Equal(SeminaryFeature.Admissions, request.Feature);
            Assert.Equal(write, request.RequiresWrite);
            Assert.Equal(PermissionGroup.FormationDecisions, request.Group);
        }

        [Fact]
        public async Task Filter_Refused_AnswersTheRefusalAndDoesNotRunTheAction()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            bool ran = false;
            var context = Context(HttpMethods.Post, new FeatureAccessAttribute(SeminaryFeature.Settings));

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.False(ran);
            var answer = Assert.IsType<ObjectResult>(context.Result);
            Assert.Equal(StatusCodes.Status403Forbidden, answer.StatusCode);
        }
    }
}
