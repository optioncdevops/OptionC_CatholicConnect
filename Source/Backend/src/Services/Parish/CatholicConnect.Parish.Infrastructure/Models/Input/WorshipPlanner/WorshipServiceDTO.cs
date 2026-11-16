namespace CatholicConnect.Parish.Infrastructure.Models.Input.WorshipPlanner
{
    /// <summary>
    /// The columns every worship service save sends (add, update and clone): the title, the date, the start and end times, the place and the schedule memo.
    /// </summary>
    public class WorshipServiceBaseDTO
    {
        /// <summary>Gets or sets the title (required, at most 50 characters, unique among the live services of the parish).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the service (required).</summary>
        public DateTime? ServiceDate { get; set; }

        /// <summary>Gets or sets the start time (required; no two live services of the parish start at the same date and time).</summary>
        public TimeSpan? StartsAt { get; set; }

        /// <summary>Gets or sets the end time (required, after the start).</summary>
        public TimeSpan? EndsAt { get; set; }

        /// <summary>Gets or sets the place (required, at most 50 characters).</summary>
        public string Place { get; set; } = string.Empty;

        /// <summary>Gets or sets the schedule memo, or null (rich text, at most 20,000 characters).</summary>
        public string? ScheduleMemo { get; set; }
    }

    /// <summary>
    /// Input DTO to add a worship service of the signed-in user's parish. Bound from the JSON body of WorshipServiceController.SaveWorshipService.
    /// </summary>
    public class WorshipServiceDTO: WorshipServiceBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a worship service: the shared columns, the identifier and whether the service is a template (P50: a template is a flagged service).
    /// Bound from the JSON body of WorshipServiceController.UpdateWorshipService.
    /// </summary>
    public class WorshipServiceUpdateDTO: WorshipServiceBaseDTO
    {
        /// <summary>Gets or sets the identifier of the service to update.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the service is kept as a template (setting it stamps TemplatedAt, clearing it removes the stamp).</summary>
        public bool IsTemplate { get; set; }
    }

    /// <summary>
    /// Input DTO to clone a worship service: the columns of the new service and the source whose teams, members, schedule items, songs and rehearsals are copied
    /// (P53). Bound from the JSON body of WorshipServiceController.CloneWorshipService.
    /// </summary>
    public class WorshipServiceCloneDTO: WorshipServiceBaseDTO
    {
        /// <summary>Gets or sets the identifier of the service (or template) to copy.</summary>
        public int SourceId { get; set; }
    }

    /// <summary>
    /// Query of the worship services: the shared paging, search (prefix of the title) and sort (serviceDate, the default latest first, or title). Bound from the
    /// query string of WorshipServiceController.GetWorshipServices.
    /// </summary>
    public class WorshipServiceQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the worship templates: the shared paging, search (prefix of the title) and sort (templatedAt, the default latest first, or title). Bound from the
    /// query string of WorshipTemplateController.GetWorshipTemplates.
    /// </summary>
    public class WorshipTemplateQueryDTO: PagedQueryDTO
    {
    }
}
