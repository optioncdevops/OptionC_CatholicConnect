namespace CatholicConnect.JobPortal.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="JwtTokenGenerator"/>: the token carries the Job Portal audience and only the account id, names and portal role, it ends with the
    /// session, and no token is issued without a key or after the session has ended.
    /// </summary>
    public class JwtTokenGeneratorTests
    {
        /// <summary>A test signing key (not a real key).</summary>
        private const string Key = "test-key-of-at-least-thirty-two-characters-0123456789";

        /// <summary>The token lifetime of the test settings, in minutes.</summary>
        private const int Minutes = 60;

        /// <summary>Creates the generator with the test settings.</summary>
        /// <param name="key">The signing key.</param>
        /// <returns>The generator.</returns>
        private static JwtTokenGenerator Generator(string key)
        {
            return new JwtTokenGenerator(Options.Create(new JWTSetting { Issuer = "CatholicConnect", Audience = "CatholicConnect.JobPortal", SecurityKey = key, AccessTokenMinutes = Minutes }));
        }

        [Fact]
        public void CreateToken_Account_CarriesTheJobPortalAudienceAndTheAccountClaims()
        {
            var account = new AccountResult { AccountId = 42, Email = "seeker@example.org", FirstName = "First", LastName = "Last", SourceRoleId = 6, PortalRole = 3, DioceseId = 21, ParishId = 1, SessionStartedAt = DateTime.UtcNow };

            var token = Generator(Key).CreateToken(account, JobPortalSignInMethod.CfrLaunch);
            Assert.NotNull(token);
            var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token.Token);

            Assert.Equal("CatholicConnect.JobPortal", Assert.Single(jwt.Audiences));
            Assert.Equal("42", jwt.GetClaim(SessionField.UserId).Value);
            Assert.Equal("3", jwt.GetClaim(SessionField.PortalRole).Value);
            Assert.Equal("1", jwt.GetClaim(SessionField.SignInMethod).Value);
            Assert.False(jwt.TryGetClaim(SessionField.RoleId, out _));
            Assert.False(jwt.TryGetClaim(SessionField.DioceseId, out _));
            Assert.False(jwt.TryGetClaim(SessionField.ParishId, out _));
            Assert.False(jwt.TryGetClaim(SessionField.OrganizationId, out _));
        }

        [Fact]
        public void CreateToken_SessionStartedEarlier_ExpiresWithTheSessionNotLater()
        {
            var started = DateTime.SpecifyKind(DateTime.UtcNow.AddMinutes(-50), DateTimeKind.Unspecified);

            var token = Generator(Key).CreateToken(new AccountResult { AccountId = 1, Email = "seeker@example.org", SessionStartedAt = started }, JobPortalSignInMethod.CfrLaunch);

            Assert.NotNull(token);
            Assert.Equal(DateTime.SpecifyKind(started, DateTimeKind.Utc).AddMinutes(Minutes), token.ExpiresAt);
            Assert.Equal(DateTimeKind.Utc, token.ExpiresAt.Kind);
        }

        [Fact]
        public void CreateToken_SessionEnded_ReturnsNoToken()
        {
            var token = Generator(Key).CreateToken(new AccountResult { AccountId = 1, Email = "seeker@example.org", SessionStartedAt = DateTime.UtcNow.AddMinutes(-Minutes - 1) }, JobPortalSignInMethod.CfrLaunch);

            Assert.Null(token);
        }

        [Fact]
        public void CreateToken_NoSessionStart_ReturnsNoToken()
        {
            Assert.Null(Generator(Key).CreateToken(new AccountResult { AccountId = 1, Email = "seeker@example.org" }, JobPortalSignInMethod.CfrLaunch));
        }

        [Fact]
        public void CreateToken_NoKey_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Generator(string.Empty).CreateToken(new AccountResult { AccountId = 1 }, JobPortalSignInMethod.CfrLaunch));
        }
    }
}
