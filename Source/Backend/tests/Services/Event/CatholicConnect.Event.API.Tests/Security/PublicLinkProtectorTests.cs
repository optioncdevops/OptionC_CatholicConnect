namespace CatholicConnect.Event.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="PublicLinkProtector"/>: the short token of a public event link round-trips, never shows the identifier, is the same for the same event, and refuses a token that
    /// was altered, invented or made with another signing key.
    /// </summary>
    public class PublicLinkProtectorTests
    {
        private const string Key = "a-test-signing-key-of-at-least-32-characters";

        private static PublicLinkProtector Protector(string key = Key)
        {
            return new PublicLinkProtector(Options.Create(new JWTSetting { SecurityKey = key }));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(203492)]
        [InlineData(int.MaxValue)]
        public void Unprotect_TokenOfProtect_ReturnsTheEventId(int eventId)
        {
            var protector = Protector();

            Assert.Equal(eventId, protector.Unprotect(protector.Protect(eventId)));
        }

        [Fact]
        public void Protect_AnyEvent_IsShortUrlSafeAndHidesTheId()
        {
            string token = Protector().Protect(203492);

            Assert.Equal(14, token.Length);
            Assert.Matches("^[A-Za-z0-9_-]+$", token);
            Assert.DoesNotContain("203492", token, StringComparison.Ordinal);
        }

        [Fact]
        public void Protect_SameEventTwice_GivesTheSameToken()
        {
            var protector = Protector();

            Assert.Equal(protector.Protect(7), protector.Protect(7));
            Assert.NotEqual(protector.Protect(7), protector.Protect(8));
        }

        [Fact]
        public void Unprotect_TokenOfAnotherKey_ReturnsNull()
        {
            string token = Protector().Protect(7);

            Assert.Null(Protector("another-test-signing-key-of-32-or-more-chars").Unprotect(token));
        }

        [Fact]
        public void Unprotect_AlteredToken_ReturnsNull()
        {
            var protector = Protector();
            string token = protector.Protect(7);
            string altered = (token[0] == 'A' ? 'B' : 'A') + token[1..];

            Assert.Null(protector.Unprotect(altered));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("short")]
        [InlineData("this-token-is-far-too-long")]
        [InlineData("!!!!!!!!!!!!!!")]
        public void Unprotect_InvalidText_ReturnsNull(string token)
        {
            Assert.Null(Protector().Unprotect(token));
        }
    }
}
