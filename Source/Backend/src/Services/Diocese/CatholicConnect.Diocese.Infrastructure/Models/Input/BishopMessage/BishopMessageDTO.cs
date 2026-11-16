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
    }
}
