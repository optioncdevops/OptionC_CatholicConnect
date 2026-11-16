namespace CatholicConnect.Diocese.Infrastructure.Models.Input.AssociationProcess
{
    /// <summary>
    /// The columns every association process save sends (add and update): the association the process belongs to, the title and the description. The diocese and the audit
    /// columns are the signed-in user's and are never part of a body.
    /// </summary>
    public class AssociationProcessBaseDTO
    {
        /// <summary>
        /// Gets or sets the association (Diocese.Ministry.Id of kind Association) the process belongs to.
        /// </summary>
        public int AssociationId { get; set; }

        /// <summary>
        /// Gets or sets the title, unique within the association.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description as plain text.
        /// </summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to add an association process.
    /// </summary>
    public class AssociationProcessDTO: AssociationProcessBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update an association process: the base columns plus the identifier.
    /// </summary>
    public class AssociationProcessUpdateDTO: AssociationProcessBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the process to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to activate or deactivate one association process.
    /// </summary>
    public class AssociationProcessSwitchDTO
    {
        /// <summary>
        /// Gets or sets the association the process belongs to.
        /// </summary>
        public int AssociationId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the process.
        /// </summary>
        public int Id { get; set; }
    }
}
