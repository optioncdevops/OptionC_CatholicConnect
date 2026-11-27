namespace CatholicConnect.Diocese.Infrastructure.Models.Input.BishopMessage
{
    /// <summary>
    /// Query DTO that names one saved version of the Bishop's message.
    /// </summary>
    public class BishopMessageVersionQueryDTO
    {
        /// <summary>
        /// Gets or sets the version number (1 or more).
        /// </summary>
        public int VersionNo { get; set; }
    }

    /// <summary>
    /// Input DTO to restore a saved version of the Bishop's message as a new version.
    /// </summary>
    public class BishopMessageRestoreDTO: BishopMessageVersionQueryDTO
    {
        /// <summary>
        /// Gets or sets the number of the current version the administrator saw, or null to restore without the check. A newer saved version is a conflict (409).
        /// </summary>
        public int? ExpectedVersionNo { get; set; }
    }
}
