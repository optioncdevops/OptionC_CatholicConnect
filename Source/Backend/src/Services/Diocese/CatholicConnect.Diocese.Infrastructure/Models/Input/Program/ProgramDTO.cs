namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Program
{
    /// <summary>
    /// The editable columns every program save sends (add and update). The diocese and the audit columns are never part of the body.
    /// </summary>
    public class ProgramBaseDTO
    {
        /// <summary>
        /// Gets or sets the program name, unique among the programs of the diocese.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date (not in the future).
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Pending, 2 In Progress, 3 Completed.
        /// </summary>
        public int Status { get; set; } = 1;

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
    /// Input DTO to add a program. Bound from the request body of ProgramController.SaveProgram.
    /// </summary>
    public class ProgramDTO: ProgramBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a program: the editable columns plus the identifier. Bound from the request body of ProgramController.UpdateProgram.
    /// </summary>
    public class ProgramUpdateDTO: ProgramBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the program to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the program list: paging, search (prefix of the name) and sort (name, establishedOn, status). Bound from the query string of ProgramController.GetPrograms.
    /// </summary>
    public class ProgramQueryDTO: PagedQueryDTO
    {
    }
}
