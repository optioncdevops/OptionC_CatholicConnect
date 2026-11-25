namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// The body of AuthenticationController.AuthenticateLaunch: the one-time code CFR put in the launch URL, and the kind of entity the URL named. Checked by CfrLaunchDTOValidator.
    /// </summary>
    public class CfrLaunchDTO
    {
        /// <summary>
        /// Gets or sets the one-time launch code; the API exchanges it with CFR, which proves the e-mail address and the diocese the person chose.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind of entity the launch URL named ("diocese", "parish", 2 or 3); only a hint (the CFR answer decides), used to send a launch for a diocese on to the Diocese app before the code is spent. Optional.
        /// </summary>
        public string? EntityType { get; set; }
    }
}
