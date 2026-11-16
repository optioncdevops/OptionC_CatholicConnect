namespace CatholicConnect.Parish.Infrastructure.Models.Input.PastorMessage
{
    /// <summary>
    /// Input DTO of the pastor message of the signed-in user's parish (P56: plain text, one current message per parish). The parish and the user are the
    /// token's. Bound from the JSON body of PastorMessageController.SavePastorMessage.
    /// </summary>
    public class PastorMessageDTO
    {
        /// <summary>Gets or sets the message (required, at most 20,000 characters).</summary>
        public string Message { get; set; } = string.Empty;
    }
}
