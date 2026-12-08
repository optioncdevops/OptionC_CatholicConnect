namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Job
{
    /// <summary>
    /// One place of a job's audience (PHASE.md JP2 section 3, Place): Everyone is { PlaceKind 0, PlaceId 0 }; a diocese, vicariate (deanery) or parish is its kind
    /// and id. Serialised into the @Places JSON with these property names (JobPortal.usp_JobAudience_Manage reads $.PlaceKind and $.PlaceId).
    /// </summary>
    public class AudiencePlaceDTO
    {
        /// <summary>
        /// Gets or sets the kind of place (AudienceKind: 0 Everyone, 1 diocese, 2 vicariate, 3 parish).
        /// </summary>
        public int PlaceKind { get; set; }

        /// <summary>
        /// Gets or sets the place id (dbo.Diocese, dbo.Vicariate or dbo.Parish), or 0 for Everyone.
        /// </summary>
        public int PlaceId { get; set; }
    }

    /// <summary>
    /// One group of a job's audience (phase JP8 PHASE.md section 3, Group): a role kind (Clergy, Religious, Staff) is { GroupKind, GroupId 0 }; a ministry body or
    /// congregation is its kind and the Diocese.Ministry or dbo.Congregation id. Serialised into the @Groups JSON with these property names
    /// (JobPortal.usp_JobAudience_Manage reads $.GroupKind and $.GroupId).
    /// </summary>
    public class AudienceGroupDTO
    {
        /// <summary>
        /// Gets or sets the kind of group (JobPortal.AudienceGroupKind.Id; the kinds are data, read from GetJobAudience, never named in code).
        /// </summary>
        public int GroupKind { get; set; }

        /// <summary>
        /// Gets or sets the group id: 0 for a role kind, else the ministry body or congregation id.
        /// </summary>
        public int GroupId { get; set; }
    }

    /// <summary>
    /// Input DTO of JobController.SaveJobAudience: the job, the "also open to people who want to work here" flag and the whole place set, which replaces the one
    /// stored. An empty set means no audience (a new organization job): the job then cannot be published or reopened.
    /// </summary>
    public class JobAudienceDTO
    {
        /// <summary>
        /// Gets or sets the job id.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether people who want to work in the job's places may also see it (JP-D12; used by the rule from JP3), stored as sent.
        /// </summary>
        public bool OpenToMovers { get; set; }

        /// <summary>
        /// Gets or sets the places: Everyone alone, or up to AudienceLimits.PlacesMax dioceses, vicariates and parishes, each once; empty for no audience. Nullable
        /// so that a body without the list reaches JobAudienceDTOValidator and answers its catalog message instead of the framework's implicit "required" text.
        /// </summary>
        public List<AudiencePlaceDTO>? Places { get; set; } = [];

        /// <summary>
        /// Gets or sets the groups (phase JP8): up to AudienceLimits.GroupsMax, each once; empty when the job is not limited to groups. Nullable with no default so
        /// that a body without the list reaches JobAudienceDTOValidator and is refused (400): a stale client must never clear a limit and widen the audience.
        /// </summary>
        public List<AudienceGroupDTO>? Groups { get; set; }

        /// <summary>
        /// Gets or sets the version of the job read by GetJobAudience (JobAudienceResult.Version), sent back unchanged (script 778). A save whose version is not
        /// the job's current one is refused (409), so a stale form never replaces the audience. Nullable so that a body without it reaches the validator (400).
        /// </summary>
        public long? Version { get; set; }

        /// <summary>
        /// Writes the places as the @Places JSON array the procedure reads (System.Text.Json, the property names of AudiencePlaceDTO: PlaceKind, PlaceId). The
        /// places of the request are not changed.
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string ToSqlJson()
        {
            return JsonSerializer.Serialize((Places ?? []).Select(place => new AudiencePlaceDTO { PlaceKind = place.PlaceKind, PlaceId = place.PlaceId }));
        }

        /// <summary>
        /// Writes the groups as the @Groups JSON array the procedure reads (System.Text.Json, the property names of AudienceGroupDTO: GroupKind, GroupId), or null
        /// when the list is missing (the procedure then refuses the save; the validator already answers 400 first). The groups of the request are not changed.
        /// </summary>
        /// <returns>The JSON array, or null.</returns>
        public string? ToSqlGroupsJson()
        {
            return Groups is null ? null : JsonSerializer.Serialize(Groups.Select(group => new AudienceGroupDTO { GroupKind = group?.GroupKind ?? 0, GroupId = group?.GroupId ?? 0 }));
        }
    }

    /// <summary>
    /// Query of JobController.GetAudiencePlaces, the place picker: the paging and name-prefix search of PagedQueryDTO, the kind of place and an optional diocese.
    /// The places are always sorted by name, then id.
    /// </summary>
    public class AudiencePlaceQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the kind of place to list (AudienceKind 1 dioceses, 2 vicariates, 3 parishes).
        /// </summary>
        public int PlaceKind { get; set; }

        /// <summary>
        /// Gets or sets the diocese the vicariates or parishes are limited to, or null for every diocese (ignored for dioceses).
        /// </summary>
        public int? DioceseId { get; set; }
    }

    /// <summary>
    /// Query of JobController.GetAudienceGroups, the group picker (phase JP8 D8-6): the paging and name-prefix search of PagedQueryDTO (a congregation is also found
    /// by its abbreviation), the kind of group (a kind with choices: ministry body or congregation) and an optional diocese. The groups are always sorted by name,
    /// then id. A Parish Poster gets the groups of its own diocese only, whatever it sends.
    /// </summary>
    public class AudienceGroupQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the kind of group to list (JobPortal.AudienceGroupKind.Id of a kind with choices).
        /// </summary>
        public int GroupKind { get; set; }

        /// <summary>
        /// Gets or sets the diocese the groups are limited to (the ministry bodies of that diocese; the congregations present there), or null for every diocese
        /// the poster may target.
        /// </summary>
        public int? DioceseId { get; set; }
    }
}
