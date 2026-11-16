namespace CatholicConnect.Parish.Infrastructure.Models.Input.ParishProgram
{
    /// <summary>
    /// Input DTO to add a program: the name, the establishment date, the status and the three texts. The parish is the token's. Bound from the JSON body of
    /// ParishProgramController.SaveProgram.
    /// </summary>
    public class ParishProgramDTO
    {
        /// <summary>Gets or sets the name (required, at most 100 characters, unique in the parish).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the establishment date (required).</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the status (ParishProgramStatus: 1 Pending, 2 In Progress, 3 Completed).</summary>
        public byte Status { get; set; } = ParishProgramStatus.Pending;

        /// <summary>Gets or sets the vision, or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission, or null.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// Input DTO to update a program: the same columns plus the identifier. Bound from the JSON body of ParishProgramController.UpdateProgram.
    /// </summary>
    public class ParishProgramUpdateDTO: ParishProgramDTO
    {
        /// <summary>Gets or sets the identifier of the program to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the programs list: the shared paging, search (prefix of the name) and sort (name, establishedOn, status). Bound from the query string of
    /// ParishProgramController.GetPrograms.
    /// </summary>
    public class ParishProgramQueryDTO: PagedQueryDTO
    {
    }
}
