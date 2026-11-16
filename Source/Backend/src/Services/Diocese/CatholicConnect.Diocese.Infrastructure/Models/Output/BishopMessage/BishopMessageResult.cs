namespace CatholicConnect.Diocese.Infrastructure.Models.Output.BishopMessage
{
    /// <summary>
    /// The Bishop's message of the diocese (Diocese.usp_BishopMessage_Manage ActionId 1).
    /// </summary>
    public class BishopMessageResult
    {
        /// <summary>
        /// Gets or sets the message (plain text); empty when the diocese has none yet.
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }
}
