namespace CatholicConnect.Parish.Infrastructure.Models.Output.ParishProfile
{
    /// <summary>
    /// One posting of a priest to the parish (a dbo.PriestHistory row): a row of the Pastor History grid of the Parish page.
    /// </summary>
    public class PastorHistoryResult
    {
        /// <summary>
        /// Gets or sets the posting identifier (dbo.PriestHistory.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the priest's user identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the priest's name (first and last name).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role of the posting as dbo.Role names it ("Pastor", "Associate Pastor", "Assistant Pastor").
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the posting started (UTC).
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets when the posting ended (UTC), or null while the priest still serves the parish.
        /// </summary>
        public DateTime? DateTo { get; set; }
    }
}
