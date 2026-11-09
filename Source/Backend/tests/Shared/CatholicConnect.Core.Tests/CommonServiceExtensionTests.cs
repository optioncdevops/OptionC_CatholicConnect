namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="CommonServiceExtension"/>: the shared registrations and the JWT bearer setup every host uses.
    /// </summary>
    public sealed class CommonServiceExtensionTests
    {
        private const string Issuer = "CatholicConnect.AuthService";
        private const string Audience = "CatholicConnect.Clients";

        /// <summary>
        /// Builds a configuration that holds only the given JWTSetting values.
        /// </summary>
        private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        }

        /// <summary>
        /// Registers the authentication setup for a full JWTSetting section and returns the bearer options it produced.
        /// </summary>
        private static JwtBearerOptions BuildBearerOptions(string? issuer, string? audience)
        {
            var values = new Dictionary<string, string?>
            {
                ["JWTSetting:SecurityKey"] = TokenFactory.ValidKey,
                ["JWTSetting:Issuer"] = issuer,
                ["JWTSetting:Audience"] = audience
            };
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAuthenticationSetup(BuildConfiguration(values));
            var provider = services.BuildServiceProvider();

            return provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
        }

        [Fact]
        public void AddCommonServicesSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => CommonServiceExtension.AddCommonServicesSetup(null!));
        }

        [Fact]
        public void AddCommonServicesSetup_Services_RegistersControllersApiExplorerAndTheHttpContextAccessor()
        {
            var services = new ServiceCollection();
            services.AddLogging();

            var returned = services.AddCommonServicesSetup();

            Assert.Same(services, returned);
            using var provider = services.BuildServiceProvider();
            Assert.NotNull(provider.GetService<IHttpContextAccessor>());
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IApiDescriptionGroupCollectionProvider));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IActionDescriptorCollectionProvider));
        }

        [Fact]
        public void AddCommonServicesSetup_Services_RegistersTheUserContextOfTheRequestFromItsClaims()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddCommonServicesSetup();
            using var provider = services.BuildServiceProvider();
            var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(SessionField.UserId, "7"), new Claim(SessionField.DioceseId, "3")], "Bearer")) };
            provider.GetRequiredService<IHttpContextAccessor>().HttpContext = http;

            using var scope = provider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<UserContextData>();

            Assert.Equal(7, context.UserId);
            Assert.Equal(3, context.DioceseId);
            Assert.Equal(ServiceLifetime.Scoped, services.Single(descriptor => descriptor.ServiceType == typeof(UserContextData)).Lifetime);
        }

        [Fact]
        public void AddCommonServicesSetup_NoRequest_RegistersAnEmptyUserContext()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddCommonServicesSetup();
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            Assert.Equal(0, scope.ServiceProvider.GetRequiredService<UserContextData>().UserId);
        }

        [Fact]
        public void AddSwaggerGenSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => CommonServiceExtension.AddSwaggerGenSetup(null!, SwaggerModuleDoc.ParishAcutis));
        }

        [Fact]
        public void AddSwaggerGenSetup_NullModuleNames_ThrowsArgumentNullException()
        {
            var services = new ServiceCollection();

            Assert.Throws<ArgumentNullException>(() => services.AddSwaggerGenSetup(null!));
        }

        [Fact]
        public void AddSwaggerGenSetup_ModuleNames_RegistersOneDocumentPerNameWithTheSharedMetadata()
        {
            var services = new ServiceCollection();
            services.AddSwaggerGenSetup("Auth, User,, Grant");
            using var provider = services.BuildServiceProvider();

            var options = provider.GetRequiredService<IOptions<SwaggerGenOptions>>().Value.SwaggerGeneratorOptions;

            Assert.Equal(3, options.SwaggerDocs.Count);
            Assert.Contains("Auth", options.SwaggerDocs.Keys);
            Assert.Contains("User", options.SwaggerDocs.Keys);
            Assert.Contains("Grant", options.SwaggerDocs.Keys);
            var info = options.SwaggerDocs["Auth"];
            Assert.Equal("Auth", info.Title);
            Assert.Equal(SwaggerDocs.Version, info.Version);
            Assert.Equal(SwaggerDocs.ContactName, info.Contact?.Name);
            Assert.Contains("Auth API", info.Description, StringComparison.Ordinal);
        }

        [Fact]
        public void AddSwaggerGenSetup_ModuleNames_RegistersTheBearerSecurityScheme()
        {
            var services = new ServiceCollection();
            services.AddSwaggerGenSetup(SwaggerModuleDoc.ParishAcutis);
            using var provider = services.BuildServiceProvider();

            var options = provider.GetRequiredService<IOptions<SwaggerGenOptions>>().Value.SwaggerGeneratorOptions;

            Assert.True(options.SecuritySchemes.ContainsKey(JWTDocs.Bearer));
            Assert.Equal(JWTDocs.Authorization, options.SecuritySchemes[JWTDocs.Bearer].Name);
            Assert.Single(options.SecurityRequirements);
        }

        [Fact]
        public void AddAuthenticationSetup_NullServices_ThrowsArgumentNullException()
        {
            var configuration = BuildConfiguration([]);

            Assert.Throws<ArgumentNullException>(() => CommonServiceExtension.AddAuthenticationSetup(null!, configuration));
        }

        [Fact]
        public void AddAuthenticationSetup_NullConfiguration_ThrowsArgumentNullException()
        {
            var services = new ServiceCollection();

            Assert.Throws<ArgumentNullException>(() => services.AddAuthenticationSetup(null!));
        }

        [Fact]
        public void AddAuthenticationSetup_MissingSection_ThrowsWithTheMissingSectionMessage()
        {
            var services = new ServiceCollection();

            var exception = Assert.Throws<InvalidOperationException>(() => services.AddAuthenticationSetup(BuildConfiguration([])));

            Assert.Equal(ExceptionMessages.JwtSettingMissing, exception.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("too-short")]
        [InlineData("0123456789012345678901234567890")]
        public void AddAuthenticationSetup_KeyMissingOrShorterThan32_ThrowsWithTheKeyLengthMessage(string? key)
        {
            var services = new ServiceCollection();
            var values = new Dictionary<string, string?> { ["JWTSetting:SecurityKey"] = key, ["JWTSetting:Issuer"] = Issuer };

            var exception = Assert.Throws<InvalidOperationException>(() => services.AddAuthenticationSetup(BuildConfiguration(values)));

            Assert.Equal(ExceptionMessages.JwtSecurityKeyTooShort.Replace("{0}", "32", StringComparison.Ordinal), exception.Message);
        }

        [Fact]
        public void AddAuthenticationSetup_KeyOfExactly32Characters_Registers()
        {
            var services = new ServiceCollection();
            var values = new Dictionary<string, string?> { ["JWTSetting:SecurityKey"] = "01234567890123456789012345678901" };

            var returned = services.AddAuthenticationSetup(BuildConfiguration(values));

            Assert.Same(services, returned);
        }

        [Fact]
        public void AddAuthenticationSetup_ValidSection_BindsTheJwtSettingOptions()
        {
            var values = new Dictionary<string, string?>
            {
                ["JWTSetting:SecurityKey"] = TokenFactory.ValidKey,
                ["JWTSetting:Issuer"] = Issuer,
                ["JWTSetting:Audience"] = Audience
            };
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAuthenticationSetup(BuildConfiguration(values));
            using var provider = services.BuildServiceProvider();

            var setting = provider.GetRequiredService<IOptions<JWTSetting>>().Value;

            Assert.Equal(TokenFactory.ValidKey, setting.SecurityKey);
            Assert.Equal(Issuer, setting.Issuer);
            Assert.Equal(Audience, setting.Audience);
        }

        [Fact]
        public async Task AddAuthenticationSetup_ValidSection_MakesJwtBearerTheDefaultScheme()
        {
            var values = new Dictionary<string, string?> { ["JWTSetting:SecurityKey"] = TokenFactory.ValidKey };
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAuthenticationSetup(BuildConfiguration(values));
            using var provider = services.BuildServiceProvider();

            var scheme = await provider.GetRequiredService<IAuthenticationSchemeProvider>().GetDefaultAuthenticateSchemeAsync();

            Assert.NotNull(scheme);
            Assert.Equal(JwtBearerDefaults.AuthenticationScheme, scheme.Name);
        }

        [Fact]
        public void AddAuthenticationSetup_ValidSection_ConfiguresTheValidationParameters()
        {
            var options = BuildBearerOptions(Issuer, Audience);

            Assert.True(options.SaveToken);
            var parameters = options.TokenValidationParameters;
            Assert.True(parameters.ValidateIssuerSigningKey);
            Assert.True(parameters.ValidateIssuer);
            Assert.True(parameters.ValidateAudience);
            Assert.Equal(Issuer, parameters.ValidIssuer);
            Assert.Equal(Audience, parameters.ValidAudience);
            Assert.Equal(TimeSpan.Zero, parameters.ClockSkew);
        }

        [Fact]
        public void AddAuthenticationSetup_IssuerAndAudienceNotConfigured_SkipsTheirValidation()
        {
            var options = BuildBearerOptions(null, null);

            Assert.False(options.TokenValidationParameters.ValidateIssuer);
            Assert.False(options.TokenValidationParameters.ValidateAudience);
            Assert.True(options.TokenValidationParameters.ValidateIssuerSigningKey);
        }

        [Fact]
        public async Task AddAuthenticationSetup_TokenSignedWithTheConfiguredKey_IsAccepted()
        {
            var options = BuildBearerOptions(Issuer, Audience);
            string token = TokenFactory.CreateValid(TokenFactory.ValidKey, Issuer, Audience);

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, options.TokenValidationParameters);

            Assert.True(result.IsValid);
            Assert.Equal("7", result.ClaimsIdentity.FindFirst(SessionField.UserId)?.Value);
        }

        [Fact]
        public async Task AddAuthenticationSetup_TokenSignedWithAnotherKey_IsRejected()
        {
            var options = BuildBearerOptions(Issuer, Audience);
            string token = TokenFactory.CreateValid(TokenFactory.OtherKey, Issuer, Audience);

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, options.TokenValidationParameters);

            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task AddAuthenticationSetup_TokenWithAnotherIssuer_IsRejected()
        {
            var options = BuildBearerOptions(Issuer, Audience);
            string token = TokenFactory.CreateValid(TokenFactory.ValidKey, "someone-else", Audience);

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, options.TokenValidationParameters);

            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task AddAuthenticationSetup_TokenWithAnotherAudience_IsRejected()
        {
            var options = BuildBearerOptions(Issuer, Audience);
            string token = TokenFactory.CreateValid(TokenFactory.ValidKey, Issuer, "another-client");

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, options.TokenValidationParameters);

            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task AddAuthenticationSetup_ExpiredToken_IsRejectedBecauseThereIsNoClockSkew()
        {
            var options = BuildBearerOptions(Issuer, Audience);
            string token = TokenFactory.Create(TokenFactory.ValidKey, Issuer, Audience, DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddSeconds(-1));

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, options.TokenValidationParameters);

            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task AddAuthenticationSetup_IssuerNotConfigured_AcceptsATokenFromAnyIssuer()
        {
            var options = BuildBearerOptions(null, null);
            string token = TokenFactory.CreateValid(TokenFactory.ValidKey, "any-issuer", "any-audience");

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, options.TokenValidationParameters);

            Assert.True(result.IsValid);
        }
    }
}
