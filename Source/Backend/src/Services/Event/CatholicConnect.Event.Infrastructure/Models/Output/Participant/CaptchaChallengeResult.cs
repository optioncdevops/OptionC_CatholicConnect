namespace CatholicConnect.Event.Infrastructure.Models.Output.Participant
{
    /// <summary>
    /// A new image captcha for the sign-up form: the identifier to send back with the answer and the image to show.
    /// </summary>
    public sealed class CaptchaChallengeResult
    {
        /// <summary>Gets or sets the identifier of the captcha (32 hexadecimal characters); the sign-up sends it back with the answer.</summary>
        public string CaptchaId { get; set; } = string.Empty;

        /// <summary>Gets or sets the image as a data address (data:image/svg+xml;base64,...); it holds no readable text.</summary>
        public string Image { get; set; } = string.Empty;
    }
}
