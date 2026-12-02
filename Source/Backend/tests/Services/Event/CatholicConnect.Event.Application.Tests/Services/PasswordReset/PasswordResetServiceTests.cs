namespace CatholicConnect.Event.Application.Tests.Services.PasswordReset
{
    /// <summary>
    /// Tests for <see cref="PasswordResetService"/>: the neutral answer of the forgot-password flow, the token that only reaches the database
    /// as a hash and the mail as a link, and the single-use reset.
    /// </summary>
    public class PasswordResetServiceTests
    {
        private readonly FakePasswordResetRepository _repository = new();
        private readonly FakeSmtpMailService _mail = new();

        private PasswordResetService Service(string resetUrl = "http://localhost:5185/reset-password", string environment = "Production")
        {
            var host = new HostingEnvironment { EnvironmentName = environment };
            return new PasswordResetService(_repository, _mail, Options.Create(new SmtpMailConfig { DisplayName = "EventGive" }), Options.Create(new PasswordResetSetting { ResetUrl = resetUrl }), host, NullLogger<PasswordResetService>.Instance);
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
            _mail.Sent = true;

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal("user@example.org", _mail.To);
            string body = Assert.IsType<string>(_mail.Body);
            Assert.Equal("Reset Your EventGive Password", _mail.Subject);
            Assert.Contains("your EventGive account", body, StringComparison.Ordinal);
            Assert.Contains("expires in 24 hours", body, StringComparison.Ordinal);
            Assert.DoesNotContain("Catholic Connect", body, StringComparison.Ordinal);
            int start = body.IndexOf("token=", StringComparison.Ordinal) + "token=".Length;
            string token = body.Substring(start, PasswordResetLimits.TokenByteLength * 2);
            Assert.Equal(HashEncryption.Sha256Hex(token), _repository.TokenHash);
            Assert.NotEqual(token, _repository.TokenHash);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task ForgotPasswordAsync_MailOffOrFailing_StillAnswersTheNeutralMessage(bool sent, bool throws)
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };
            _mail.Sent = sent;
            _mail.Throws = throws;

            var result = await Service(environment: "Development").ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(1, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_NoResetUrl_SendsNothingAndAnswersTheNeutralMessage()
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };

            var result = await Service(resetUrl: string.Empty).ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(EventMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        /// <summary>
        /// A placeholder or relative reset address (not an absolute http or https address) builds no link and sends no mail.
        /// </summary>
        /// <param name="resetUrl">The configured reset address.</param>
        /// <returns>A task that completes when the test has run.</returns>
        [Theory]
        [InlineData("<set-at-deployment>")]
        [InlineData("/reset-password")]
        [InlineData("ftp://event.example.org/reset-password")]
        public async Task ForgotPasswordAsync_UnusableResetUrl_SendsNothingAndAnswersTheNeutralMessage(string resetUrl)
        {
            _repository.User = new PasswordResetUserResult { UserId = 7, FirstName = "First", Email = "user@example.org" };

            var result = await Service(resetUrl: resetUrl).ForgotPasswordAsync(new ForgotPasswordDTO { Email = "user@example.org" });

            Assert.Equal(EventMessages.ForgotPasswordNeutral, result.StatusMessage);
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
