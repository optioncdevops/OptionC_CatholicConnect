namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="JwtTokenGenerator"/> (the token validates with the parameters every service uses and carries the session claims,
    /// the organisation included) and <see cref="DonorRoleAccessFilter"/> with the real AuthenticationService (a request without a user is
    /// refused with 401, a role the action does not allow with 403, a role the database no longer confirms with 403).
    /// </summary>
    public class SecurityTests
    {
        private const string Key = "unit-test-signing-key-of-at-least-32-characters";

        private static JwtTokenGenerator Generator(string? key = Key)
        {
            return new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = key, Issuer = "CatholicConnect", Audience = "CatholicConnect.Clients", AccessTokenMinutes = 30 }));
        }

        private static ActionExecutingContext Context(params object[] metadata)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
            var action = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = [.. metadata] });
            return new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
        }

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

        [Fact]
        public async Task CreateToken_Account_ValidatesAndCarriesTheSessionClaims()
        {
            var account = new AccountBaseResult { UserId = 7, OrganizationId = 1047, Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = 2 };

            var token = Generator().CreateToken(account);
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(Key)),
                ValidIssuer = "CatholicConnect",
                ValidAudience = "CatholicConnect.Clients",
                ClockSkew = TimeSpan.Zero
            });

            Assert.True(validation.IsValid);
            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));
            Assert.Equal(7, user.UserId);
            Assert.Equal(1047, user.OrganizationId);
            Assert.Equal(2, user.RoleId);
            Assert.Equal(0, user.ParishId);
            Assert.Equal("user@example.org", user.UserDetails.First().Email);
            Assert.InRange(token.ExpiresAt, DateTime.UtcNow.AddMinutes(29), DateTime.UtcNow.AddMinutes(31));
        }

        [Fact]
        public void CreateToken_NoKey_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Generator(null).CreateToken(new AccountBaseResult()));
        }

        [Fact]
        public async Task Filter_ActionWithoutRoles_RunsTheActionWithoutACheck()
        {
            var (ran, refusal) = await Run(new UserContextData(), false);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Fact]
        public async Task Filter_Anonymous_IsRefusedWith401()
        {
            var (ran, refusal) = await Run(new UserContextData(), true, new DonorRoleAccessAttribute(DonorRole.Admin));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        [Fact]
        public async Task Filter_WrongRole_IsRefusedWith403EvenWhenTheDatabaseWouldAllow()
        {
            var (ran, refusal) = await Run(new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Donor }, true, new DonorRoleAccessAttribute(DonorRole.Admin, DonorRole.SuperAdmin));

            Assert.False(ran);
            var result = Assert.IsType<ObjectResult>(refusal);
            Assert.Equal(StatusCodes.Status403Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(result.Value).StatusMessage);
        }

        [Fact]
        public async Task Filter_AllowedRoleNoLongerConfirmedByTheDatabase_IsRefusedWith403()
        {
            var (ran, refusal) = await Run(new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Admin }, false, new DonorRoleAccessAttribute(DonorRole.Admin));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        [Fact]
        public async Task Filter_AllowedRoleConfirmedByTheDatabase_RunsTheAction()
        {
            var (ran, refusal) = await Run(new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Admin }, true, new DonorRoleAccessAttribute(DonorRole.Admin));

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Fact]
        public async Task Filter_ActionLevelRoles_WinOverTheControllerLevel()
        {
            var (ran, _) = await Run(new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Donor }, true, new DonorRoleAccessAttribute(DonorRole.Admin), new DonorRoleAccessAttribute(DonorRole.Donor));

            Assert.True(ran);
        }

        [Fact]
        public void Controllers_TheSessionActionsNeedAToken()
        {
            Assert.NotNull(typeof(AuthenticationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(RegistrationController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
