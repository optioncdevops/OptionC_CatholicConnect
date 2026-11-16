namespace CatholicConnect.Diocese.Infrastructure.Models.Output.AssociationProcess
{
    /// <summary>
    /// One process of an association.
    /// </summary>
    public class AssociationProcessResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the association the process belongs to (Diocese.Ministry.Id).
        /// </summary>
        public int MinistryId { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description as plain text.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether this is the association's active process.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the creation time (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The codes of Diocese.usp_AssociationProcess_Manage (a positive value of an add is the new id).
    /// </summary>
    public enum AssociationProcessSaveStatus
    {
        /// <summary>The title exists in the association.</summary>
        TitleExists = -99,

        /// <summary>The process is the active one and cannot be deleted.</summary>
        ProcessActive = -4,

        /// <summary>Not found (or the association is not one of the diocese).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
