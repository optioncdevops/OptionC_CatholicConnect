namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// Input of the going-live notice setting: whether the caller wants to be notified.
    /// </summary>
    public class LivestreamReminderDTO
    {
        /// <summary>Gets or sets a value indicating whether the caller wants the going-live notice.</summary>
        public bool IsOn { get; set; }
    }
}
