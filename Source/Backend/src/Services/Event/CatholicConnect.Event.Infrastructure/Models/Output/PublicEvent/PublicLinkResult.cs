namespace CatholicConnect.Event.Infrastructure.Models.Output.PublicEvent
{
    /// <summary>
    /// The answer of ResolveLink: the event a public link points to.
    /// </summary>
    public class PublicLinkResult
    {
        /// <summary>
        /// Gets or sets the event identifier the encrypted link stands for.
        /// </summary>
        public int EventId { get; set; }
    }
}
