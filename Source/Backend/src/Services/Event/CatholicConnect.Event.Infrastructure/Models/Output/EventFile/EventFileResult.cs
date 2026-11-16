namespace CatholicConnect.Event.Infrastructure.Models.Output.EventFile
{
    /// <summary>
    /// The outcome row of Event.usp_EventImage_Manage: the result (a new image id, 1, or an EventSaveStatus) and a file name when the action returns one
    /// (the image or logo file to serve, the file to remove, or the previous logo).
    /// </summary>
    public class EventFileResult
    {
        /// <summary>
        /// Gets or sets the result: a new identifier after an add (positive), 1 after another success, or an EventSaveStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the server-chosen file name the action returns, or null.
        /// </summary>
        public string? FileName { get; set; }
    }
}
