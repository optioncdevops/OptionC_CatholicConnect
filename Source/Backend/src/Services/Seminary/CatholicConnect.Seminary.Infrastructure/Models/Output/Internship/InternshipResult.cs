namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Internship
{
    /// <summary>
    /// What the caller may do on the Internships pages.
    /// </summary>
    public class InternshipCallerResult
    {
        /// <summary>Gets or sets a value indicating whether the caller is an Admin.</summary>
        public bool IsAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller is an Admin with the Administration group (every change).</summary>
        public bool CanManage { get; set; }
    }

    /// <summary>
    /// The supervisor columns a site and a placement share.
    /// </summary>
    public class SupervisorResult
    {
        /// <summary>Gets or sets the supervisor's name, or null.</summary>
        public string? SupervisorName { get; set; }

        /// <summary>Gets or sets the supervisor's e-mail, or null.</summary>
        public string? SupervisorEmail { get; set; }

        /// <summary>Gets or sets the supervisor's phone, or null.</summary>
        public string? SupervisorPhone { get; set; }
    }

    /// <summary>
    /// An active site in the lists, with its default type and supervisor.
    /// </summary>
    public class SiteOptionResult: SupervisorResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the placement type.</summary>
        public int PlacementTypeId { get; set; }
    }

    /// <summary>
    /// One row of the sites list.
    /// </summary>
    public class SiteResult: SiteOptionResult
    {
        /// <summary>Gets or sets the name of the placement type.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country, or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the parish, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the parish's name, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets a value indicating whether the site can be chosen for a new placement.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the number of placements at the site.</summary>
        public int Placements { get; set; }
    }

    /// <summary>
    /// The lists of the Internships pages and what the caller may do.
    /// </summary>
    public class InternshipLookupsResult
    {
        /// <summary>Gets or sets what the caller may do.</summary>
        public InternshipCallerResult Caller { get; set; } = new();

        /// <summary>Gets or sets the Active seminarians (Administration group only).</summary>
        public List<SeminarianOptionResult> Seminarians { get; set; } = [];

        /// <summary>Gets or sets the active sites.</summary>
        public List<SiteOptionResult> Sites { get; set; } = [];

        /// <summary>Gets or sets the placement types.</summary>
        public List<AdmissionOptionResult> PlacementTypes { get; set; } = [];

        /// <summary>Gets or sets the rating scale.</summary>
        public List<AdmissionOptionResult> RatingScale { get; set; } = [];
    }

    /// <summary>
    /// One row of the placements list.
    /// </summary>
    public class PlacementListResult: SupervisorResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the seminarian's name.</summary>
        public string SeminarianName { get; set; } = string.Empty;

        /// <summary>Gets or sets the site's name.</summary>
        public string SiteName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the placement type.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets how the supervisor evaluates: 1 Parish Portal, 2 Emailed Link, 3 External Evaluation.</summary>
        public byte EvaluationMethod { get; set; }

        /// <summary>Gets or sets the term, or null.</summary>
        public byte? Term { get; set; }

        /// <summary>Gets or sets the first day.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the expected hours per week, or null.</summary>
        public decimal? HoursPerWeek { get; set; }

        /// <summary>Gets or sets the status: 1 Proposed, 2 Sponsor Approved, 3 Running, 4 Final Submitted, 5 Reviewed.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the hours logged.</summary>
        public decimal HoursLogged { get; set; }

        /// <summary>Gets or sets the hours confirmed.</summary>
        public decimal HoursConfirmed { get; set; }
    }

    /// <summary>
    /// One placement with the caller's permissions.
    /// </summary>
    public class PlacementResult: PlacementListResult
    {
        /// <summary>Gets or sets the sponsor's name.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the site.</summary>
        public int SiteId { get; set; }

        /// <summary>Gets or sets the placement type.</summary>
        public int PlacementTypeId { get; set; }

        /// <summary>Gets or sets the learning goals, or null.</summary>
        public string? Goals { get; set; }

        /// <summary>Gets or sets who approved the site for the sponsor, or null.</summary>
        public string? SponsorApprovedBy { get; set; }

        /// <summary>Gets or sets the day of the sponsor's approval, or null.</summary>
        public DateTime? SponsorApprovedOn { get; set; }

        /// <summary>Gets or sets the Admin's review comment, or null.</summary>
        public string? ReviewComment { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may change the placement.</summary>
        public bool CanManage { get; set; }
    }

    /// <summary>
    /// One weekly log.
    /// </summary>
    public class WeeklyLogResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the first day of the week.</summary>
        public DateTime WeekStarting { get; set; }

        /// <summary>Gets or sets the hours.</summary>
        public decimal Hours { get; set; }

        /// <summary>Gets or sets the activities, or null.</summary>
        public string? Activities { get; set; }

        /// <summary>Gets or sets a value indicating whether the week is confirmed.</summary>
        public bool IsConfirmed { get; set; }

        /// <summary>Gets or sets when it was confirmed, or null.</summary>
        public DateTime? ConfirmedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the Admin confirmed it for the supervisor.</summary>
        public bool ConfirmedByAdmin { get; set; }
    }

    /// <summary>
    /// One supervisor evaluation of a placement.
    /// </summary>
    public class SupervisorEvaluationResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the evaluation: 1 Mid-Point, 2 Final.</summary>
        public byte EvaluationType { get; set; }

        /// <summary>Gets or sets how it reaches the portal: 1 Parish Portal, 2 Emailed Link, 3 External.</summary>
        public byte Channel { get; set; }

        /// <summary>Gets or sets the overall comment, or null.</summary>
        public string? OverallComment { get; set; }

        /// <summary>Gets or sets who filled it in, or null.</summary>
        public string? SubmittedByName { get; set; }

        /// <summary>Gets or sets when it was submitted, or null.</summary>
        public DateTime? SubmittedAt { get; set; }

        /// <summary>Gets or sets when the Admin reviewed it, or null.</summary>
        public DateTime? ReviewedAt { get; set; }

        /// <summary>Gets or sets the annual evaluation it is attached to, or null.</summary>
        public int? AttachedEvaluationId { get; set; }

        /// <summary>Gets or sets a value indicating whether a supervisor link was sent.</summary>
        public bool LinkSent { get; set; }
    }

    /// <summary>
    /// One rated skill of a supervisor evaluation.
    /// </summary>
    public class SupervisorItemResult
    {
        /// <summary>Gets or sets the supervisor evaluation.</summary>
        public int SupervisorEvaluationId { get; set; }

        /// <summary>Gets or sets the pastoral skill.</summary>
        public string Skill { get; set; } = string.Empty;

        /// <summary>Gets or sets the rating, or null.</summary>
        public int? RatingId { get; set; }

        /// <summary>Gets or sets the name of the rating, or null.</summary>
        public string? RatingName { get; set; }

        /// <summary>Gets or sets the comment, or null.</summary>
        public string? Comment { get; set; }
    }

    /// <summary>
    /// One placement page: the outcome, the placement and its parts.
    /// </summary>
    public class PlacementDetailResult
    {
        /// <summary>Gets or sets the outcome: 1 found, -6 not found or not visible.</summary>
        [JsonIgnore]
        public int Result { get; set; }

        /// <summary>Gets or sets the placement, or null when it is refused.</summary>
        public PlacementResult? Placement { get; set; }

        /// <summary>Gets or sets the weekly logs.</summary>
        public List<WeeklyLogResult> Logs { get; set; } = [];

        /// <summary>Gets or sets the supervisor evaluations.</summary>
        public List<SupervisorEvaluationResult> Evaluations { get; set; } = [];

        /// <summary>Gets or sets the rated skills of the supervisor evaluations.</summary>
        public List<SupervisorItemResult> Items { get; set; } = [];

        /// <summary>Gets or sets the history (the audit rows of the placement).</summary>
        public List<SeminarianHistoryResult> History { get; set; } = [];
    }
}
