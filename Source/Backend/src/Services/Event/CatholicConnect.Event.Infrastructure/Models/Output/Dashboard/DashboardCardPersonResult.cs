namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of a person or company shown under an event card of the dashboard: the columns the sponsors and the speakers of a card share.
    /// </summary>
    public class DashboardCardPersonResult
    {
        /// <summary>
        /// Gets or sets the identifier of the event the card belongs to.
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the sponsor or speaker identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the sponsor, or the first and last name of the speaker.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the stored file name of the logo or photo, or null when there is none.
        /// </summary>
        public string? LogoFileName { get; set; }
    }
}
