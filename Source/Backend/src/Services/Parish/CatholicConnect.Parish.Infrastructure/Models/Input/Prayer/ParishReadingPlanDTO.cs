namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// One passage of a reading plan; its position is its place in the list.
    /// </summary>
    public class ParishReadingPlanItemDTO
    {
        /// <summary>Gets or sets the scripture reference.</summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>Gets or sets the title of the passage.</summary>
        public string? Title { get; set; }
    }

    /// <summary>
    /// The editable columns of a reading plan of the parish (staff, Prayer Content).
    /// </summary>
    public class ParishReadingPlanBaseDTO
    {
        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the first day the plan is shown; only the date part is used.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the last day the plan is shown; only the date part is used.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets a value indicating whether the plan is shown to members.</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Gets or sets the passages in reading order.</summary>
        public List<ParishReadingPlanItemDTO> Items { get; set; } = [];
    }

    /// <summary>
    /// Input of a reading plan save: 0 adds, above 0 changes and replaces the passages (the progress of a kept passage stays).
    /// </summary>
    public class ParishReadingPlanDTO: ParishReadingPlanBaseDTO
    {
        /// <summary>Gets or sets the plan identifier; 0 when a plan is being added.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the reading plans list: paging, search on title, sort by startDate or title.
    /// </summary>
    public class ParishReadingPlanQueryDTO: PagedQueryDTO
    {
    }
}
