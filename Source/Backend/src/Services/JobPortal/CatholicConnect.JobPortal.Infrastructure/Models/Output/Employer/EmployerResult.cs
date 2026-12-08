namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Employer
{
    /// <summary>
    /// The employer profile of the poster's unit (JobPortal.usp_Employer_Manage ActionId 1): a row even before the first save. The stored logo name stays on the server.
    /// </summary>
    public class EmployerResult
    {
        /// <summary>
        /// Gets or sets the unit kind: 1 diocese, 2 parish, 3 organization.
        /// </summary>
        public int UnitKind { get; set; }

        /// <summary>
        /// Gets or sets the unit id.
        /// </summary>
        public int UnitId { get; set; }

        /// <summary>
        /// Gets or sets the unit name.
        /// </summary>
        public string UnitName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the about text (sanitised HTML), or null.
        /// </summary>
        public string? About { get; set; }

        /// <summary>
        /// Gets or sets the website, or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the stored logo name (server only), or null.
        /// </summary>
        [JsonIgnore]
        public string? LogoFileName { get; set; }

        /// <summary>
        /// Gets a value indicating whether the unit has a logo (EmployerController.GetEmployerLogo serves it).
        /// </summary>
        public bool HasLogo => LogoFileName is not null;

        /// <summary>
        /// Gets or sets the moment of the last change (UTC), or null.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }
}
