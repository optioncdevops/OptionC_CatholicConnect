namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Program
{
    /// <summary>
    /// A program as the list shows it (Diocese.usp_Program_Manage ActionId 5).
    /// </summary>
    public class ProgramSummaryResult
    {
        /// <summary>
        /// Gets or sets the program identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the program name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Pending, 2 In Progress, 3 Completed.
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// A program with every field of the edit form (Diocese.usp_Program_Manage ActionId 4). It is a type of its own because Dapper caches the parameter reader of a
    /// procedure per primary result type, and the list and the single-row read of one procedure must not share a type.
    /// </summary>
    public class ProgramResult: ProgramSummaryResult
    {
        /// <summary>
        /// Gets or sets the vision, or null.
        /// </summary>
        public string? Vision { get; set; }

        /// <summary>
        /// Gets or sets the mission, or null.
        /// </summary>
        public string? Mission { get; set; }

        /// <summary>
        /// Gets or sets the description, or null.
        /// </summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_Program_Manage (an add returns the new id when positive).
    /// </summary>
    public enum ProgramSaveStatus
    {
        /// <summary>The program has live activities, so it cannot be deleted.</summary>
        HasActivities = -4,

        /// <summary>A program with the same name exists in the diocese.</summary>
        NameExists = -99,

        /// <summary>The program does not exist in the diocese.</summary>
        NotFound = 0,

        /// <summary>The program was updated or deleted.</summary>
        Done = 1
    }
}
