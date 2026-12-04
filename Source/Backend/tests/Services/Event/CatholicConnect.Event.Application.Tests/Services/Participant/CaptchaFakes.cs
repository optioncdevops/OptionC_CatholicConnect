namespace CatholicConnect.Event.Application.Tests.Services.Participant
{
    /// <summary>
    /// Hand-written fake of ICaptchaService: accepts or refuses every answer as configured, answers a fixed captcha and records what it was asked.
    /// </summary>
    public sealed class FakeCaptchaService: ICaptchaService
    {
        /// <summary>Gets or sets a value indicating whether the fake accepts the answer.</summary>
        public bool Accepts { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether Create throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the identifier and answer pairs the service asked to verify, in order.</summary>
        public List<(string? Id, string? Answer)> Verified { get; } = [];

        /// <summary>Gets the number of captchas made.</summary>
        public int Created { get; private set; }

        /// <summary>Counts the call and answers a fixed captcha.</summary>
        /// <returns>The fixed captcha.</returns>
        public CaptchaChallengeResult Create()
        {
            Created++;
            return Throws ? throw new InvalidOperationException("test") : new CaptchaChallengeResult { CaptchaId = "id-1", Image = "data:image/svg+xml;base64,AAAA" };
        }

        /// <summary>Records the pair and answers as configured.</summary>
        /// <param name="captchaId">The identifier.</param>
        /// <param name="answer">The answer.</param>
        /// <returns>The configured answer.</returns>
        public bool Verify(string? captchaId, string? answer)
        {
            Verified.Add((captchaId, answer));
            return Accepts;
        }
    }
}
