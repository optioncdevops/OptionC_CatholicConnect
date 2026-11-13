namespace CatholicConnect.Parish.Infrastructure.Models.Output.ParishProgram
{
    /// <summary>
    /// One row of the programs grid (Parish.usp_ParishProgram_Manage ActionId 5).
    /// </summary>
    public class ParishProgramListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the establishment date.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets the status (1 Pending, 2 In Progress, 3 Completed).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the vision, or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission, or null.</summary>
        public string? Mission { get; set; }
    }

    /// <summary>
    /// One program for the edit form (Parish.usp_ParishProgram_Manage ActionId 4): the list columns and the description.
    /// </summary>
    public class ParishProgramResult: ParishProgramListResult
    {
        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_ParishProgram_Manage.
    /// </summary>
    public class ParishProgramSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a ParishProgramSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_ParishProgram_Manage.
    /// </summary>
    public enum ParishProgramSaveStatus
    {
        /// <summary>The name exists in the parish.</summary>
        Exists = -99,

        /// <summary>Not found (the program is not a live one of the parish, or the parish is gone).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
