namespace CatholicConnect.Event.Application.Tests.Services.Participant
{
    /// <summary>
    /// Tests for <see cref="ParticipantAccountService"/>: the profile, the sign-up (the same answer and no token for a new and for a used e-mail), the sign-in (same text for an unknown e-mail
    /// and a wrong password, disabled account), the password change, the verification code (random six digits, mailed, never returned; already verified; mail off)
    /// and the verification with every procedure code, the unauthenticated refusals and the exception paths.
    /// </summary>
    public class ParticipantAccountServiceTests
    {
        private readonly FakeParticipantRepository _repository = new();
        private readonly FakeParticipantTokenGenerator _tokens = new();
        private readonly FakeMailService _mail = new();
        private readonly FakeCaptchaService _captcha = new();

        private ParticipantAccountService Service(UserContextData? user = null)
        {
            return new ParticipantAccountService(_repository, _tokens, _mail, _captcha, user ?? TestUsers.SignedIn(), NullLogger<ParticipantAccountService>.Instance);
        }

        private static ParticipantSignUpDTO SignUp()
        {
            return new ParticipantSignUpDTO { Email = " ann@x.org ", Password = "Secret#123", ConfirmPassword = "Secret#123", FirstName = " Ann ", LastName = " Lee ", Phone = "5", AddressLine1 = "1 Road", City = "Town", ZipCode = "1" };
        }

        [Fact]
        public async Task GetProfileAsync_ActiveParticipant_ReturnsTheProfile()
        {
            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Profile, result.ResultData);
        }

