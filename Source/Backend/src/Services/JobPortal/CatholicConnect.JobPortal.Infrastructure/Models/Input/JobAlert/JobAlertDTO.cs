namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.JobAlert
{
    /// <summary>
    /// Body of JobAlertController.AddJobAlert (phase JP6, PHASE.md D6-2): the alert's name, its frequency and the Find Jobs filters it looks for. A filter left
    /// out (null, or an empty list) is not applied; an alert with no filter is allowed ("every new job I may see").
    /// </summary>
    public class JobAlertDTO
    {
        /// <summary>
        /// Gets or sets the name (1 to JobAlertLimits.NameMaxLength characters after trimming; unique per account).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how often the alert runs (AlertFrequency: 1 Daily, 2 Weekly).
        /// </summary>
        public int Frequency { get; set; }

        /// <summary>
        /// Gets or sets the search (a contained part of the title or the hiring name, at most JobAlertLimits.SearchMaxLength), or null.
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Gets or sets the category (dbo.InstitutionRoleCategory id), or null.
        /// </summary>
        public int? CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the employment type ids (at most JobAlertLimits.EmploymentTypeIdsMax), or null / empty for every type.
        /// </summary>
        public List<int>? EmploymentTypeIds { get; set; }

        /// <summary>
        /// Gets or sets the workplace type ids (at most JobAlertLimits.WorkplaceTypeIdsMax), or null / empty for every type.
        /// </summary>
        public List<int>? WorkplaceTypeIds { get; set; }

        /// <summary>
        /// Gets or sets the kind of the hiring unit (1 diocese, 2 parish, 3 organization, 4 institution), or null.
        /// </summary>
        public int? HiringKind { get; set; }

        /// <summary>
        /// Gets or sets the hiring diocese, or null.
        /// </summary>
        public int? DioceseId { get; set; }

        /// <summary>
        /// Writes the employment type ids as the JSON array the procedure reads, or null when none was chosen.
        /// </summary>
        /// <returns>The JSON array, or null.</returns>
        public string? EmploymentTypesJson()
        {
            return EmploymentTypeIds is null || EmploymentTypeIds.Count == 0 ? null : JsonSerializer.Serialize(EmploymentTypeIds.Distinct());
        }

        /// <summary>
        /// Writes the workplace type ids as the JSON array the procedure reads, or null when none was chosen.
        /// </summary>
        /// <returns>The JSON array, or null.</returns>
        public string? WorkplaceTypesJson()
        {
            return WorkplaceTypeIds is null || WorkplaceTypeIds.Count == 0 ? null : JsonSerializer.Serialize(WorkplaceTypeIds.Distinct());
        }
    }

    /// <summary>
    /// Body of JobAlertController.UpdateJobAlert: the alert's id and its new name, frequency and filters.
    /// </summary>
    public class JobAlertUpdateDTO: JobAlertDTO
    {
        /// <summary>
        /// Gets or sets the alert id.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Body of JobAlertController.SetJobAlertPaused (D6-4): pause or resume one alert.
    /// </summary>
    public class JobAlertPauseDTO
    {
        /// <summary>
        /// Gets or sets the alert id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the alert is paused (true) or resumed (false).
        /// </summary>
        public bool IsPaused { get; set; }
    }

    /// <summary>
    /// Query of JobAlertController.GetJobAlertJobs (A3): the alert and the paging of PagedQueryDTO (page size at most JobAlertLimits.PageSizeMax); always the
    /// newest sent first.
    /// </summary>
    public class JobAlertJobsQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the alert id.
        /// </summary>
        public int Id { get; set; }
    }
}
