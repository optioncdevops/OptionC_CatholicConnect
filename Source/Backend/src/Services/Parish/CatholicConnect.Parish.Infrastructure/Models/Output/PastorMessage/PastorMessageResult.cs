namespace CatholicConnect.Parish.Infrastructure.Models.Output.PastorMessage
{
    /// <summary>
    /// The pastor message of the parish (Parish.usp_PastorMessage_Manage ActionId 2): the message and its last change (an empty message and no change when the
    /// parish has saved none).
    /// </summary>
    public class PastorMessageResult
    {
        /// <summary>Gets or sets the message (empty when none is saved).</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets when the message was last saved (UTC), or null when none is saved.</summary>
        public DateTime? ChangedAt { get; set; }
    }

    /// <summary>
    /// The outcome row of the save action of Parish.usp_PastorMessage_Manage.
    /// </summary>
    public class PastorMessageSaveResult
    {
        /// <summary>Gets or sets the result: a PastorMessageSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the save action of Parish.usp_PastorMessage_Manage.
    /// </summary>
    public enum PastorMessageSaveStatus
    {
        /// <summary>The parish is gone.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