        [Fact]
        public async Task GetProfileAsync_NoParticipantOrNoAccount_ReturnsUnAuthorized()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetProfileAsync();
            Assert.Empty(_repository.CallNames);
            _repository.Profile = null;
            var missing = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, missing.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, missing.StatusMessage);
        }

        [Fact]
        public async Task GetProfileAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SignUpAsync_CaptchaRight_ChecksTheCaptchaAndSavesTheAccount()
        {
            var input = SignUp();
            input.CaptchaId = "id-1";
            input.CaptchaAnswer = "AB234";

            var result = await Service(TestUsers.Anonymous()).SignUpAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(EventMessages.ParticipantSignUpReceived, result.StatusMessage);
            Assert.Equal([("id-1", "AB234")], _captcha.Verified);
            Assert.NotEmpty(_repository.CallNames);
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("id-1", "wrong")]
        public async Task SignUpAsync_CaptchaMissingWrongExpiredOrUsed_AnswersUnprocessableAndSavesNothing(string? id, string? answer)
        {
            _captcha.Accepts = false;
            var input = SignUp();
            input.CaptchaId = id;
            input.CaptchaAnswer = answer;

            var result = await Service(TestUsers.Anonymous()).SignUpAsync(input);

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EventMessages.CaptchaFailed, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_repository.CallNames);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task GetCaptchaAsync_Anonymous_ReturnsAFreshCaptcha()
        {
            var result = await Service(TestUsers.Anonymous()).GetCaptchaAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var captcha = Assert.IsType<CaptchaChallengeResult>(result.ResultData);
            Assert.Equal("id-1", captcha.CaptchaId);
            Assert.StartsWith("data:image/svg+xml;base64,", captcha.Image, StringComparison.Ordinal);
            Assert.Equal(1, _captcha.Created);
        }

        [Fact]
        public async Task GetCaptchaAsync_CaptchaThrows_ReturnsInternalServerError()
        {
            _captcha.Throws = true;

            var result = await Service(TestUsers.Anonymous()).GetCaptchaAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SignUpAsync_NewEmail_AnswersTheNeutralTextWithNoTokenAndSendsNoMail()
        {
            var result = await Service(TestUsers.Anonymous()).SignUpAsync(SignUp());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(EventMessages.ParticipantSignUpReceived, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_tokens.Signed);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task SignUpAsync_ExistingEmail_AnswersConflictAndSignsNobodyIn()
        {
            _repository.Outcome = new TicketingSaveResult { Result = -1 };

            var result = await Service(TestUsers.Anonymous()).SignUpAsync(SignUp());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.ParticipantEmailExists, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_tokens.Signed);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task SignUpAsync_ProcedureFails_AnswersSaveFailedAndIssuesNoToken()
        {
            _repository.Outcome = new TicketingSaveResult { Result = 0 };

            var result = await Service(TestUsers.Anonymous()).SignUpAsync(SignUp());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Null(_tokens.Signed);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task SignUpAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(TestUsers.Anonymous()).SignUpAsync(SignUp());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_RightPassword_ReturnsTheTokenAndNoPassword()
        {
            var input = new SignInDTO { Email = "ann@x.org", Password = "Secret#123" };

            var result = await Service(TestUsers.Anonymous()).SignInAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.SignedInSuccessfully, result.StatusMessage);
            var answer = Assert.IsType<ParticipantSignInResult>(result.ResultData);
            Assert.Equal("participant-token", answer.Token);
            Assert.IsNotType<ParticipantSignInRow>(answer.Participant);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SignInAsync_UnknownEmailOrWrongPassword_AnswersTheSameUnAuthorizedText()
        {
            _repository.SignInRow = null;
            var unknown = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "x@x.org", Password = "a" });
            _repository.SignInRow = new ParticipantSignInRow { Id = 4, IsActive = true, PasswordMatches = false };
            var wrong = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "ann@x.org", Password = "a" });

            Assert.Equal((ErrorCodes.UnAuthorized, EventMessages.SignInFailed), (unknown.StatusCode, unknown.StatusMessage));
            Assert.Equal((ErrorCodes.UnAuthorized, EventMessages.SignInFailed), (wrong.StatusCode, wrong.StatusMessage));
            Assert.Null(_tokens.Signed);
        }

        [Fact]
        public async Task SignInAsync_DisabledAccount_ReturnsForbidden()
        {
            _repository.SignInRow = new ParticipantSignInRow { Id = 4, IsActive = false, PasswordMatches = true };

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "ann@x.org", Password = "a" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(EventMessages.ParticipantDisabled, result.StatusMessage);
            Assert.Null(_tokens.Signed);
        }

        [Fact]
        public async Task SignInAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "ann@x.org", Password = "a" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, EventMessages.PasswordChanged)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, EventMessages.CurrentPasswordIncorrect)]
        [InlineData(0, ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ChangePasswordAsync_ProcedureOutcome_MapsTheCode(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = "a", NewPassword = "B#cdefg1", ConfirmPassword = "B#cdefg1" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task ChangePasswordAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).ChangePasswordAsync(new ChangePasswordDTO());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().ChangePasswordAsync(new ChangePasswordDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task SendVerificationCodeAsync_MailSent_StoresSixDigitsAndMailsThemEncoded()
        {
            _mail.Accepts.Add("ann@x.org");

            var result = await Service().SendVerificationCodeAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.VerificationCodeSent, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Matches(@"^\d{6}$", _repository.ReceivedCode);
            Assert.Contains(_repository.ReceivedCode!, _mail.LastBody, StringComparison.Ordinal);
            Assert.Contains("Ann &lt;b&gt;", _mail.LastBody, StringComparison.Ordinal);
            Assert.Equal(["ann@x.org"], _mail.Asked);
        }

        [Fact]
        public async Task SendVerificationCodeAsync_MailOff_StoresTheCodeAndSaysItWasNotSent()
        {
            var result = await Service().SendVerificationCodeAsync();

            Assert.Equal(ErrorCodes.CustomMessage, result.StatusCode);
            Assert.Equal(EventMessages.VerificationCodeNotSent, result.StatusMessage);
            Assert.Contains(nameof(IParticipantRepository.SaveCodeAsync), _repository.CallNames);
        }

        [Fact]
        public async Task SendVerificationCodeAsync_AlreadyVerified_ReturnsConflictAndStoresNothing()
        {
            _repository.Profile!.IsEmailVerified = true;

            var result = await Service().SendVerificationCodeAsync();

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.EmailAlreadyVerified, result.StatusMessage);
            Assert.DoesNotContain(nameof(IParticipantRepository.SaveCodeAsync), _repository.CallNames);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task SendVerificationCodeAsync_NoParticipantNoAccountOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).SendVerificationCodeAsync();
            _repository.Profile = null;
            var missing = await Service().SendVerificationCodeAsync();
            _repository.Throws = true;
            var failed = await Service().SendVerificationCodeAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, missing.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, EventMessages.EmailVerified)]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, EventMessages.VerificationCodeExpired)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.VerificationCodeWrong)]
        [InlineData(-7, ErrorCodes.UnprocessableEntity, EventMessages.VerificationTooManyTries)]
        [InlineData(0, ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized)]
        [InlineData(-3, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task VerifyEmailAsync_ProcedureOutcome_MapsTheCode(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().VerifyEmailAsync(new VerifyEmailDTO { Code = " 123456 " });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal("123456", _repository.ReceivedCode);
        }

        [Fact]
        public async Task VerifyEmailAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).VerifyEmailAsync(new VerifyEmailDTO { Code = "123456" });
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().VerifyEmailAsync(new VerifyEmailDTO { Code = "123456" });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }
    }
}
