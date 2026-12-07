namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="FileLinkService"/>: a link reads back to its own path with forward slashes and expires after LifetimeMinutes; a changed, expired, empty or
    /// other-purpose token is refused.
    /// </summary>
    public class FileLinkServiceTests
    {
        private readonly EphemeralDataProtectionProvider _provider = new();

        [Fact]
        public void CreateLink_ThenReadLink_GivesTheSamePathWithForwardSlashes()
        {
            var links = new FileLinkService(_provider);

            var link = links.CreateLink(@"Seminary/Application/Documents\3\abc.pdf");

            Assert.Equal("Seminary/Application/Documents/3/abc.pdf", link.RelativePath);
            Assert.Equal(link.RelativePath, links.ReadLink(link.Token));
            Assert.InRange(link.ExpiresAt, DateTime.UtcNow.AddMinutes(FileLinkService.LifetimeMinutes - 1), DateTime.UtcNow.AddMinutes(FileLinkService.LifetimeMinutes + 1));
            Assert.DoesNotContain("abc.pdf", link.Token, StringComparison.Ordinal);
        }

        [Fact]
        public void ReadLink_ChangedToken_ReturnsNull()
        {
            var links = new FileLinkService(_provider);
            string token = links.CreateLink("a/b.pdf").Token;

            string changed = token[..^2] + (token[^2] == 'A' ? "B" : "A") + token[^1];

            Assert.Null(links.ReadLink(changed));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-token")]
        public void ReadLink_MissingOrMalformedToken_ReturnsNull(string? token)
        {
            Assert.Null(new FileLinkService(_provider).ReadLink(token));
        }

        [Fact]
        public void ReadLink_ExpiredToken_ReturnsNull()
        {
            string expired = _provider.CreateProtector(FileLinkService.Purpose).ToTimeLimitedDataProtector().Protect("a/b.pdf", DateTimeOffset.UtcNow.AddMinutes(-1));

            Assert.Null(new FileLinkService(_provider).ReadLink(expired));
        }

        [Fact]
        public void ReadLink_TokenOfAnotherPurpose_ReturnsNull()
        {
            string other = _provider.CreateProtector("Another.Purpose").ToTimeLimitedDataProtector().Protect("a/b.pdf", DateTimeOffset.UtcNow.AddMinutes(5));

            Assert.Null(new FileLinkService(_provider).ReadLink(other));
        }

        [Theory]
        [InlineData(@"\a\b\c.pdf", "a/b/c.pdf")]
        [InlineData(" a/b.pdf/ ", "a/b.pdf")]
        [InlineData(null, "")]
        public void ToLinkPath_AnySlashes_GivesForwardSlashesWithoutEnds(string? input, string expected)
        {
            Assert.Equal(expected, FileLinkService.ToLinkPath(input));
        }
    }
}
