namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The editable columns of a rosary gathering of the parish (staff, Prayer Content).
    /// </summary>
    public class ParishRosaryGatheringBaseDTO
    {
        /// <summary>Gets or sets the title, for example "Rosary before morning Mass".</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the schedule line, for example "Mon–Sat · 7:30 AM · Church".</summary>
        public string? WhenText { get; set; }

        /// <summary>Gets or sets the tag shown beside it, for example "Daily".</summary>
        public string? Tag { get; set; }

        /// <summary>Gets or sets the order inside the list.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// Input of a rosary gathering save: 0 adds, above 0 changes.
    /// </summary>
    public class ParishRosaryGatheringDTO: ParishRosaryGatheringBaseDTO
    {
        /// <summary>Gets or sets the gathering identifier; 0 when a gathering is being added.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the rosary gatherings list: paging, search on title and schedule, sort by sortOrder or title.
    /// </summary>
    public class ParishRosaryGatheringQueryDTO: PagedQueryDTO
    {
    }
}
