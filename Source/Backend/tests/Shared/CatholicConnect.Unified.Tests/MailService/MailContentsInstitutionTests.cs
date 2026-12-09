namespace CatholicConnect.Unified.Tests.MailService
{
    /// <summary>
    /// Tests for the Institution portal mails of <see cref="MailContents"/> (Institutions phase IN2): <see cref="MailContents.InstitutionInvitation"/> carries the set-password link and its
    /// expiry, <see cref="MailContents.InstitutionAccessGranted"/> carries the sign-in link and no token; names, institution and links are HTML-encoded.
    /// </summary>
    public class MailContentsInstitutionTests
    {
        [Fact]
        public void InstitutionInvitation_LinkInstitutionAndExpiry_AreInTheBody()
        {
            string html = MailContents.InstitutionInvitation("Anna", "St Mary School", "https://example.org/set-password?token=abc", 7);

            Assert.Contains("<a href=\"https://example.org/set-password?token=abc\">", html, StringComparison.Ordinal);
            Assert.Contains("St Mary School", html, StringComparison.Ordinal);
            Assert.Contains("expires in 7 days", html, StringComparison.Ordinal);
            Assert.Contains("Hello Anna,", html, StringComparison.Ordinal);
        }

        [Fact]
        public void InstitutionInvitation_Markup_IsHtmlEncoded()
        {
            string html = MailContents.InstitutionInvitation("<b>Anna</b>", "<script>x</script>", "https://example.org/\"><script>y</script>", 7);

            Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void InstitutionInvitation_NoFirstName_GreetsWithoutAName()
        {
            Assert.Contains("<p>Hello,</p>", MailContents.InstitutionInvitation(null, "St Mary School", "https://example.org/s", 7), StringComparison.Ordinal);
        }

        [Fact]
        public void InstitutionInvitation_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => MailContents.InstitutionInvitation("Anna", null!, "https://example.org/s", 7));
            Assert.Throws<ArgumentNullException>(() => MailContents.InstitutionInvitation("Anna", "St Mary School", null!, 7));
        }

        [Fact]
        public void InstitutionAccessGranted_SignInLinkAndInstitution_AreInTheBody()
        {
            string html = MailContents.InstitutionAccessGranted("Anna", "St Mary Hospital", "https://example.org/login");

            Assert.Contains("<a href=\"https://example.org/login\">", html, StringComparison.Ordinal);
            Assert.Contains("St Mary Hospital", html, StringComparison.Ordinal);
            Assert.DoesNotContain("token", html, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void InstitutionAccessGranted_Markup_IsHtmlEncoded()
        {
            Assert.DoesNotContain("<script>", MailContents.InstitutionAccessGranted("Anna", "<script>x</script>", "https://example.org/login"), StringComparison.Ordinal);
        }

        [Fact]
        public void InstitutionAccessGranted_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => MailContents.InstitutionAccessGranted("Anna", null!, "https://example.org/login"));
            Assert.Throws<ArgumentNullException>(() => MailContents.InstitutionAccessGranted("Anna", "St Mary Hospital", null!));
        }

        [Fact]
        public void Subjects_AreTitleCase()
        {
            Assert.Equal("You Are Invited To The Catholic Connect Institution Portal", MailContents.InstitutionInvitationSubject);
            Assert.Equal("You Have Access To An Institution In Catholic Connect", MailContents.InstitutionAccessSubject);
        }
    }
}
