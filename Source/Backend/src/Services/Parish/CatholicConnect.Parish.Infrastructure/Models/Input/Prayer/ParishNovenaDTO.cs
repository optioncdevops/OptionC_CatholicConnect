namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The editable columns of a novena of the parish (staff, Prayer Content).
    /// </summary>
    public class ParishNovenaBaseDTO
    {
        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day; only the date part is used.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the last day; fewer than 60 days after the first day.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets the prayer of the novena.</summary>
        public string Prayer { get; set; } = string.Empty;

        /// <summary>Gets or sets the note under the novena.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets the feast note.</summary>
        public string? FeastNote { get; set; }

        /// <summary>Gets or sets a value indicating whether members see the novena.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input of a novena save: 0 adds, above 0 changes.
    /// </summary>
    public class ParishNovenaDTO: ParishNovenaBaseDTO
    {
        /// <summary>Gets or sets the novena identifier; 0 when a novena is being added.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the novenas list: paging, search on title, sort by startDate or title.
    /// </summary>
    public class ParishNovenaQueryDTO: PagedQueryDTO
    {
    }
}
