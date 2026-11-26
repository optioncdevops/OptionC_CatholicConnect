namespace CatholicConnect.ParishAcutis.Application.Tests.Services.PasswordReset
{
    /// <summary>
    /// Tests for <see cref="PasswordResetService"/>: the neutral answer of the forgot-password request in every case, that only the hash of the token reaches the repository,
    /// that the token appears only in the mail, and the exact status and message of the check and of the reset.
    /// </summary>
    public partial class PasswordResetServiceTests
    {
        private const string ResetUrl = "https://acutis.example.org/reset-password";
        private const string NewPassword = "N3w!Password";

        private readonly FakePasswordResetRepository _repository = new() { User = new PasswordResetUserResult { UserId = 7, FirstName = "Anna", Email = "anna@example.org" } };
        private readonly FakeSmtpMailService _mail = new();

        [System.Text.RegularExpressions.GeneratedRegex("token=([0-9a-f]{64})")]
        private static partial System.Text.RegularExpressions.Regex TokenInMail { get; }

        private PasswordResetService Service(string resetUrl = ResetUrl)
        {
            return new PasswordResetService(_repository, _mail, Options.Create(new PasswordResetSetting { ResetUrl = resetUrl }), NullLogger<PasswordResetService>.Instance);
        }

        [Fact]
        public async Task ForgotPasswordAsync_ExistingAccount_ReturnsTheNeutralAnswerAndMailsTheLink()
        {
            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(1, _mail.Mails);
            Assert.Equal("anna@example.org", _mail.To);
            Assert.Equal(MailContents.PasswordResetSubject, _mail.Subject);
            Assert.Contains(ResetUrl + "?token=", _mail.Body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ForgotPasswordAsync_SlowMailServer_DoesNotDelayTheAnswer()
        {
            _mail.Gate = new TaskCompletionSource<bool>();

            var answer = Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.True(answer.IsCompleted);
            Assert.Equal(ParishAcutisMessages.ForgotPasswordNeutral, (await answer).StatusMessage);
            Assert.Equal(1, _mail.Mails);
            _mail.Gate.SetResult(true);
        }

        [Fact]
        public async Task ForgotPasswordAsync_ExistingAccount_StoresOnlyTheHashOfTheTokenThatIsInTheMail()
        {
            await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            var match = TokenInMail.Match(_mail.Body!);
            Assert.True(match.Success);
            string token = match.Groups[1].Value;
            Assert.Equal(HashEncryption.Sha256Hex(token), _repository.LastTokenHash);
            Assert.NotEqual(token, _repository.LastTokenHash);
            Assert.Equal(PasswordResetLimits.TokenHashLength, _repository.LastTokenHash!.Length);
        }

        [Fact]
        public async Task ForgotPasswordAsync_TwoRequests_MakeTwoDifferentTokens()
        {
            await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });
            string first = _repository.LastTokenHash!;

            await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.NotEqual(first, _repository.LastTokenHash);
        }

        [Fact]
        public async Task ForgotPasswordAsync_UnknownEmail_ReturnsTheSameAnswerAndSendsNothing()
        {
            _repository.User = null;

            var unknown = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "nobody@example.org" });

            Assert.Equal(ErrorCodes.Success, unknown.StatusCode);
            Assert.Equal(ParishAcutisMessages.ForgotPasswordNeutral, unknown.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_KnownAndUnknownEmail_GiveTheSameStatusAndMessage()
        {
            var known = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });
            _repository.User = null;
            var unknown = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "nobody@example.org" });

            Assert.Equal(known.StatusCode, unknown.StatusCode);
            Assert.Equal(known.StatusMessage, unknown.StatusMessage);
            Assert.Equal(known.ResultData, unknown.ResultData);
        }

        [Fact]
        public async Task ForgotPasswordAsync_EmailWithSpaces_IsTrimmedBeforeTheLookup()
        {
            await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "  anna@example.org  " });

            Assert.Equal("anna@example.org", _repository.CreatedForEmail);
        }

        [Fact]
        public async Task ForgotPasswordAsync_BaseAddressWithAQuery_AppendsTheTokenWithAnAmpersand()
        {
            await Service("https://acutis.example.org/reset?lang=en").ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.Contains("https://acutis.example.org/reset?lang=en&amp;token=", _mail.Body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ForgotPasswordAsync_NoResetAddressConfigured_SendsNoMailAndStillAnswersNeutrally()
        {
            var result = await Service(string.Empty).ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_MailIsOffOrFails_StillAnswersNeutrally()
        {
            _mail.Sent = false;

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(1, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_MailThrows_StillAnswersNeutrally()
        {
            _mail.Throws = true;

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ForgotPasswordNeutral, result.StatusMessage);
        }

        [Fact]
        public async Task ForgotPasswordAsync_RepositoryThrows_ReturnsInternalServerErrorAndSendsNothing()
        {
            _repository.Throws = true;

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task ValidateResetTokenAsync_UsableToken_ReturnsSuccessAndLooksUpTheHash()
        {
            var result = await Service().ValidateResetTokenAsync(new ValidateResetTokenDTO { Token = " abc123 " });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ResetLinkValid, result.StatusMessage);
            Assert.Equal(HashEncryption.Sha256Hex("abc123"), _repository.LastTokenHash);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ValidateResetTokenAsync_UnknownUsedOrExpiredToken_ReturnsUnprocessableEntityWithOneMessage()
        {
            _repository.User = null;

            var result = await Service().ValidateResetTokenAsync(new ValidateResetTokenDTO { Token = "abc123" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ResetLinkInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateResetTokenAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ValidateResetTokenAsync(new ValidateResetTokenDTO { Token = "abc123" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ResetPasswordAsync_UsableToken_ReturnsSuccessAndSendsTheHashAndThePassword()
        {
            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc123", NewPassword = NewPassword, ConfirmPassword = NewPassword });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.PasswordResetSuccessful, result.StatusMessage);
            Assert.Equal(HashEncryption.Sha256Hex("abc123"), _repository.LastTokenHash);
            Assert.Equal(NewPassword, _repository.LastNewPassword);
        }

        [Fact]
        public async Task ResetPasswordAsync_Success_CarriesNoDataSoNoTokenOrPasswordCanLeak()
        {
            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc123", NewPassword = NewPassword, ConfirmPassword = NewPassword });

            Assert.Null(result.ResultData);
            Assert.DoesNotContain("abc123", result.StatusMessage, StringComparison.Ordinal);
            Assert.DoesNotContain(NewPassword, result.StatusMessage, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ResetPasswordAsync_UnknownUsedOrExpiredToken_ReturnsUnprocessableEntityWithTheSameMessageAsTheCheck()
        {
            _repository.ResetRows = 0;

            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc123", NewPassword = NewPassword, ConfirmPassword = NewPassword });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ResetLinkInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task ResetPasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc123", NewPassword = NewPassword, ConfirmPassword = NewPassword });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task Methods_NullBody_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ForgotPasswordAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ValidateResetTokenAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ResetPasswordAsync(null!));
        }

        [Fact]
        public void Messages_AreTitleCaseSentencesThatEndWithAPeriod()
        {
            foreach (string message in new[] { ParishAcutisMessages.ForgotPasswordNeutral, ParishAcutisMessages.ResetLinkInvalid, ParishAcutisMessages.ResetLinkValid, ParishAcutisMessages.PasswordResetSuccessful })
            {
                Assert.EndsWith(".", message, StringComparison.Ordinal);
                Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(char.IsUpper(word[0]), word));
            }
        }
    }
}
