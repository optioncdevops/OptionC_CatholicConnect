namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Security tests of the Congregation portal (Religious Congregations RC6): the two JWT schemes as the Diocese API registers them refuse each other's tokens (the audience rule,
    /// .claude/architecture/Platform/backend.md 2.5), the Congregation token carries the congregation claims and no staff scope, the host refuses to start without an audience, every
    /// portal controller and only those name the Congregation scheme, and CongregationAccessFilter runs the fresh account check with the required role.
    /// </summary>
    public class CongregationPortalSecurityTests
    {
        private const string Key = "unit-test-signing-key-of-at-least-32-characters";
        private const string Issuer = "CatholicConnect";
        private const string Audience = "CatholicConnect.Clients";
        private readonly FakeCongregationAuthenticationService _service = new();

        private static IConfiguration Configuration(string? audience = Audience)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWTSetting:SecurityKey"] = Key,
                ["JWTSetting:Issuer"] = Issuer,
                ["JWTSetting:Audience"] = audience,
                ["JWTSetting:AccessTokenMinutes"] = "30"
            }).Build();
        }

        private static IOptionsMonitor<JwtBearerOptions> Schemes()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            var configuration = Configuration();
            services.AddAuthenticationSetup(configuration);
            services.AddCongregationAuthentication(configuration);
            return services.BuildServiceProvider().GetRequiredService<IOptionsMonitor<JwtBearerOptions>>();
        }

        private static IOptions<JWTSetting> Setting()
        {
            return Options.Create(new JWTSetting { SecurityKey = Key, Issuer = Issuer, Audience = Audience, AccessTokenMinutes = 30 });
        }

        private static string CongregationToken()
        {
            return new CongregationTokenGenerator(Setting()).CreateToken(new CongregationAccountResult { UserId = 41, Email = "superior@example.org", FirstName = "Anna", LastName = "Lee", Role = 2, CongregationId = 9, ProvinceId = 5, HouseId = 17 }).Token;
        }

        private static string StaffToken()
        {
            return new JwtTokenGenerator(Setting()).CreateToken(new AccountBaseResult { UserId = 7, DioceseId = 3, Email = "admin@example.org", FirstName = "Admin", LastName = "User", RoleId = 1 }).Token;
        }

        private static ActionExecutingContext Context(params object[] metadata)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
            var action = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = [.. metadata] });
            return new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
        }

        [Fact]
        public async Task CongregationToken_IsRefusedByTheStaffScheme()
        {
            var staff = Schemes().Get(JwtBearerDefaults.AuthenticationScheme);

            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(CongregationToken(), staff.TokenValidationParameters);

            Assert.False(validation.IsValid);
            Assert.IsType<SecurityTokenInvalidAudienceException>(validation.Exception);
        }

        [Fact]
        public async Task StaffToken_IsRefusedByTheCongregationScheme()
        {
            var congregation = Schemes().Get(CongregationAuthentication.Scheme);

            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(StaffToken(), congregation.TokenValidationParameters);

            Assert.False(validation.IsValid);
            Assert.IsType<SecurityTokenInvalidAudienceException>(validation.Exception);
        }

        [Fact]
        public async Task EachToken_IsAcceptedByItsOwnScheme()
        {
            var schemes = Schemes();

            var staff = await new JsonWebTokenHandler().ValidateTokenAsync(StaffToken(), schemes.Get(JwtBearerDefaults.AuthenticationScheme).TokenValidationParameters);
            var congregation = await new JsonWebTokenHandler().ValidateTokenAsync(CongregationToken(), schemes.Get(CongregationAuthentication.Scheme).TokenValidationParameters);

            Assert.True(staff.IsValid);
            Assert.True(congregation.IsValid);
        }

        [Fact]
        public async Task CongregationToken_CarriesTheCongregationClaimsAndNoStaffScope()
        {
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(CongregationToken(), Schemes().Get(CongregationAuthentication.Scheme).TokenValidationParameters);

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
            string token = new CongregationTokenGenerator(Setting()).CreateToken(new CongregationAccountResult { UserId = 40, Email = "p@example.org", Role = 1, CongregationId = 9 }).Token;

            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token, Schemes().Get(CongregationAuthentication.Scheme).TokenValidationParameters);

            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(1, user.PortalRole);
            Assert.Equal(0, user.ProvinceId);
            Assert.Equal(0, user.HouseId);
        }

        [Fact]
        public void TokenGenerator_NoKey_Throws()
        {
            var generator = new CongregationTokenGenerator(Options.Create(new JWTSetting { SecurityKey = null, Audience = Audience }));

            Assert.Throws<InvalidOperationException>(() => generator.CreateToken(new CongregationAccountResult()));
        }

        [Fact]
        public void AddCongregationAuthentication_WithoutAudience_RefusesToStart()
        {
            var exception = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddCongregationAuthentication(Configuration(string.Empty)));

            Assert.Equal(CongregationPortalMessages.JwtAudienceMissing, exception.Message);
        }

        [Fact]
        public void Controllers_OnlyThePortalControllersNameTheCongregationScheme()
        {
            Type[] portal = [typeof(CongregationAuthenticationController), typeof(PortalDashboardController), typeof(PortalPresenceController), typeof(PortalHouseController), typeof(PortalUserController), typeof(PortalMemberController), typeof(PortalFormationController), typeof(PortalAssignmentController), typeof(PortalAbsenceController), typeof(PortalWorkController), typeof(PortalParishController), typeof(PortalReportController)];
            var controllers = typeof(CongregationAuthenticationController).Assembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type)).ToList();

            Assert.True(controllers.Count > portal.Length);
            foreach (var controller in controllers)
            {
                string? schemes = controller.GetCustomAttributes<AuthorizeAttribute>(true).Select(attribute => attribute.AuthenticationSchemes).FirstOrDefault(value => value is not null);
                bool namesCongregation = schemes?.Contains(CongregationAuthentication.Scheme, StringComparison.Ordinal) == true;
                Assert.Equal(portal.Contains(controller), namesCongregation);
                if (namesCongregation)
                {
                    Assert.Equal(CongregationAuthentication.Scheme, schemes);
                }
            }
        }

        [Fact]
        public async Task Filter_ActionWithoutAccessAttribute_RunsWithoutACheck()
        {
            bool ran = false;

            await new CongregationAccessFilter(_service).OnActionExecutionAsync(Context(), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task Filter_ProvincialAction_AsksForTheProvincialRole()
        {
            bool ran = false;

            await new CongregationAccessFilter(_service).OnActionExecutionAsync(Context(new CongregationAccessAttribute(CongregationPortalRole.Provincial)), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            Assert.Equal([CongregationPortalRole.Provincial], _service.CheckedRoles);
        }

        [Fact]
        public async Task Filter_AnyRoleAction_AsksForNoRole()
        {
            await new CongregationAccessFilter(_service).OnActionExecutionAsync(Context(new CongregationAccessAttribute()), () => Task.FromResult<ActionExecutedContext>(null!));

            Assert.Equal([null], _service.CheckedRoles);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(403)]
        public async Task Filter_Refused_AnswersWithTheRefusalAndDoesNotRunTheAction(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = CongregationPortalMessages.ProvincialOnly };
            bool ran = false;
            var context = Context(new CongregationAccessAttribute(CongregationPortalRole.Provincial));

            await new CongregationAccessFilter(_service).OnActionExecutionAsync(context, () =>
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
            await new CongregationAccessFilter(_service).OnActionExecutionAsync(Context(new CongregationAccessAttribute(), new CongregationAccessAttribute(CongregationPortalRole.Provincial)), () => Task.FromResult<ActionExecutedContext>(null!));

            Assert.Equal([CongregationPortalRole.Provincial], _service.CheckedRoles);
        }

        [Fact]
        public void FilterOrder_RunsBeforeTheValidationFilter()
        {
            Assert.True(CongregationAccessFilter.FilterOrder < 0);
        }
    }
}
