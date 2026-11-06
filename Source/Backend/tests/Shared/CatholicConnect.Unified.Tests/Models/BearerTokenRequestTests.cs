namespace CatholicConnect.Unified.Tests.Models
{
    /// <summary>
    /// Tests for <see cref="BearerTokenRequest"/>: the defaults of a remote sign-in request.
    /// </summary>
    public class BearerTokenRequestTests
    {
        [Fact]
        public void New_NoValues_HasTheDocumentedDefaults()
        {
            var request = new BearerTokenRequest();

            Assert.Equal(string.Empty, request.TokenUrl);
            Assert.Empty(request.Credentials);
            Assert.Equal(string.Empty, request.FallbackToken);
            Assert.Equal(1, request.RefreshMarginMinutes);
            Assert.Equal(4, request.DefaultLifetimeHours);
            Assert.False(request.ThrowOnFailure);
            Assert.False(request.ForceRefresh);
        }

        [Fact]
        public void Credentials_TwoRequests_DoNotShareTheDictionary()
        {
            var first = new BearerTokenRequest();
            var second = new BearerTokenRequest();

            first.Credentials["userName"] = "a";

            Assert.Empty(second.Credentials);
        }
    }
}
