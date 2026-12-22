namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Job
{
    /// <summary>
    /// The shown columns every item of a job's audience has, a place or a group (rule 0.26): its name and where it belongs.
    /// </summary>
    public class AudienceItemResult
    {
        /// <summary>
        /// Gets or sets the name of the item ("Everyone" for Everyone; the kind's name for a role kind of group).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets where the item belongs: the diocese of a parish, "parish, diocese" of a school, "{kind}, {diocese}" of a ministry body, the
        /// abbreviation of a congregation, or null.
        /// </summary>
        public string? ParentName { get; set; }
    }

    /// <summary>
    /// One place of a job's audience or of the place picker (PHASE.md JP2 section 3, PlaceView): the second result set of usp_JobAudience_Manage 1 and the page of
    /// usp_JobAudience_Manage 3.
    /// </summary>
    public class AudiencePlaceResult: AudienceItemResult
    {
        /// <summary>
        /// Gets or sets the kind of place (AudienceKind: 0 Everyone, 1 diocese, 3 parish, 4 school).
        /// </summary>
        public int PlaceKind { get; set; }

        /// <summary>
        /// Gets or sets the place id, or 0 for Everyone.
        /// </summary>
        public int PlaceId { get; set; }
    }

    /// <summary>
    /// One group of a job's audience or of the group picker (phase JP8 PHASE.md section 3, GroupView): the third result set of usp_JobAudience_Manage 1 and the
    /// page of usp_JobAudience_Manage 4.
    /// </summary>
    public class AudienceGroupResult: AudienceItemResult
    {
        /// <summary>
        /// Gets or sets the kind of group (JobPortal.AudienceGroupKind.Id).
        /// </summary>
        public int GroupKind { get; set; }

        /// <summary>
        /// Gets or sets the group id: 0 for a role kind, else the ministry body or congregation id.
        /// </summary>
        public int GroupId { get; set; }
    }

    /// <summary>
    /// One active kind of group (phase JP8 PHASE.md section 3, GroupKindView): the fourth result set of usp_JobAudience_Manage 1, in the kinds' order. It shares
    /// only the name with the group row (no ParentName), so it does not inherit AudienceItemResult.
    /// </summary>
    public class AudienceGroupKindResult
    {
        /// <summary>
        /// Gets or sets the kind id.
        /// </summary>
        public int GroupKind { get; set; }

        /// <summary>
        /// Gets or sets the kind's name (Title Case, shown).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the kind has choices picked from GetAudienceGroups (ministry body, congregation); false for a role kind, which
        /// is a tick.
        /// </summary>
        public bool HasChoices { get; set; }
    }

    /// <summary>
    /// One page of the group picker (usp_JobAudience_Manage 4, phase JP8 D8-6): the Result code first (1, or a negative JobManageStatus: -2 not a Poster, -6 a kind
    /// without choices), then the page and the total.
    /// </summary>
    public class AudienceGroupPageResult
    {
        /// <summary>
        /// Gets or sets 1, or a negative JobManageStatus code (then the page is empty).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the page of groups, sorted by name then id.
        /// </summary>
        public PagedResult<AudienceGroupResult> Page { get; set; } = new();
    }

    /// <summary>
    /// The audience of a job of the poster's unit (JobController.GetJobAudience): the first result set of usp_JobAudience_Manage 1 with the places under it.
    /// </summary>
    public class JobAudienceResult
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether people who want to work in the job's places may also see it.
        /// </summary>
        public bool OpenToMovers { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the poster may choose any place (a Diocese or Organization Poster); false for a Parish Poster, who chooses only
        /// its own parish and diocese (a School Poster: also its school).
        /// </summary>
        public bool AnyPlace { get; set; }

        /// <summary>
        /// Gets or sets the version of the job (its last change in milliseconds since 1970, script 778): SaveJobAudience sends it back and is refused when the
        /// job changed since this read.
        /// </summary>
        public long Version { get; set; }

        /// <summary>
        /// Gets or sets the places, sorted by kind, name and id; empty when the job has no audience.
        /// </summary>
        public List<AudiencePlaceResult> Places { get; set; } = [];

        /// <summary>
        /// Gets or sets the groups (phase JP8), sorted by the kind's order, name and id; empty when the job is not limited to groups.
        /// </summary>
        public List<AudienceGroupResult> Groups { get; set; } = [];

        /// <summary>
        /// Gets or sets the active kinds of group the poster may choose from, in their order (phase JP8).
        /// </summary>
        public List<AudienceGroupKindResult> GroupKinds { get; set; } = [];
    }
}
