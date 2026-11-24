namespace CatholicConnect.Congregation.API.Tests.Security
{
    /// <summary>
    /// Security tests of the Congregation service (Religious Congregations RC6, a service of its own since RC10): the audience rule of
    /// .claude/architecture/Platform/backend.md 2.5 (the default scheme of this service, configured with its own audience, and the default scheme of a staff service refuse each
    /// other's tokens), the token carries the congregation claims and no staff scope, the host refuses to start without a congregation audience, and FeatureAccessFilter runs the
    /// fresh account and right check with the feature, the verb and the Provincial rule of the action.
    /// </summary>
    public class CongregationSecurityTests
    {
        private const string Key = "unit-test-signing-key-of-at-least-32-characters";
        private const string Issuer = "CatholicConnect";
        private const string StaffAudience = "CatholicConnect.Clients";
        private const string CongregationAudienceValue = "CatholicConnect.Clients.Congregation";
        private readonly FakeCongregationAuthenticationService _service = new();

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

        private static IOptions<JWTSetting> Setting(string audience)
        {
            return Options.Create(new JWTSetting { SecurityKey = Key, Issuer = Issuer, Audience = audience, AccessTokenMinutes = 30 });
        }

        private static string CongregationToken()
        {
            return new JwtTokenGenerator(Setting(CongregationAudienceValue)).CreateToken(new AccountResult { UserId = 41, Email = "superior@example.org", FirstName = "Anna", LastName = "Lee", Role = 2, CongregationId = 9, ProvinceId = 5, HouseId = 17 }).Token;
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
        public async Task CongregationToken_IsRefusedByAStaffService()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(CongregationToken(), DefaultScheme(StaffAudience));

            Assert.False(validation.IsValid);
            Assert.IsType<SecurityTokenInvalidAudienceException>(validation.Exception);
        }

        [Fact]
        public async Task StaffToken_IsRefusedByTheCongregationService()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(StaffToken(), DefaultScheme(CongregationAudienceValue));

            Assert.False(validation.IsValid);
            Assert.IsType<SecurityTokenInvalidAudienceException>(validation.Exception);
        }

        [Fact]
        public async Task CongregationToken_IsAcceptedByTheCongregationService()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(CongregationToken(), DefaultScheme(CongregationAudienceValue));

            Assert.True(validation.IsValid);
        }

        [Fact]
        public async Task CongregationToken_CarriesTheCongregationClaimsAndNoStaffScope()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(CongregationToken(), DefaultScheme(CongregationAudienceValue));

            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(41, user.UserId);
            Assert.Equal(9, user.CongregationId);
            Assert.Equal(5, user.ProvinceId);
            Assert.Equal(17, user.HouseId);
            Assert.Equal(2, user.PortalRole);
            Assert.Equal(0, user.RoleId);
            Assert.Equal(0, user.DioceseId);
            Assert.Equal(0, user.ParishId);
        }

        [Fact]
        public async Task CongregationToken_OfAProvincialWithoutProvinceOrHouse_CarriesZeros()
        {
            string token = new JwtTokenGenerator(Setting(CongregationAudienceValue)).CreateToken(new AccountResult { UserId = 40, Email = "p@example.org", Role = 1, CongregationId = 9 }).Token;

            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token, DefaultScheme(CongregationAudienceValue));

            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(1, user.PortalRole);
            Assert.Equal(0, user.ProvinceId);
            Assert.Equal(0, user.HouseId);
        }

        [Fact]
        public void TokenGenerator_NoKey_Throws()
        {
            var generator = new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = null, Audience = CongregationAudienceValue }));

            Assert.Throws<InvalidOperationException>(() => generator.CreateToken(new AccountResult()));
        }

        [Theory]
        [InlineData("")]
        [InlineData(StaffAudience)]
        [InlineData("CatholicConnect.Clients.Participant")]
        public void AudienceCheck_WithoutACongregationAudience_RefusesToStart(string audience)
        {
            var exception = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddCongregationAudienceCheck(Configuration(audience)));

            Assert.Equal(CongregationMessages.JwtAudienceMissing, exception.Message);
        }

        [Fact]
        public void AudienceCheck_WithTheCongregationAudience_Starts()
        {
            var services = new ServiceCollection();

            Assert.Same(services, services.AddCongregationAudienceCheck(Configuration(CongregationAudienceValue)));
        }

        [Fact]
        public void Controllers_NoneNamesASecondScheme()
        {
            var controllers = typeof(AuthenticationController).Assembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type)).ToList();

            Assert.Equal(12, controllers.Count);
            foreach (var controller in controllers)
            {
                Assert.Null(controller.GetCustomAttributes<AuthorizeAttribute>(true).Select(attribute => attribute.AuthenticationSchemes).FirstOrDefault(value => value is not null));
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

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(method, new FeatureAccessAttribute(CongregationFeature.Houses)), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            var request = Assert.Single(_service.CheckedRequests);
            Assert.Equal(CongregationFeature.Houses, request.Feature);
            Assert.Equal(write, request.RequiresWrite);
            Assert.False(request.ProvincialOnly);
        }

        [Fact]
        public async Task Filter_ProvincialAction_AsksForTheProvincialRule()
        {
            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(HttpMethods.Post, new FeatureAccessAttribute(CongregationFeature.Members) { ProvincialOnly = true }), () => Task.FromResult<ActionExecutedContext>(null!));

            Assert.True(Assert.Single(_service.CheckedRequests).ProvincialOnly);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(403)]
        public async Task Filter_Refused_AnswersWithTheRefusalAndDoesNotRunTheAction(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = CongregationMessages.ProvincialOnly };
            bool ran = false;
            var context = Context(HttpMethods.Post, new FeatureAccessAttribute(CongregationFeature.Members) { ProvincialOnly = true });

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
            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(HttpMethods.Get, new FeatureAccessAttribute(CongregationFeature.Dioceses), new FeatureAccessAttribute(CongregationFeature.Dashboard)), () => Task.FromResult<ActionExecutedContext>(null!));

            Assert.Equal(CongregationFeature.Dashboard, Assert.Single(_service.CheckedRequests).Feature);
        }

        [Fact]
        public void FilterOrder_RunsBeforeTheValidationFilter()
        {
            Assert.True(FeatureAccessFilter.FilterOrder < 0);
        }
    }
}
