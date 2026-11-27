namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseTokenGenerator"/>: the token validates the way the legacy API validates it (only the signing key, ASCII
    /// bytes, no issuer or audience), carries the four legacy claims (OrgId is the legacy diocese id, owner decision O15), has no "sub" claim, expires, and is refused with another key.
    /// </summary>
    public class LegacyDioceseTokenGeneratorTests
    {
        private static readonly LegacyDioceseLinkResult _link = new() { LegacyDioceseId = 6, LegacySiteLoginId = 900 };

        private static async Task<TokenValidationResult> ValidateAsLegacy(string token, string key)
        {
            var parameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(key)),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero
            };
            return await new JsonWebTokenHandler().ValidateTokenAsync(token, parameters);
        }

        [Fact]
        public async Task CreateToken_ValidatesWithTheLegacyKeyAndCarriesTheLegacyClaims()
        {
            string token = new LegacyDioceseTokenGenerator(Options.Create(LegacyTestSettings.Create())).CreateToken(_link);

            var validation = await ValidateAsLegacy(token, LegacyTestSettings.Key);

            Assert.True(validation.IsValid);
            Assert.Equal("6", validation.ClaimsIdentity.FindFirst("DioceseID")!.Value);
            Assert.Equal("900", validation.ClaimsIdentity.FindFirst("UserId")!.Value);
            Assert.Equal("900", validation.ClaimsIdentity.FindFirst("SiteLoginID")!.Value);
            Assert.Equal("6", validation.ClaimsIdentity.FindFirst("OrgId")!.Value);
            Assert.Null(validation.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub));
            Assert.Null(validation.ClaimsIdentity.FindFirst(ClaimTypes.NameIdentifier));
        }

        [Fact]
        public async Task CreateToken_IsRefusedWithAnotherKey()
        {
            string token = new LegacyDioceseTokenGenerator(Options.Create(LegacyTestSettings.Create())).CreateToken(_link);

            var validation = await ValidateAsLegacy(token, "another-development-test-key-of-32-bytes");

            Assert.False(validation.IsValid);
        }

        [Fact]
        public void CreateToken_ExpiresAfterTheConfiguredMinutes()
        {
            var setting = LegacyTestSettings.Create();
            setting.TokenMinutes = 10;

            var token = new JsonWebToken(new LegacyDioceseTokenGenerator(Options.Create(setting)).CreateToken(_link));

            Assert.InRange(token.ValidTo, DateTime.UtcNow.AddMinutes(9), DateTime.UtcNow.AddMinutes(11));
        }

        [Fact]
        public void CreateToken_NoSigningKey_Throws()
        {
            var setting = LegacyTestSettings.Create();
            setting.SigningKey = string.Empty;

            var error = Assert.Throws<InvalidOperationException>(() => new LegacyDioceseTokenGenerator(Options.Create(setting)).CreateToken(_link));

            Assert.Equal(DioceseLogMessages.LegacySigningKeyMissing, error.Message);
        }
    }
}
