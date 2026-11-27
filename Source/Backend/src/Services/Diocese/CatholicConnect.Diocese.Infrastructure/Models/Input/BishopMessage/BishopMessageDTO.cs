namespace CatholicConnect.Diocese.Infrastructure.Models.Input.BishopMessage
{
    /// <summary>
    /// Input DTO to save the Bishop's message of the diocese. Bound from the request body of BishopMessageController.SaveMessage. The diocese and the author come from the token.
    /// </summary>
    public class BishopMessageDTO
    {
        /// <summary>
        /// Gets or sets the message (plain text, shown as text, never as HTML).
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the version number the administrator saw when the page loaded, or null to save without the check. A newer saved version is a conflict (409).
        /// </summary>
        public int? ExpectedVersionNo { get; set; }
    }
}
