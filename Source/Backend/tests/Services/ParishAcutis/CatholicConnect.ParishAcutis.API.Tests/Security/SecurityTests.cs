namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="JwtTokenGenerator"/> (the token validates with the parameters every service uses and carries the session
    /// claims, without a diocese claim) and <see cref="FeatureAccessFilter"/> (the verb decides read or write, a refusal stops the action).
    /// </summary>
    public class SecurityTests
    {
        private const string Key = "unit-test-signing-key-of-at-least-32-characters";
        private const string Issuer = "CatholicConnect";
        private const string Audience = "CatholicConnect.Clients";
        private readonly FakeAuthenticationService _service = new();

        private static JwtTokenGenerator Generator(string? key = Key)
        {
            return new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = key, Issuer = Issuer, Audience = Audience, AccessTokenMinutes = 30 }));
        }

        private static TokenValidationParameters Parameters(string issuer = Issuer, string audience = Audience)
        {
            return new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(Key)),
                ValidIssuer = issuer,
                ValidAudience = audience,
                ClockSkew = TimeSpan.Zero
            };
        }

        private static AccountBaseResult Account()
        {
            return new AccountBaseResult { UserId = 7, Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = 4, RoleName = "Admin" };
        }

        private static ActionExecutingContext Context(string method, params object[] metadata)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = method;
            var action = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = [.. metadata] });
            return new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
        }

        [Fact]
        public async Task CreateToken_Account_ValidatesAndCarriesTheSessionClaims()
        {
            var token = Generator().CreateToken(Account());
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Parameters());

            Assert.True(validation.IsValid);
            Assert.Equal("7", validation.Claims[Constant.SessionField.UserId]);
            Assert.Equal("user@example.org", validation.Claims[Constant.SessionField.UserName]);
            Assert.Equal("user@example.org", validation.Claims[Constant.SessionField.Email]);
            Assert.Equal("First", validation.Claims[Constant.SessionField.FirstName]);
            Assert.Equal("Last", validation.Claims[Constant.SessionField.LastName]);
            Assert.Equal("4", validation.Claims[Constant.SessionField.RoleId]);
        }

        [Fact]
        public async Task CreateToken_Account_HasNoDioceseClaim()
        {
            var token = Generator().CreateToken(Account());
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Parameters());

            Assert.True(validation.IsValid);
            Assert.False(validation.Claims.ContainsKey(Constant.SessionField.DioceseId));
        }

        [Fact]
        public async Task CreateToken_Account_RebuildsTheUserContextWithoutADiocese()
        {
            var token = Generator().CreateToken(Account());
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Parameters());

            var user = UserContextData.FromClaims(new ClaimsPrincipal(validation.ClaimsIdentity));

            Assert.Equal(7, user.UserId);
            Assert.Equal(4, user.RoleId);
            Assert.Equal(0, user.DioceseId);
            Assert.Equal("user@example.org", user.UserDetails.First().Email);
        }

        [Fact]
        public async Task CreateToken_Account_ExpiresAfterTheConfiguredMinutes()
        {
            var token = Generator().CreateToken(Account());
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Parameters());

            Assert.InRange(token.ExpiresAt, DateTime.UtcNow.AddMinutes(29), DateTime.UtcNow.AddMinutes(31));
            var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token.Token);
            Assert.InRange(jwt.ValidTo, DateTime.UtcNow.AddMinutes(29), DateTime.UtcNow.AddMinutes(31));
            Assert.True(validation.IsValid);
        }

        [Fact]
        public async Task CreateToken_Account_IsBoundToTheIssuerAndAudience()
        {
            var token = Generator().CreateToken(Account());
            var handler = new JsonWebTokenHandler();

            var jwt = handler.ReadJsonWebToken(token.Token);
            Assert.Equal(Issuer, jwt.Issuer);
            Assert.Contains(Audience, jwt.Audiences);
            Assert.False((await handler.ValidateTokenAsync(token.Token, Parameters(issuer: "Other"))).IsValid);
            Assert.False((await handler.ValidateTokenAsync(token.Token, Parameters(audience: "Other"))).IsValid);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void CreateToken_NoKey_Throws(string? key)
        {
            var error = Assert.Throws<InvalidOperationException>(() => Generator(key).CreateToken(Account()));

            Assert.Equal(ExceptionMessages.JwtSettingMissing, error.Message);
        }

        [Fact]
        public void CreateToken_NoAccount_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Generator().CreateToken(null!));
        }

        [Fact]
        public void FeatureAccessAttribute_Feature_IsTheOneGiven()
        {
            Assert.Equal(ParishAcutisFeature.Parish, new FeatureAccessAttribute(ParishAcutisFeature.Parish).Feature);
        }

        [Fact]
        public async Task Filter_ActionWithoutFeature_RunsTheActionWithoutACheck()
        {
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(HttpMethods.Post), () =>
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
        public async Task Filter_Verb_DecidesWhetherWriteIsChecked(string method, bool requiresWrite)
        {
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(method, new FeatureAccessAttribute(ParishAcutisFeature.Parish)), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            Assert.Equal((ParishAcutisFeature.Parish, requiresWrite), _service.LastArgument);
        }

        [Fact]
        public async Task Filter_Refused_AnswersWithTheRefusalAndDoesNotRunTheAction()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            bool ran = false;
            var context = Context(HttpMethods.Delete, new FeatureAccessAttribute(ParishAcutisFeature.Parish));

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.False(ran);
            var result = Assert.IsType<ObjectResult>(context.Result);
            Assert.Equal(StatusCodes.Status403Forbidden, result.StatusCode);
            Assert.Same(_service.Answer, result.Value);
        }

        [Fact]
        public async Task Filter_NoUser_AnswersUnAuthorizedAndDoesNotRunTheAction()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };
            bool ran = false;
            var context = Context(HttpMethods.Get, new FeatureAccessAttribute(ParishAcutisFeature.Parish));

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(context.Result).StatusCode);
        }

        [Fact]
        public async Task Filter_ActionLevelFeature_WinsOverTheControllerLevel()
        {
            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(HttpMethods.Get, new FeatureAccessAttribute(ParishAcutisFeature.Diocese), new FeatureAccessAttribute(ParishAcutisFeature.Parish)), () => Task.FromResult<ActionExecutedContext>(null!));

            Assert.Equal((ParishAcutisFeature.Parish, false), _service.LastArgument);
        }
    }
}
