namespace CatholicConnect.Donor.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// Input DTO of the CFR launch page: the one-time code CFR put in the launch URL, or the hand-over token the other app sent the person here with.
    /// Bound from the request body of AuthenticationController.AuthenticateLaunch and checked by CfrLaunchDTOValidator.
    /// </summary>
    public class CfrLaunchDTO
    {
        /// <summary>
        /// Gets or sets the one-time launch code; the API exchanges it with CFR, which proves the e-mail address.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the hand-over token of the other app (the person signed in to this app last); exactly one of Code and Transfer is sent. The API redeems it
        /// once, within 2 minutes, and gets the e-mail CFR proved from it.
        /// </summary>
        public string Transfer { get; set; } = string.Empty;
    }
}
