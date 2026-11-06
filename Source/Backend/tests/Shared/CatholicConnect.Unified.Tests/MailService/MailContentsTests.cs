namespace CatholicConnect.Unified.Tests.MailService
{
    /// <summary>
    /// Tests for <see cref="MailContents"/>: the branded shell and the mail bodies; every value is HTML-encoded.
    /// </summary>
    public class MailContentsTests
    {
        [Fact]
        public void BrandedShell_Content_IsWrappedInTheShell()
        {
            string html = MailContents.BrandedShell("<p>Body</p>", "info@example.org");

            Assert.StartsWith("<div", html, StringComparison.Ordinal);
            Assert.EndsWith("</div></div>", html, StringComparison.Ordinal);
            Assert.Contains("<p>Body</p>", html, StringComparison.Ordinal);
            Assert.Contains("Disclaimer", html, StringComparison.Ordinal);
        }

        [Fact]
        public void BrandedShell_Content_ComesBeforeTheDisclaimer()
        {
            string html = MailContents.BrandedShell("<p>Body</p>", "info@example.org");

            Assert.True(html.IndexOf("<p>Body</p>", StringComparison.Ordinal) < html.IndexOf("Disclaimer", StringComparison.Ordinal));
        }

        [Fact]
        public void BrandedShell_ContactAddress_IsNamedInTheDisclaimer()
        {
            Assert.Contains("The originating email, info@example.org, is not monitored.", MailContents.BrandedShell("x", "info@example.org"), StringComparison.Ordinal);
        }

        [Fact]
        public void BrandedShell_ContactAddressWithSpaces_IsTrimmed()
        {
            Assert.Contains("email, info@example.org, is", MailContents.BrandedShell("x", "  info@example.org  "), StringComparison.Ordinal);
        }

        [Fact]
        public void BrandedShell_ContactAddressWithMarkup_IsHtmlEncoded()
        {
            string html = MailContents.BrandedShell("x", "a&b<c>@example.org");

            Assert.Contains("a&amp;b&lt;c&gt;@example.org", html, StringComparison.Ordinal);
            Assert.DoesNotContain("a&b<c>", html, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void BrandedShell_BlankContactAddress_UsesTheNoReplyAddress(string? contact)
        {
            Assert.Contains("noreply@example.com", MailContents.BrandedShell("x", contact), StringComparison.Ordinal);
        }

        [Fact]
        public void NewUserCredentials_Values_AreAllInTheBody()
        {
            string html = MailContents.NewUserCredentials("Catholic Connect", "Maria", "maria.r", "Temp#123", "https://portal.example.org/login");

            Assert.Contains("Hello Maria,", html, StringComparison.Ordinal);
            Assert.Contains("<strong>Catholic Connect</strong>", html, StringComparison.Ordinal);
            Assert.Contains("<strong>Username:</strong> maria.r", html, StringComparison.Ordinal);
            Assert.Contains("<strong>Temporary password:</strong> Temp#123", html, StringComparison.Ordinal);
            Assert.Contains("<a href=\"https://portal.example.org/login\">Open login page</a>", html, StringComparison.Ordinal);
            Assert.Contains("choose a new password", html, StringComparison.Ordinal);
        }

        [Fact]
        public void NewUserCredentials_ValuesWithMarkup_AreHtmlEncoded()
        {
            string html = MailContents.NewUserCredentials("<b>Label</b>", "<script>alert(1)</script>", "u&ser", "pa\"ss<>", "https://x.org/?a=1&b=\"2\"");

            Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<b>Label</b>", html, StringComparison.Ordinal);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html, StringComparison.Ordinal);
            Assert.Contains("&lt;b&gt;Label&lt;/b&gt;", html, StringComparison.Ordinal);
            Assert.Contains("u&amp;ser", html, StringComparison.Ordinal);
            Assert.Contains("pa&quot;ss&lt;&gt;", html, StringComparison.Ordinal);
            Assert.Contains("href=\"https://x.org/?a=1&amp;b=&quot;2&quot;\"", html, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void NewUserCredentials_BlankLoginAddress_LeavesTheLinkOut(string? loginAddress)
        {
            string html = MailContents.NewUserCredentials("App", "Ann", "ann", "pw", loginAddress);

            Assert.DoesNotContain("Open login page", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<a ", html, StringComparison.Ordinal);
        }

        [Fact]
        public void NewUserCredentials_LoginAddressWithSpaces_IsTrimmed()
        {
            string html = MailContents.NewUserCredentials("App", "Ann", "ann", "pw", "  https://portal.example.org  ");

            Assert.Contains("href=\"https://portal.example.org\"", html, StringComparison.Ordinal);
        }

        [Fact]
        public void PasswordResetCode_Values_AreAllInTheBody()
        {
            string html = MailContents.PasswordResetCode("Maria", "482913", 15);

            Assert.Contains("Hello Maria,", html, StringComparison.Ordinal);
            Assert.Contains(">482913</p>", html, StringComparison.Ordinal);
            Assert.Contains("The code expires in 15 minutes", html, StringComparison.Ordinal);
            Assert.Contains("can only be used once", html, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void PasswordResetCode_NoFirstName_GreetsWithoutAName(string? firstName)
        {
            Assert.Contains("<p>Hello,</p>", MailContents.PasswordResetCode(firstName, "1", 5), StringComparison.Ordinal);
        }

        [Fact]
        public void PasswordResetCode_FirstNameWithSpaces_IsTrimmed()
        {
            Assert.Contains("<p>Hello Maria,</p>", MailContents.PasswordResetCode("  Maria  ", "1", 5), StringComparison.Ordinal);
        }

        [Fact]
        public void PasswordResetCode_ValuesWithMarkup_AreHtmlEncoded()
        {
            string html = MailContents.PasswordResetCode("<i>Maria</i>", "<b>1</b>", 5);

            Assert.DoesNotContain("<i>Maria</i>", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<b>1</b>", html, StringComparison.Ordinal);
            Assert.Contains("&lt;i&gt;Maria&lt;/i&gt;", html, StringComparison.Ordinal);
            Assert.Contains("&lt;b&gt;1&lt;/b&gt;", html, StringComparison.Ordinal);
        }
    }
}
