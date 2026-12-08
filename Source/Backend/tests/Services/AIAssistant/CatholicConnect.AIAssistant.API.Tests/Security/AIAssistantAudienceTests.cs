namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="AIAssistantAudience"/>: the host starts only when the portal audience and an Acutis audience are configured, and the JWT bearer scheme then accepts exactly those audiences.
    /// </summary>
    public class AIAssistantAudienceTests
    {
        private const string SigningKey = "unit-test-signing-key-that-is-long-enough-123456";

        private static IConfiguration Configuration(string? audience, string[]? additional)
        {
            var values = new Dictionary<string, string?>
            {
                ["JWTSetting:SecurityKey"] = SigningKey,
                ["JWTSetting:Issuer"] = "CatholicConnect",
                ["JWTSetting:Audience"] = audience
            };
            for (int i = 0; i < (additional?.Length ?? 0); i++)
            {
                values[$"JWTSetting:AdditionalAudiences:{i}"] = additional![i];
            }

            return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        }

        /// <summary>
        /// The host does not start without an Acutis audience among the extra audiences, or without the portal audience.
        /// </summary>
        /// <param name="audience">The portal audience.</param>
        /// <param name="additional">The extra audiences, comma separated.</param>
        [Theory]
        [InlineData("CatholicConnect.Clients", "")]
        [InlineData("CatholicConnect.Clients", "CatholicConnect.Clients.Congregation")]
        [InlineData("", "CatholicConnect.Clients.ParishAcutis")]
        public void AddAIAssistantAudiences_MissingAudience_Throws(string audience, string additional)
        {
            ArgumentNullException.ThrowIfNull(additional);
            string[] extra = additional.Length == 0 ? [] : additional.Split(',');

            var ex = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddAIAssistantAudiences(Configuration(audience, extra)));

            Assert.Equal(AIAssistantMessages.AudienceSettingMissing, ex.Message);
        }

        /// <summary>
        /// With both audiences configured the bearer scheme accepts the portal and the Acutis audience and nothing else.
        /// </summary>
        [Fact]
        public void AddAIAssistantAudiences_BothAudiences_AreAcceptedAndOthersAreNot()
        {
            var configuration = Configuration("CatholicConnect.Clients", ["CatholicConnect.Clients.ParishAcutis"]);
            var services = new ServiceCollection();
            services.AddAuthenticationSetup(configuration);
            services.AddAIAssistantAudiences(configuration);
            using var provider = services.BuildServiceProvider();

            var parameters = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme).TokenValidationParameters;

            Assert.Contains("CatholicConnect.Clients", parameters.ValidAudiences);
            Assert.Contains("CatholicConnect.Clients.ParishAcutis", parameters.ValidAudiences);
            Assert.DoesNotContain("CatholicConnect.Clients.Congregation", parameters.ValidAudiences);
            Assert.Equal(2, parameters.ValidAudiences.Count());
        }
    }
}
