namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="JwtTokenGenerator"/> (the token validates with the parameters every service uses and carries the session claims,
    /// the organisation included) and <see cref="DonorRoleAccessFilter"/> with the real AuthenticationService (a request without a user is
    /// refused with 401, a role the action does not allow with 403, a role the database no longer confirms with 403).
    /// </summary>
    public class SecurityTests
    {
        /// <summary>The signing key of the tests (at least 32 characters, as AddAuthenticationSetup requires).</summary>
        private const string Key = "unit-test-signing-key-of-at-least-32-characters";

        /// <summary>The audience of the Donor tokens (JWTSetting:Audience of the Donor API, phase 8 security review 2026-11-19).</summary>
        private const string DonorAudience = "CatholicConnect.Donor";

        /// <summary>The audience the other Catholic Connect services issue and accept.</summary>
        private const string SharedAudience = "CatholicConnect.Clients";

        /// <summary>A token generator with the test key, the shared issuer and the given audience (30-minute tokens).</summary>
        /// <param name="key">The signing key, or null to test the missing-key refusal.</param>
        /// <param name="audience">The audience the tokens are issued for (the Donor one by default).</param>
        /// <returns>The generator.</returns>
        private static JwtTokenGenerator Generator(string? key = Key, string audience = DonorAudience)
        {
            return new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = key, Issuer = "CatholicConnect", Audience = audience, AccessTokenMinutes = 30 }));
        }

        /// <summary>
        /// Validates a token with the same key and issuer and the given audience, as AddAuthenticationSetup of a host with that audience does.
        /// </summary>
        /// <param name="token">The token to validate.</param>
        /// <param name="audience">The audience the validating host accepts.</param>
        /// <returns>The validation result.</returns>
        private static Task<TokenValidationResult> Validate(string token, string audience)
        {
            return new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(Key)),
                ValidIssuer = "CatholicConnect",
                ValidAudience = audience,
                ClockSkew = TimeSpan.Zero
            });
        }

        /// <summary>An action-executing context of a GET request whose endpoint carries the given metadata (the role attributes).</summary>
        /// <param name="metadata">The endpoint metadata.</param>
        /// <returns>The context.</returns>
        private static ActionExecutingContext Context(params object[] metadata)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
            var action = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = [.. metadata] });
            return new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
        }

        /// <summary>Runs the role filter with the real AuthenticationService over a fake access repository.</summary>
        /// <param name="user">The signed-in user of the request.</param>
        /// <param name="databaseAllows">What the access check of the database answers.</param>
        /// <param name="metadata">The endpoint metadata (the role attributes).</param>
        /// <returns>Whether the action ran, and the refusal when it did not.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(UserContextData user, bool databaseAllows, params object[] metadata)
        {
            var service = new AuthenticationService(new FakeAccessRepository(databaseAllows), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            var context = Context(metadata);
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        /// <summary>A Donor token validates with the Donor audience and carries the session claims, the organisation included.</summary>
        /// <returns>A task that completes when the token was validated.</returns>
        [Fact]
        public async Task CreateToken_Account_ValidatesAndCarriesTheSessionClaims()
        {
            var account = new AccountBaseResult { UserId = 7, OrganizationId = 1047, Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = 2 };

            var token = Generator().CreateToken(account);
            var validation = await Validate(token.Token, DonorAudience);

            Assert.True(validation.IsValid);
            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(7, user.UserId);
            Assert.Equal(1047, user.OrganizationId);
            Assert.Equal(2, user.RoleId);
            Assert.Equal(0, user.ParishId);
            Assert.Equal("user@example.org", user.UserDetails.First().Email);
            Assert.InRange(token.ExpiresAt, DateTime.UtcNow.AddMinutes(29), DateTime.UtcNow.AddMinutes(31));
        }

        /// <summary>A Donor token is refused by a host that accepts the shared audience of the other services (same key and issuer).</summary>
        [Fact]
        public async Task CreateToken_IsRefusedByTheSharedAudienceOfTheOtherServices()
        {
            var token = Generator().CreateToken(new AccountBaseResult { UserId = 7, OrganizationId = 1047, Email = "user@example.org", RoleId = 3 });

            var validation = await Validate(token.Token, SharedAudience);

            Assert.False(validation.IsValid);
        }

        /// <summary>A token another service signed (same key and issuer, the shared audience) is refused by the Donor audience.</summary>
        [Fact]
        public async Task AnotherServiceToken_IsRefusedByTheDonorAudience()
        {
            var token = Generator(audience: SharedAudience).CreateToken(new AccountBaseResult { UserId = 7, OrganizationId = 1047, Email = "user@example.org", RoleId = 3 });

            var validation = await Validate(token.Token, DonorAudience);

            Assert.False(validation.IsValid);
        }

        /// <summary>Every environment file of the Donor API sets the Donor audience, never the shared one.</summary>
        /// <param name="fileName">The settings file copied to the test output.</param>
        [Theory]
        [InlineData("appsettings.Development.json")]
        [InlineData("appsettings.Live.json")]
        [InlineData("appsettings.Pilot.json")]
        [InlineData("appsettings.Staging.json")]
        public void Settings_UseTheDonorAudience(string fileName)
        {
            using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, fileName)));

            Assert.Equal(DonorAudience, settings.RootElement.GetProperty("JWTSetting").GetProperty("Audience").GetString());
        }

        /// <summary>Without a signing key no token is issued.</summary>
        [Fact]
        public void CreateToken_NoKey_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Generator(null).CreateToken(new AccountBaseResult()));
        }

        /// <summary>An action without a role attribute runs without a check.</summary>
        [Fact]
        public async Task Filter_ActionWithoutRoles_RunsTheActionWithoutACheck()
        {
            var (ran, refusal) = await Run(new UserContextData(), false);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        /// <summary>A request without a user is refused with 401.</summary>
        [Fact]
        public async Task Filter_Anonymous_IsRefusedWith401()
        {
            var (ran, refusal) = await Run(new UserContextData(), true, new DonorRoleAccessAttribute(DonorRole.Admin));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>A role the action does not allow is refused with 403 and the catalog message, whatever the database answers.</summary>
        [Fact]
        public async Task Filter_WrongRole_IsRefusedWith403EvenWhenTheDatabaseWouldAllow()
        {
            var (ran, refusal) = await Run(new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Donor }, true, new DonorRoleAccessAttribute(DonorRole.Admin, DonorRole.SuperAdmin));

            Assert.False(ran);
            var result = Assert.IsType<ObjectResult>(refusal);
            Assert.Equal(StatusCodes.Status403Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(result.Value).StatusMessage);
        }

        /// <summary>An allowed role that the database no longer confirms is refused with 403.</summary>
        [Fact]
        public async Task Filter_AllowedRoleNoLongerConfirmedByTheDatabase_IsRefusedWith403()
        {
            var (ran, refusal) = await Run(new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Admin }, false, new DonorRoleAccessAttribute(DonorRole.Admin));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>An allowed role the database confirms runs the action.</summary>
        [Fact]
        public async Task Filter_AllowedRoleConfirmedByTheDatabase_RunsTheAction()
        {
            var (ran, refusal) = await Run(new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Admin }, true, new DonorRoleAccessAttribute(DonorRole.Admin));

            Assert.True(ran);
            Assert.Null(refusal);
        }

        /// <summary>The roles of the action win over the roles of the controller.</summary>
        [Fact]
        public async Task Filter_ActionLevelRoles_WinOverTheControllerLevel()
        {
            var (ran, _) = await Run(new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Donor }, true, new DonorRoleAccessAttribute(DonorRole.Admin), new DonorRoleAccessAttribute(DonorRole.Donor));

            Assert.True(ran);
        }

        /// <summary>The session actions need a token; the registration actions are anonymous.</summary>
        [Fact]
        public void Controllers_TheSessionActionsNeedAToken()
        {
            Assert.NotNull(typeof(AuthenticationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(RegistrationController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
