namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Internship
{
    /// <summary>
    /// The internship sites: paging, search and sort (Name, Type).
    /// </summary>
    public class SiteQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// The placements: paging, search, sort (StartDate, Seminarian, Site, Status) and the status and seminarian filters.
    /// </summary>
    public class PlacementQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 Proposed to 5 Reviewed), or null for all.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the seminarian filter, or null for all.</summary>
        public int? SeminarianId { get; set; }
    }

    /// <summary>
    /// The supervisor of a site or a placement.
    /// </summary>
    public class SupervisorDTO
    {
        /// <summary>Gets or sets the supervisor's name, or null.</summary>
        public string? SupervisorName { get; set; }

        /// <summary>Gets or sets the supervisor's e-mail, or null.</summary>
        public string? SupervisorEmail { get; set; }

        /// <summary>Gets or sets the supervisor's phone, or null.</summary>
        public string? SupervisorPhone { get; set; }
    }

    /// <summary>
    /// Add Site and Edit Site (Administration group).
    /// </summary>
    public class SiteDTO: SupervisorDTO
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the placement type (list 2).</summary>
        public int PlacementTypeId { get; set; }

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state (dbo.State), or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country (dbo.Country), or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the parish (dbo.Parish), or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets a value indicating whether the site can be chosen for a new placement.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Edit Site (Administration group): the site and its new details.
    /// </summary>
    public class UpdateSiteDTO: SiteDTO
    {
        /// <summary>Gets or sets the site.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Add Placement and Edit Placement (Administration group; a change only while Proposed). A blank type or supervisor takes the site's.
    /// </summary>
    public class PlacementDTO: SupervisorDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the site.</summary>
        public int SiteId { get; set; }

        /// <summary>Gets or sets the placement type, or null for the site's.</summary>
        public int? PlacementTypeId { get; set; }

        /// <summary>Gets or sets how the supervisor evaluates: 1 Parish Portal, 2 Emailed Link, 3 External Evaluation.</summary>
        public byte EvaluationMethod { get; set; }

        /// <summary>Gets or sets the first day.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the term (1 Fall to 4 Summer), or null when it runs across terms.</summary>
        public byte? Term { get; set; }

        /// <summary>Gets or sets the expected hours per week, or null.</summary>
        public decimal? HoursPerWeek { get; set; }

        /// <summary>Gets or sets the learning goals, or null.</summary>
        public string? Goals { get; set; }
    }

    /// <summary>
    /// Edit Placement (Administration group; only while Proposed): the placement and its new details.
    /// </summary>
    public class UpdatePlacementDTO: PlacementDTO
    {
        /// <summary>Gets or sets the placement.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// One placement: the identifier every placement step carries (Start takes only this).
    /// </summary>
    public class PlacementRefDTO
    {
        /// <summary>Gets or sets the placement.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Record Site Approval (Administration group): who approved for the sponsor and when.
    /// </summary>
    public class SiteApprovalDTO: PlacementRefDTO
    {
        /// <summary>Gets or sets who approved for the sponsor (name and office).</summary>
        public string SponsorApprovedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the day of the approval.</summary>
        public DateTime SponsorApprovedOn { get; set; }
    }

    /// <summary>
    /// Confirm Week (Administration group): the weekly log the Admin confirms for the supervisor.
    /// </summary>
    public class ConfirmWeekDTO: PlacementRefDTO
    {
        /// <summary>Gets or sets the weekly log.</summary>
        public int LogId { get; set; }
    }

    /// <summary>
    /// One skill of a supervisor evaluation.
    /// </summary>
    public class SupervisorItemDTO
    {
        /// <summary>Gets or sets the pastoral skill.</summary>
        public string Skill { get; set; } = string.Empty;

        /// <summary>Gets or sets the rating (list 5), or null.</summary>
        public int? RatingId { get; set; }

        /// <summary>Gets or sets the comment, or null.</summary>
        public string? Comment { get; set; }
    }

    /// <summary>
    /// Record Supervisor Evaluation (Administration group): a mid-point or final evaluation received outside the portal.
    /// </summary>
    public class SupervisorEvaluationDTO: PlacementRefDTO
    {
        /// <summary>Gets or sets the evaluation: 1 Mid-Point, 2 Final.</summary>
        public byte EvaluationType { get; set; }

        /// <summary>Gets or sets who filled it in.</summary>
        public string SubmittedByName { get; set; } = string.Empty;

        /// <summary>Gets or sets the overall comment, or null.</summary>
        public string? OverallComment { get; set; }

        /// <summary>Gets or sets the ratings per skill.</summary>
        public List<SupervisorItemDTO> Items { get; set; } = [];
    }

    /// <summary>
    /// Mark Reviewed (Administration group): the Admin's comment and whether the final evaluation goes into the seminarian's annual evaluation.
    /// </summary>
    public class PlacementReviewDTO: PlacementRefDTO
    {
        /// <summary>Gets or sets the comment.</summary>
        public string Comment { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the final supervisor evaluation is attached to the open annual evaluation (Pastoral).</summary>
        public bool AttachToEvaluation { get; set; }
    }
}
