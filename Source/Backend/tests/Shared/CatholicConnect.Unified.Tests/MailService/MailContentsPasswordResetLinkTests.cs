namespace CatholicConnect.Unified.Tests.MailService
{
    /// <summary>
    /// Tests for <see cref="MailContents.PasswordResetLink"/> and <see cref="MailContents.PasswordResetSubject"/>: the link and the first name are HTML-encoded, the expiry is stated, and the body says the link works once.
    /// </summary>
    public class MailContentsPasswordResetLinkTests
    {
        [Fact]
        public void PasswordResetLink_Link_IsTheTargetOfTheButtonLink()
        {
            string html = MailContents.PasswordResetLink("Anna", "https://example.org/reset?token=abc", 30);

            Assert.Contains("<a href=\"https://example.org/reset?token=abc\">", html, StringComparison.Ordinal);
        }

        [Fact]
        public void PasswordResetLink_LinkWithAnAmpersand_IsHtmlEncoded()
        {
            string html = MailContents.PasswordResetLink("Anna", "https://example.org/reset?lang=en&token=abc", 30);

            Assert.Contains("href=\"https://example.org/reset?lang=en&amp;token=abc\"", html, StringComparison.Ordinal);
        }

        [Fact]
        public void PasswordResetLink_LinkWithMarkup_CannotBreakOutOfTheAttribute()
        {
            string html = MailContents.PasswordResetLink("Anna", "https://example.org/\"><script>x</script>", 30);

            Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void PasswordResetLink_FirstName_IsGreetedAndHtmlEncoded()
        {
            Assert.Contains("Hello Anna,", MailContents.PasswordResetLink("Anna", "https://example.org/r", 30), StringComparison.Ordinal);
            Assert.DoesNotContain("<b>", MailContents.PasswordResetLink("<b>Anna</b>", "https://example.org/r", 30), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void PasswordResetLink_NoFirstName_GreetsWithoutAName(string? firstName)
        {
            Assert.Contains("Hello,", MailContents.PasswordResetLink(firstName, "https://example.org/r", 30), StringComparison.Ordinal);
        }

        [Fact]
        public void PasswordResetLink_ExpiryAndSingleUse_AreStated()
        {
            string html = MailContents.PasswordResetLink("Anna", "https://example.org/r", 30);

            Assert.Contains("expires in 30 minutes", html, StringComparison.Ordinal);
            Assert.Contains("can only be used once", html, StringComparison.Ordinal);
        }

        [Fact]
        public void PasswordResetLink_NullLink_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => MailContents.PasswordResetLink("Anna", null!, 30));
        }

        [Fact]
        public void PasswordResetSubject_IsATitleCaseSubjectWithoutAToken()
        {
            Assert.Equal("Reset Your Catholic Connect Password", MailContents.PasswordResetSubject);
        }
    }
}
