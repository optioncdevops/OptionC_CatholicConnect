namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.JobSearch
{
    /// <summary>
    /// Query of JobSearchController.FindJobs (phase JP4, PHASE.md D4-2): the paging of PagedQueryDTO (page size at most JobSearchLimits.PageSizeMax), the search
    /// (a contained part of the title or the hiring name), SortBy "1" newest, "2" closing soon, "3" title A to Z, and the filters. The id lists arrive as repeated
    /// query names (employmentTypeIds=1&amp;employmentTypeIds=2). A filter left out is not applied.
    /// </summary>
    public class FindJobsQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the category (dbo.InstitutionRoleCategory id), or null.
        /// </summary>
        public int? CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the employment type ids (at most JobSearchLimits.EmploymentTypeIdsMax), or null.
        /// </summary>
        public List<int>? EmploymentTypeIds { get; set; }

        /// <summary>
        /// Gets or sets the workplace type ids (at most JobSearchLimits.WorkplaceTypeIdsMax), or null.
        /// </summary>
        public List<int>? WorkplaceTypeIds { get; set; }

        /// <summary>
        /// Gets or sets the kind of the hiring unit (1 diocese, 2 parish, 3 organization, 4 institution), or null.
        /// </summary>
        public int? HiringKind { get; set; }

        /// <summary>
        /// Gets or sets the hiring diocese (a diocese job's own id, a parish or institution job's diocese), or null.
        /// </summary>
        public int? DioceseId { get; set; }

        /// <summary>
        /// Gets or sets "posted within" in days (1, 7 or 30), or null.
        /// </summary>
        public int? PostedWithinDays { get; set; }

        /// <summary>
        /// Gets or sets "closing within" in days (7), or null.
        /// </summary>
        public int? ClosingWithinDays { get; set; }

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
    /// The Employer keys of a posting unit (PHASE.md D4-4), carried by EmployerKeyDTO and EmployerJobsQueryDTO. EmployerJobsQueryDTO already inherits
    /// PagedQueryDTO, so the two keys cannot come from one base class; this interface lets one validator (EmployerKeyValidator) hold their rules for both.
    /// </summary>
    public interface IEmployerKey
    {
        /// <summary>
        /// Gets the kind of the posting unit (1 diocese, 2 parish, 3 organization).
        /// </summary>
        int UnitKind { get; }

        /// <summary>
        /// Gets the id of the posting unit.
        /// </summary>
        int UnitId { get; }
    }

    /// <summary>
    /// The posting unit of the employer page and its logo (JobSearchController.GetEmployer, GetEmployerLogo; PHASE.md D4-4): the Employer keys.
    /// </summary>
    public class EmployerKeyDTO: IEmployerKey
    {
        /// <summary>
        /// Gets or sets the kind of the posting unit (1 diocese, 2 parish, 3 organization).
        /// </summary>
        public int UnitKind { get; set; }

        /// <summary>
        /// Gets or sets the id of the posting unit.
        /// </summary>
        public int UnitId { get; set; }
    }

    /// <summary>
    /// Query of JobSearchController.GetEmployerJobs: the paging of PagedQueryDTO (page size at most JobSearchLimits.PageSizeMax) and the posting unit. Always
    /// newest first.
    /// </summary>
    public class EmployerJobsQueryDTO: PagedQueryDTO, IEmployerKey
    {
        /// <summary>
        /// Gets or sets the kind of the posting unit (1 diocese, 2 parish, 3 organization).
        /// </summary>
        public int UnitKind { get; set; }

        /// <summary>
        /// Gets or sets the id of the posting unit.
        /// </summary>
        public int UnitId { get; set; }
    }

    /// <summary>
    /// Query of a seeker list paged on the server with no other input (Saved Jobs, Recently Viewed): the paging of PagedQueryDTO, page size at most
    /// JobSearchLimits.PageSizeMax; always newest first.
    /// </summary>
    public class SeekerPageQueryDTO: PagedQueryDTO
    {
    }
}
