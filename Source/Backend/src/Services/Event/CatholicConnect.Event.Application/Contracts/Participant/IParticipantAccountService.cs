namespace CatholicConnect.Event.Application.Contracts.Participant
{
    /// <summary>
    /// Service contract of the participant accounts of the public portal in the Event microservice: sign-up, sign-in, profile, password change and e-mail
    /// verification (decisions P5-1 to P5-5). The participant of a signed-in call is the one of the participant token.
    /// </summary>
    public interface IParticipantAccountService
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The header of the portal and the checkout pre-fill.
        /// Request Flow: ParticipantAccountController.GetProfile() -> IParticipantAccountService.GetProfileAsync() -> IParticipantRepository.GetProfileAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: An inactive or unknown participant answers UnAuthorized.
        /// Repository Interaction: Calls IParticipantRepository.GetProfileAsync().
        /// Response Details: Success with a ParticipantProfileResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the profile.</returns>
        Task<ResultArgs> GetProfileAsync();

        /// <summary>
        /// Makes a new image captcha for the sign-up form.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form of the portal.
        /// Request Flow: ParticipantAccountController.GetCaptcha() -> IParticipantAccountService.GetCaptchaAsync() -> ICaptchaService.Create().
        /// Validation Details: None; the call is anonymous and rate limited.
        /// Business Logic: A random code is drawn; only its salted hash is kept for a few minutes and the image holds no readable text.
        /// Repository Interaction: None.
        /// Response Details: Success with a CaptchaChallengeResult (identifier and image); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the captcha.</returns>
        Task<ResultArgs> GetCaptchaAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a participant account (security review M3: the answer never tells whether the e-mail address already had one).
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form.
        /// Request Flow: ParticipantAccountController.SignUp() -> IParticipantAccountService.SignUpAsync() -> IParticipantRepository.AddParticipantAsync().
        /// Validation Details: ParticipantSignUpDTOValidator ran before the action.
        /// Business Logic: When the captcha is on, a missing or invalid captcha token is refused first (UnprocessableEntity) and nothing is saved. A new account and a used e-mail answer the same Created text with no data and no token; the participant signs in next.
        /// Repository Interaction: Calls IParticipantRepository.AddParticipantAsync().
        /// Response Details: Created with the neutral text and no data; UnprocessableEntity when the captcha fails; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>ResultArgs with the neutral outcome and no data.</returns>
        Task<ResultArgs> SignUpAsync(ParticipantSignUpDTO input);

        /// <summary>
        /// Signs a participant in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: ParticipantAccountController.SignIn() -> IParticipantAccountService.SignInAsync() -> IParticipantRepository.GetSignInAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail and a wrong password answer the same UnAuthorized text (P5-4); a disabled account answers Forbidden.
        /// Repository Interaction: Calls IParticipantRepository.GetSignInAsync().
        /// Response Details: Success with a ParticipantSignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>ResultArgs containing the token and the participant.</returns>
        Task<ResultArgs> SignInAsync(SignInDTO input);

        /// <summary>
        /// Changes the password of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant Change Password page.
        /// Request Flow: ParticipantAccountController.ChangePassword() -> IParticipantAccountService.ChangePasswordAsync() -> IParticipantRepository.ChangePasswordAsync().
        /// Validation Details: ChangePasswordDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: The current password is required (P5-5).
        /// Repository Interaction: Calls IParticipantRepository.ChangePasswordAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity (current password wrong); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input);

        /// <summary>
        /// Makes a new e-mail verification code of the signed-in participant and mails it.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Verification Code.
        /// Request Flow: ParticipantAccountController.SendVerificationCode() -> IParticipantAccountService.SendVerificationCodeAsync() -> IParticipantRepository, ISmtpMailService.
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A verified address answers Conflict; the code is six random digits, stored hashed and never returned (P5-3).
        /// Repository Interaction: Calls IParticipantRepository.GetProfileAsync() and SaveCodeAsync().
        /// Response Details: Success with the sent or not-sent message; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SendVerificationCodeAsync();

        /// <summary>
        /// Verifies the e-mail address of the signed-in participant with a code.
        /// </summary>
        /// <remarks>
        /// Purpose: Verify E-mail.
        /// Request Flow: ParticipantAccountController.VerifyEmail() -> IParticipantAccountService.VerifyEmailAsync() -> IParticipantRepository.VerifyCodeAsync().
        /// Validation Details: VerifyEmailDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: Expired, wrong and too many tries answer UnprocessableEntity with their message.
        /// Repository Interaction: Calls IParticipantRepository.VerifyCodeAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The code.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> VerifyEmailAsync(VerifyEmailDTO input);

        #endregion POST Methods
    }
}
