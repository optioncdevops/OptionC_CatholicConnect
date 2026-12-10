namespace CatholicConnect.Event.Application.Tests.Services.PasswordReset
{
    /// <summary>
    /// Tests for <see cref="PasswordResetService"/>: the neutral answer of the forgot-password flow, the token that only reaches the database
    /// as a hash and the mail as a link, and the single-use reset.
    /// </summary>
    public class PasswordResetServiceTests
    {
        private readonly FakePasswordResetRepository _repository = new();
        private readonly FakeBackgroundMailOutbox _mail = new();

        private const string EventSite = "https://event.newoptionc.com";

        private readonly FakeRequestOrigin _origin = new() { Origin = EventSite };

        private PasswordResetService Service(string allowOrigin = EventSite, string environment = "Production")
        {
            var host = new HostingEnvironment { EnvironmentName = environment };
            return new PasswordResetService(_repository, _mail, Options.Create(new SmtpMailConfig { DisplayName = "EventGive" }), Options.Create(new CorsSetting { AllowOrigin = allowOrigin }), _origin, host, NullLogger<PasswordResetService>.Instance);
        }

        [Fact]
        public async Task ForgotPasswordAsync_UnknownEmail_ReturnsTheNeutralMessageAndSendsNothing()
        {
            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = " nobody@example.org " });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal("nobody@example.org", _repository.Email);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_KnownEmail_MailsALinkWhoseTokenHashesToTheStoredHash()
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal("user@example.org", _mail.Last?.To);
            string body = Assert.IsType<string>(_mail.Last?.Body);
            Assert.Equal("Reset Your EventGive Password", _mail.Last?.Subject);
            Assert.Contains("your EventGive account", body, StringComparison.Ordinal);
            Assert.Contains("expires in 24 hours", body, StringComparison.Ordinal);
            Assert.DoesNotContain("Catholic Connect", body, StringComparison.Ordinal);
            int start = body.IndexOf("token=", StringComparison.Ordinal) + "token=".Length;
            string token = body.Substring(start, PasswordResetLimits.TokenByteLength * 2);
            Assert.Equal(HashEncryption.Sha256Hex(token), _repository.TokenHash);
            Assert.NotEqual(token, _repository.TokenHash);
        }

        [Fact]
        public async Task ForgotPasswordAsync_KnownEmail_OnlyQueuesTheMailSoTheAnswerNeverWaitsForTheMailServer()
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };

            var result = await Service(environment: "Development").ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(1, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_TrustedOrigin_MailsALinkOnThatSiteWithTheResetPagePath()
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };

            await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            string body = Assert.IsType<string>(_mail.Last?.Body);
            Assert.Contains(EventSite + "/reset-password?token=", body, StringComparison.Ordinal);
            Assert.DoesNotContain("diocese", body, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// A trailing slash and the letter case of the Origin header or of the configured list do not matter; one of several listed origins is enough.
        /// </summary>
        /// <param name="origin">The Origin header of the request.</param>
        /// <param name="allowOrigin">The configured Cors:AllowOrigin value.</param>
        /// <returns>A task that completes when the test has run.</returns>
        [Theory]
        [InlineData("https://event.newoptionc.com/", "https://event.newoptionc.com")]
        [InlineData("HTTPS://EVENT.NEWOPTIONC.COM", "https://event.newoptionc.com/")]
        [InlineData("https://event.newoptionc.com", "https://other.example.org, https://event.newoptionc.com")]
        public async Task ForgotPasswordAsync_TrustedOriginInAnyWriting_MailsTheLink(string origin, string allowOrigin)
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };
            _origin.Origin = origin;

            await Service(allowOrigin).ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(1, _mail.Mails);
            Assert.Contains("/reset-password?token=", Assert.IsType<string>(_mail.Last?.Body), StringComparison.Ordinal);
        }

        /// <summary>
        /// A missing origin, an origin that is not listed (another product's site, an attacker's site, a look-alike with user info), a wildcard list and an empty list build no link and send no mail,
        /// and the answer is the same neutral message.
        /// </summary>
        /// <param name="origin">The Origin header of the request.</param>
        /// <param name="allowOrigin">The configured Cors:AllowOrigin value.</param>
        /// <returns>A task that completes when the test has run.</returns>
        [Theory]
        [InlineData("", "https://event.newoptionc.com")]
        [InlineData("https://chms-diocese.newoptionc.com", "https://event.newoptionc.com")]
        [InlineData("https://evil.example.org", "https://event.newoptionc.com")]
        [InlineData("https://event.newoptionc.com@evil.example.org", "https://event.newoptionc.com")]
        [InlineData("https://event.newoptionc.com.evil.example.org", "https://event.newoptionc.com")]
        [InlineData("https://evil.example.org", "*")]
        [InlineData("https://event.newoptionc.com", "")]
        [InlineData("http://localhost:5185", "https://event.newoptionc.com")]
        public async Task ForgotPasswordAsync_MissingOrUntrustedOrigin_SendsNothingAndAnswersTheNeutralMessage(string origin, string allowOrigin)
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };
            _origin.Origin = origin;

            var result = await Service(allowOrigin).ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        [Theory]
        [InlineData("http://localhost:5185")]
        [InlineData("https://localhost:5185")]
        [InlineData("http://127.0.0.1:5185")]
        public async Task ForgotPasswordAsync_LoopbackOriginInDevelopmentWithNoList_MailsTheLink(string origin)
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };
            _origin.Origin = origin;

            await Service(allowOrigin: string.Empty, environment: "Development").ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Contains(origin + "/reset-password?token=", Assert.IsType<string>(_mail.Last?.Body), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("https://evil.example.org")]
        [InlineData("http://localhost@evil.example.org")]
        public async Task ForgotPasswordAsync_NonLoopbackOriginInDevelopment_SendsNothing(string origin)
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };
            _origin.Origin = origin;

            await Service(allowOrigin: string.Empty, environment: "Development").ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ResetPasswordAsync_UsableToken_ReturnsSuccessAndPassesOnlyTheHash()
        {
            _repository.ResetRows = 1;

            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = " abc ", NewPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.PasswordResetSuccessful, result.StatusMessage);
            Assert.Equal(HashEncryption.Sha256Hex("abc"), _repository.TokenHash);
            Assert.Equal("N3w!Password", _repository.NewPassword);
        }

        [Fact]
        public async Task ResetPasswordAsync_UnknownUsedOrExpiredToken_ReturnsUnprocessableEntity()
        {
            _repository.ResetRows = 0;

            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc", NewPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EventMessages.ResetLinkInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task ResetPasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc", NewPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
