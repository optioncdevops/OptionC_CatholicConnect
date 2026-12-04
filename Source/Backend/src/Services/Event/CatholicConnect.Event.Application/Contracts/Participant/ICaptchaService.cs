namespace CatholicConnect.Event.Application.Contracts.Participant
{
    /// <summary>
    /// The built-in image captcha of the public participant sign-up: the server makes a random code, keeps only a salted hash of it for a few minutes, and the form
    /// sends the identifier and the typed answer back. No external service and no key are involved; the browser never decides.
    /// </summary>
    public interface ICaptchaService
    {
        /// <summary>
        /// Makes a new captcha.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form asks for a captcha before it is sent.
        /// Request Flow: ParticipantAccountService.GetCaptchaAsync() -> ICaptchaService.Create().
        /// Validation Details: None.
        /// Business Logic: A random code of CaptchaLength characters is drawn, only its salted SHA-256 hash is kept for CaptchaLifetimeMinutes, and the image is drawn from it. At
        /// most CaptchaMaxPending captchas wait at the same time: expired ones are dropped first, then the oldest.
        /// Repository Interaction: None.
        /// Response Details: The identifier and the image.
        /// </remarks>
        /// <returns>The new captcha.</returns>
        CaptchaChallengeResult Create();

        /// <summary>
        /// Checks an answer; the captcha can be used once, right or wrong.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up of a participant.
        /// Request Flow: ParticipantAccountService.SignUpAsync() -> ICaptchaService.Verify().
        /// Validation Details: None.
        /// Business Logic: The captcha is removed first, so a second try with the same identifier fails. An unknown, expired or used identifier, an empty answer or a wrong answer
        /// answers false; the answer is compared without regard to case and in constant time.
        /// Repository Interaction: None.
        /// Response Details: True only when the answer matches an unexpired captcha.
        /// </remarks>
        /// <param name="captchaId">The identifier the form was given, or null.</param>
        /// <param name="answer">The characters the person typed, or null.</param>
        /// <returns>True when the answer is right.</returns>
        bool Verify(string? captchaId, string? answer);
    }
}
