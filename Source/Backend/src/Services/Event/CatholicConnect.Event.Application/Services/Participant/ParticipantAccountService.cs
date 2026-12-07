namespace CatholicConnect.Event.Application.Services.Participant
{
    /// <summary>
    /// Business-logic implementation of IParticipantAccountService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the participant accounts: sign-up and sign-in issue a participant token (IParticipantTokenGenerator, its own audience,
    ///   decision P5-1); passwords are checked in SQL Server (EV10); the e-mail verification code is random, stored hashed and only mailed (P5-3); the participant of
    ///   a signed-in call is UserContextData.UserId of the participant token.
    /// </summary>
    public class ParticipantAccountService(IParticipantRepository repository, IParticipantTokenGenerator tokenGenerator, ISmtpMailService mailService, ICaptchaService captcha, UserContextData userContext, ILogger<ParticipantAccountService> logger): IParticipantAccountService
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The header of the portal and the checkout pre-fill.
        /// Request Flow: ParticipantAccountController.GetProfile() -> ParticipantAccountService.GetProfileAsync() -> IParticipantRepository.GetProfileAsync().
        /// Validation Details: The request must carry a participant (UserContextData.UserId above 0).
        /// Business Logic: An inactive or unknown participant answers UnAuthorized.
        /// Repository Interaction: Calls IParticipantRepository.GetProfileAsync().
        /// Response Details: Success with "Data retrieved successfully." and a ParticipantProfileResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the profile.</returns>
        public async Task<ResultArgs> GetProfileAsync()
        {
            var result = new ResultArgs();
            try
            {
                var profile = userContext.UserId <= 0 ? null : await repository.GetProfileAsync();
                result.StatusCode = profile is null ? ErrorCodes.UnAuthorized : ErrorCodes.Success;
                result.StatusMessage = profile is null ? ErrorMessages.UnAuthorized : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = profile;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantAccountFailed, nameof(GetProfileAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes a new image captcha for the sign-up form.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form of the portal asks for one when it opens and again after a failed or refreshed try.
        /// Request Flow: ParticipantAccountController.GetCaptcha() -> ParticipantAccountService.GetCaptchaAsync() -> ICaptchaService.Create().
        /// Validation Details: None; the call is anonymous and rate limited.
        /// Business Logic: A random code is drawn; only its salted hash is kept for a few minutes and the image holds no readable text.
        /// Repository Interaction: None.
        /// Response Details: Success with a CaptchaChallengeResult (identifier and image); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the captcha.</returns>
        public Task<ResultArgs> GetCaptchaAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = captcha.Create();
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.CaptchaCreateFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return Task.FromResult(result);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a participant account; an e-mail address that already has an account is refused (QA D66) and nobody is signed in to it.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form.
        /// Request Flow: ParticipantAccountController.SignUp() -> ParticipantAccountService.SignUpAsync() -> IParticipantRepository.AddParticipantAsync(), ISmtpMailService.
        /// Validation Details: ParticipantSignUpDTOValidator ran before the action.
        /// Business Logic: The image captcha is checked first (once per captcha): a missing, wrong, expired or used answer answers UnprocessableEntity and nothing is saved. A new account (not verified) answers Created with no data and no token; the participant signs in next. An e-mail already used (-1) answers Conflict with the message to sign in or reset the password and creates nothing.
        /// Repository Interaction: Calls IParticipantRepository.AddParticipantAsync().
        /// Response Details: Created with "Registration received. Please sign in to continue." and no data; Conflict when the e-mail has an account; UnprocessableEntity when the captcha fails; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>ResultArgs with the outcome and no data.</returns>
        public async Task<ResultArgs> SignUpAsync(ParticipantSignUpDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (!captcha.Verify(input.CaptchaId, input.CaptchaAnswer))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = EventMessages.CaptchaFailed;
                    return result;
                }

                var saved = await repository.AddParticipantAsync(input);
                if (saved.Result == (int)ParticipantSaveStatus.Exists)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = EventMessages.ParticipantEmailExists;
                }
                else if (saved.Result > 0)
                {
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = EventMessages.ParticipantSignUpReceived;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantSignUpFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Signs a participant in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: ParticipantAccountController.SignIn() -> ParticipantAccountService.SignInAsync() -> IParticipantRepository.GetSignInAsync(), IParticipantTokenGenerator.
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail and a wrong password answer the same UnAuthorized text "Invalid email or password." (P5-4); a disabled account answers
        /// Forbidden; no password is returned.
        /// Repository Interaction: Calls IParticipantRepository.GetSignInAsync().
        /// Response Details: Success with "Signed in successfully." and a ParticipantSignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>ResultArgs containing the token and the participant.</returns>
        public async Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var row = await repository.GetSignInAsync(input);
                if (row is null || !row.PasswordMatches)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = EventMessages.SignInFailed;
                }
                else if (!row.IsActive)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = EventMessages.ParticipantDisabled;
                }
                else
                {
                    var participant = new ParticipantAccountResult { Id = row.Id, Email = row.Email, FirstName = row.FirstName, LastName = row.LastName, IsEmailVerified = row.IsEmailVerified };
                    var token = tokenGenerator.CreateToken(participant);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = EventMessages.SignedInSuccessfully;
                    result.ResultData = new ParticipantSignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, Participant = participant };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantSignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the password of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant Change Password page.
        /// Request Flow: ParticipantAccountController.ChangePassword() -> ParticipantAccountService.ChangePasswordAsync() -> IParticipantRepository.ChangePasswordAsync().
        /// Validation Details: ChangePasswordDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: The current password is required (P5-5): -3 answers UnprocessableEntity "The current password is incorrect."; 0 (no active account)
        /// answers UnAuthorized.
        /// Repository Interaction: Calls IParticipantRepository.ChangePasswordAsync().
        /// Response Details: Success with "Password changed successfully."; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int outcome = userContext.UserId <= 0 ? (int)ParticipantSaveStatus.NotFound : (await repository.ChangePasswordAsync(input)).Result;
                (result.StatusCode, result.StatusMessage) = (ParticipantSaveStatus)outcome switch
                {
                    ParticipantSaveStatus.Done => (ErrorCodes.Success, EventMessages.PasswordChanged),
                    ParticipantSaveStatus.WrongPassword => (ErrorCodes.UnprocessableEntity, EventMessages.CurrentPasswordIncorrect),
                    ParticipantSaveStatus.NotFound => (ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized),
                    ParticipantSaveStatus.Exists or ParticipantSaveStatus.CodeExpired or ParticipantSaveStatus.CodeWrong or ParticipantSaveStatus.TooManyTries => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantAccountFailed, nameof(ChangePasswordAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes a new e-mail verification code of the signed-in participant and mails it.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Verification Code.
        /// Request Flow: ParticipantAccountController.SendVerificationCode() -> ParticipantAccountService.SendVerificationCodeAsync() -> IParticipantRepository, ISmtpMailService.
        /// Validation Details: The request must carry a participant.
        /// Business Logic: No active account answers UnAuthorized; a verified address answers Conflict; otherwise six random digits (CommonMethods.GenerateOtp,
        /// RandomNumberGenerator) are stored as a hash (valid ParticipantLimits.CodeMinutes) and handed to the mail service (EventMailContents.VerificationBody); the
        /// code is never returned. When the mail is not sent (mail off) the answer says so and the miss is logged.
        /// Repository Interaction: Calls IParticipantRepository.GetProfileAsync() and SaveCodeAsync().
        /// Response Details: Success with "A verification code is sent to your email address."; CustomMessage (HTTP 200) with "The Verification Code Could Not Be Sent.
        /// Please Try Again Later."; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SendVerificationCodeAsync()
        {
            var result = new ResultArgs();
            try
            {
                var profile = userContext.UserId <= 0 ? null : await repository.GetProfileAsync();
                if (profile is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (profile.IsEmailVerified)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = EventMessages.EmailAlreadyVerified;
                }
                else
                {
                    string code = CommonMethods.GenerateOtp(ParticipantLimits.CodeLength);
                    await repository.SaveCodeAsync(code);
                    string body = string.Format(CultureInfo.InvariantCulture, EventMailContents.VerificationBody, WebUtility.HtmlEncode(profile.FirstName), code, ParticipantLimits.CodeMinutes);
                    bool sent = await mailService.SendMailAsync(EventMailContents.VerificationSubject, body, profile.Email);
                    if (!sent)
                    {
                        AppLogger.LogWarning(logger, null, EventLogMessages.VerificationMailNotSent, profile.Id);
                    }

                    result.StatusCode = sent ? ErrorCodes.Success : ErrorCodes.CustomMessage;
                    result.StatusMessage = sent ? EventMessages.VerificationCodeSent : EventMessages.VerificationCodeNotSent;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantAccountFailed, nameof(SendVerificationCodeAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Verifies the e-mail address of the signed-in participant with a code.
        /// </summary>
        /// <remarks>
        /// Purpose: Verify E-mail.
        /// Request Flow: ParticipantAccountController.VerifyEmail() -> ParticipantAccountService.VerifyEmailAsync() -> IParticipantRepository.VerifyCodeAsync().
        /// Validation Details: VerifyEmailDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: -4 (no live code or expired), -5 (wrong) and -7 (too many tries) answer UnprocessableEntity with their message; 0 answers UnAuthorized.
        /// Repository Interaction: Calls IParticipantRepository.VerifyCodeAsync().
        /// Response Details: Success with "Email address verified successfully."; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The code.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> VerifyEmailAsync(VerifyEmailDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int outcome = userContext.UserId <= 0 ? (int)ParticipantSaveStatus.NotFound : (await repository.VerifyCodeAsync(input.Code.Trim())).Result;
                (result.StatusCode, result.StatusMessage) = (ParticipantSaveStatus)outcome switch
                {
                    ParticipantSaveStatus.Done => (ErrorCodes.Success, EventMessages.EmailVerified),
                    ParticipantSaveStatus.CodeExpired => (ErrorCodes.UnprocessableEntity, EventMessages.VerificationCodeExpired),
                    ParticipantSaveStatus.CodeWrong => (ErrorCodes.UnprocessableEntity, EventMessages.VerificationCodeWrong),
                    ParticipantSaveStatus.TooManyTries => (ErrorCodes.UnprocessableEntity, EventMessages.VerificationTooManyTries),
                    ParticipantSaveStatus.NotFound => (ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized),
                    ParticipantSaveStatus.Exists or ParticipantSaveStatus.WrongPassword => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantAccountFailed, nameof(VerifyEmailAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
