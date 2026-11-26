namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// Tests for the hardening of the ParishAcutis API host: the portal audience (a token of another portal is refused), the rate limit of the anonymous and password
    /// actions, and the order of the permission check before the validation.
    /// </summary>
    public class AuthenticationHardeningTests
    {
        private static IConfiguration Configuration(string? audience)
        {
            Dictionary<string, string?> values = [];
            if (audience is not null)
            {
                values[$"{Constant.ConfigSection.JWTSetting}:Audience"] = audience;
            }

            return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        }

        [Theory]
        [InlineData("CatholicConnect.Clients.ParishAcutis")]
        [InlineData("Anything.ParishAcutis")]
        public void AudienceCheck_AcutisAudience_Passes(string audience)
        {
            var services = new ServiceCollection();

            Assert.Same(services, services.AddParishAcutisAudienceCheck(Configuration(audience)));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("CatholicConnect.Clients")]
        [InlineData("CatholicConnect.Clients.Congregation")]
        [InlineData("CatholicConnect.Clients.ParishAcutis.Other")]
        public void AudienceCheck_SharedOrOtherPortalAudience_RefusesToStart(string? audience)
        {
            var error = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddParishAcutisAudienceCheck(Configuration(audience)));

            Assert.Equal(ParishAcutisMessages.JwtAudienceMissing, error.Message);
        }

        [Fact]
        public void AudienceCheck_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => ParishAcutisAudience.AddParishAcutisAudienceCheck(null!, Configuration("x.ParishAcutis")));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddParishAcutisAudienceCheck(null!));
        }

        [Fact]
        public async Task Token_OfTheSharedAudience_IsRefusedByTheAcutisAudience()
        {
            const string key = "unit-test-signing-key-of-at-least-32-characters";
            var other = new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = key, Issuer = "CatholicConnect", Audience = "CatholicConnect.Clients", AccessTokenMinutes = 30 }));
            var own = new JwtTokenGenerator(Options.Create(new JWTSetting { SecurityKey = key, Issuer = "CatholicConnect", Audience = "CatholicConnect.Clients" + ParishAcutisAudience.Suffix, AccessTokenMinutes = 30 }));
            var account = new AccountBaseResult { UserId = 7, Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = 4, RoleName = "Admin" };
            var parameters = new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(key)),
                ValidIssuer = "CatholicConnect",
                ValidAudience = "CatholicConnect.Clients" + ParishAcutisAudience.Suffix,
                ClockSkew = TimeSpan.Zero
            };
            var handler = new JsonWebTokenHandler();

            Assert.False((await handler.ValidateTokenAsync(other.CreateToken(account).Token, parameters)).IsValid);
            Assert.True((await handler.ValidateTokenAsync(own.CreateToken(account).Token, parameters)).IsValid);
        }

        [Theory]
        [InlineData(nameof(AuthenticationController.SignIn))]
        [InlineData(nameof(AuthenticationController.ChangePassword))]
        [InlineData(nameof(AuthenticationController.ForgotPassword))]
        [InlineData(nameof(AuthenticationController.ValidateResetToken))]
        [InlineData(nameof(AuthenticationController.ResetPassword))]
        public void AuthenticationAction_IsRateLimited(string action)
        {
            var method = typeof(AuthenticationController).GetMethod(action, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly);

            var attribute = Assert.Single(method!.GetCustomAttributes<EnableRateLimitingAttribute>());
            Assert.Equal(AuthenticationRateLimit.PolicyName, attribute.PolicyName);
        }

        [Fact]
        public void RateLimit_Registration_AddsThePolicy()
        {
            var services = new ServiceCollection();

            Assert.Same(services, services.AddAuthenticationRateLimit());
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IConfigureOptions<Microsoft.AspNetCore.RateLimiting.RateLimiterOptions>));
        }

        [Fact]
        public void ClientKey_ForwardedHeader_UsesTheFirstAddress()
        {
            var http = new DefaultHttpContext();
            http.Request.Headers[AuthenticationRateLimit.ForwardedForHeader] = "203.0.113.5, 10.0.0.1";

            Assert.Equal("203.0.113.5", AuthenticationRateLimit.ClientKey(http));
        }

        [Fact]
        public void ClientKey_NoHeaderNoAddress_IsUnknown()
        {
            Assert.Equal(AuthenticationRateLimit.UnknownClient, AuthenticationRateLimit.ClientKey(new DefaultHttpContext()));
        }

        [Fact]
        public void ClientKey_NoHeader_UsesTheRemoteAddress()
        {
            var http = new DefaultHttpContext();
            http.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("198.51.100.9");

            Assert.Equal("198.51.100.9", AuthenticationRateLimit.ClientKey(http));
        }

        [Fact]
        public void FeatureAccessFilter_RunsBeforeTheValidationFilter()
        {
            var services = new ServiceCollection();
            services.AddFluentValidationSetup();
            services.AddFeatureAccessFilter();
            var options = services.BuildServiceProvider().GetRequiredService<IOptions<MvcOptions>>().Value;

            static int OrderOf(IFilterMetadata filter)
            {
                return filter is IOrderedFilter ordered ? ordered.Order : 0;
            }

            var access = options.Filters.Single(filter => filter is ServiceFilterAttribute service && service.ServiceType == typeof(FeatureAccessFilter));
            var validation = options.Filters.Single(filter => filter is TypeFilterAttribute type && type.ImplementationType == typeof(FluentValidationFilter));

            Assert.True(OrderOf(access) < OrderOf(validation));
            Assert.Equal(FeatureAccessFilter.FilterOrder, OrderOf(access));
        }

        [Fact]
        public void ParishAcutisController_RequiresAuthorization()
        {
            Assert.NotNull(typeof(ParishAcutisController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
