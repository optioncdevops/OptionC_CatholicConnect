namespace CatholicConnect.Report.API.Tests.Common
{
    /// <summary>
    /// Tests for the audiences the Report API accepts (JWTSetting.AcceptedAudiences, used by AddAuthenticationSetup): a token of the Acutis audience
    /// (still configured, though its reports were removed on 2026-11-30) and a token of the Parish API's audience (the sacrament certificates opened from the Parish app) are both
    /// accepted, a token of any other audience is refused.
    /// </summary>
    public class AuthenticationSetupTests
    {
        /// <summary>The Acutis audience (JWTSetting:Audience of the Report API).</summary>
        private const string AcutisAudience = "CatholicConnect.Clients.ParishAcutis";

        /// <summary>The audience of the tokens the Parish API issues.</summary>
        private const string ParishAudience = "CatholicConnect.Clients";

        /// <summary>The shared issuer.</summary>
        private const string Issuer = "CatholicConnect";

        /// <summary>A test signing key of 64 characters.</summary>
        private static readonly string _securityKey = new('k', 64);

        [Fact]
        public void AcceptedAudiences_AudienceAndAdditional_ListsEachOnceWithoutBlanks()
        {
            var setting = new JWTSetting { Audience = AcutisAudience, AdditionalAudiences = [ParishAudience, " ", AcutisAudience] };

            Assert.Equal([AcutisAudience, ParishAudience], setting.AcceptedAudiences);
        }

        [Fact]
        public void AcceptedAudiences_NothingConfigured_IsEmpty()
        {
            Assert.Empty(new JWTSetting().AcceptedAudiences);
        }

        [Theory]
        [InlineData(AcutisAudience, true)]
        [InlineData(ParishAudience, true)]
        [InlineData("CatholicConnect.Clients.Congregation", false)]
        [InlineData("CatholicConnect.Donor", false)]
        public async Task AddAuthenticationSetup_TokenAudience_IsAcceptedOnlyForTheConfiguredAudiences(string audience, bool expected)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWTSetting:Issuer"] = Issuer,
                ["JWTSetting:Audience"] = AcutisAudience,
                ["JWTSetting:AdditionalAudiences:0"] = ParishAudience,
                ["JWTSetting:SecurityKey"] = _securityKey,
            }).Build();
            using var provider = new ServiceCollection().AddLogging().AddAuthenticationSetup(configuration).BuildServiceProvider();
            var parameters = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme).TokenValidationParameters;
            string token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = audience,
                Expires = DateTime.UtcNow.AddMinutes(5),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_securityKey)), SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity([new Claim("UserId", "7")]),
            });

            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token, parameters);

            Assert.Equal(expected, validation.IsValid);
        }
    }
}
