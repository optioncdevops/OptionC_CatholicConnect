namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Work
{
    /// <summary>
    /// The query of Work/GetWorks: paging, search (name prefix), sort and the optional presence, type and active filters.
    /// </summary>
    public class WorkQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the work type filter, or null for all.</summary>
        public int? WorkTypeId { get; set; }

        /// <summary>Gets or sets the active filter, or null for both.</summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// The query of Work/GetWorkOptions: the optional presence (the parishes of its diocese) and a parish name prefix.
    /// </summary>
    public class WorkOptionQueryDTO
    {
        /// <summary>Gets or sets the presence, or null (then the work types only).</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the parish name prefix.</summary>
        public string? Search { get; set; }
    }
}
