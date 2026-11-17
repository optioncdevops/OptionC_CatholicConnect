namespace CatholicConnect.Event.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="JwtTokenGenerator"/> (the token validates with the parameters every service uses and carries the session
    /// claims) and <see cref="FeatureAccessFilter"/> (the verb decides read or write, a refusal stops the action).
    /// </summary>
    public class SecurityTests
    {
        private const string Key = "unit-test-signing-key-of-at-least-32-characters";
        private readonly FakeServices _service = new();

        private static JwtTokenGenerator Generator(string? key = Key)
        {
            return new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = key, Issuer = "CatholicConnect", Audience = "CatholicConnect.Clients", AccessTokenMinutes = 30 }));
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
            var account = new AccountBaseResult { UserId = 7, DioceseId = 3, ParishId = 12, Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = 4 };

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
            Assert.Equal(3, user.DioceseId);
            Assert.Equal(12, user.ParishId);
            Assert.Equal(4, user.RoleId);
            Assert.Equal("user@example.org", user.UserDetails.First().Email);
            Assert.InRange(token.ExpiresAt, DateTime.UtcNow.AddMinutes(29), DateTime.UtcNow.AddMinutes(31));
        }

        [Fact]
        public void CreateToken_NoKey_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Generator(null).CreateToken(new AccountBaseResult()));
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

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(method, new FeatureAccessAttribute(EventFeature.Events)), () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            Assert.Equal((EventFeature.Events, requiresWrite), _service.LastArgument);
        }

        [Fact]
        public async Task Filter_Refused_AnswersWithTheRefusalAndDoesNotRunTheAction()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            bool ran = false;
            var context = Context(HttpMethods.Delete, new FeatureAccessAttribute(EventFeature.Events));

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
        public async Task Filter_ActionLevelFeature_WinsOverTheControllerLevel()
        {
            await new FeatureAccessFilter(_service).OnActionExecutionAsync(Context(HttpMethods.Get, new FeatureAccessAttribute(EventFeature.Speakers), new FeatureAccessAttribute(EventFeature.Events)), () => Task.FromResult<ActionExecutedContext>(null!));

            Assert.Equal((EventFeature.Events, false), _service.LastArgument);
        }

        [Fact]
        public void FilterOrder_RunsBeforeTheValidationFilter_SoARefusedUserGets403NotValidationErrors()
        {
            var options = new MvcOptions();
            options.Filters.Add<FluentValidationFilter>();
            options.Filters.AddService<FeatureAccessFilter>(FeatureAccessFilter.FilterOrder);

            int accessOrder = options.Filters.OfType<ServiceFilterAttribute>().Single(filter => filter.ServiceType == typeof(FeatureAccessFilter)).Order;
            int validationOrder = options.Filters.OfType<TypeFilterAttribute>().Single(filter => filter.ImplementationType == typeof(FluentValidationFilter)).Order;

            Assert.True(accessOrder < validationOrder);
        }
    }
}
