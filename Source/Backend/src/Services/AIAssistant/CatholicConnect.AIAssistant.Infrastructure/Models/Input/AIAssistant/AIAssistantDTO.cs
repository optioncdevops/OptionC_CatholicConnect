namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIAssistant
{
    /// <summary>
    /// Who asks the assistant: the diocese, parish and user of the signed-in portal user. The service builds it from UserContextData (the verified token); it is never bound from
    /// a request, so the browser can never name another diocese, parish or user.
    /// </summary>
    public class AIAssistantDTO
    {
        /// <summary>
        /// Gets or sets the diocese of the user (dbo.Diocese.Id); always positive here.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the parish of the user (dbo.Parish.Id); null for a diocese-level user.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets the user (dbo.UserDetails.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the model the chat user picked (AIAssistant.Model.Id), or null for the account's default model. Only the chat sets it; it is checked in SQL against the models the account may use.
        /// </summary>
        public int? RequestedModelId { get; set; }
    }
}
