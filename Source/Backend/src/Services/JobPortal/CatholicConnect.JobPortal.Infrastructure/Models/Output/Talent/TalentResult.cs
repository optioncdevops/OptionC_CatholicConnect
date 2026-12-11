namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Talent
{
    /// <summary>
    /// The Result code of a Talent Search or invitation procedure (usp_TalentSearch_Manage, usp_Invitation_Manage; TalentStatus): a positive value is done or the
    /// new id.
    /// </summary>
    public class TalentResult
    {
        /// <summary>Gets or sets the Result code.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The Result code of a read and what it read when it is done (Data is null otherwise).
    /// </summary>
    /// <typeparam name="T">The type of what the read answers.</typeparam>
    public class TalentReadResult<T>: TalentResult
        where T : class
    {
        /// <summary>Gets or sets what the read answers, or null when it was refused.</summary>
        public T? Data { get; set; }
    }

    /// <summary>
    /// The new id of an invitation ({ id }).
    /// </summary>
    public class TalentSavedResult
    {
        /// <summary>Gets or sets the new id.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// A place a Parish Poster may filter on (its diocese, deanery and parish; usp_TalentSearch_Manage 1).
    /// </summary>
    public class TalentPlaceOptionResult: OptionResult
    {
        /// <summary>Gets or sets the kind of the place (1 diocese, 2 deanery, 3 parish).</summary>
        public int Kind { get; set; }
    }

    /// <summary>
    /// The filters of Talent Search (usp_TalentSearch_Manage 1, GetTalentFilters).
    /// </summary>
    public class TalentFiltersResult
    {
        /// <summary>Gets or sets a value indicating whether the poster may filter on any live place (false for a Parish Poster, who has its own places).</summary>
        public bool AnyPlace { get; set; }

        /// <summary>Gets or sets the own places of a Parish Poster (empty for the others).</summary>
        public List<TalentPlaceOptionResult> OwnPlaces { get; set; } = [];

        /// <summary>Gets or sets the active skills.</summary>
        public List<OptionResult> Skills { get; set; } = [];

        /// <summary>Gets or sets the employment types.</summary>
        public List<OptionResult> EmploymentTypes { get; set; } = [];

        /// <summary>Gets or sets the workplace types.</summary>
        public List<OptionResult> WorkplaceTypes { get; set; } = [];
    }

    /// <summary>
    /// One name of a person of a Talent Search page (a skill or a wanted type; result sets 3 to 5 of usp_TalentSearch_Manage 2); only the repository reads it.
    /// </summary>
    public class TalentNameRowResult
    {
        /// <summary>Gets or sets the person's account id.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of Talent Search (usp_TalentSearch_Manage 2, PHASE.md D7-4).
    /// </summary>
    public class TalentRowResult
    {
        /// <summary>Gets or sets the person's account id (the key of the profile and the invite).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the headline of the profile, or null.</summary>
        public string? Headline { get; set; }

        /// <summary>Gets or sets the most specific home place (parish, else deanery, else diocese, else organization), or null.</summary>
        public string? PlaceName { get; set; }

        /// <summary>Gets or sets why the person is in reach (TalentReach: 1 Lives Here, 2 Would Work Here).</summary>
        public int Reach { get; set; }

        /// <summary>Gets or sets how many of the chosen skills the person has.</summary>
        public int MatchedSkills { get; set; }

        /// <summary>Gets or sets up to 5 skills of the person, the matched ones first.</summary>
        public List<string> Skills { get; set; } = [];

        /// <summary>Gets or sets the wanted employment types.</summary>
        public List<string> EmploymentTypeNames { get; set; } = [];

        /// <summary>Gets or sets the wanted workplace types.</summary>
        public List<string> WorkplaceTypeNames { get; set; } = [];

        /// <summary>Gets or sets how many Verified badges the person shows.</summary>
        public int VerifiedCount { get; set; }

        /// <summary>Gets or sets when the profile was last changed (UTC), or null without a profile.</summary>
        public DateTime? ProfileUpdatedAt { get; set; }

        /// <summary>Gets or sets how many Pending invitations of the unit the person has.</summary>
        public int InvitedCount { get; set; }
    }

    /// <summary>
    /// One Place I Would Work of a person (result set 5 of usp_TalentSearch_Manage 3).
    /// </summary>
    public class TalentPlaceResult
    {
        /// <summary>Gets or sets the kind of the place (1 diocese, 2 deanery, 3 parish).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the name of the place.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the containing places ("diocese" of a deanery, "deanery, diocese" of a parish), or null.</summary>
        public string? ParentName { get; set; }
    }

    /// <summary>
    /// What a person wants (result sets 3 to 5 of usp_TalentSearch_Manage 3).
    /// </summary>
    public class TalentPreferencesResult
    {
        /// <summary>Gets or sets the wanted employment types.</summary>
        public List<string> EmploymentTypes { get; set; } = [];

        /// <summary>Gets or sets the wanted workplace types.</summary>
        public List<string> WorkplaceTypes { get; set; } = [];

        /// <summary>Gets or sets the Places I Would Work.</summary>
        public List<TalentPlaceResult> Places { get; set; } = [];
    }

    /// <summary>
    /// The columns of one person in reach that the person row of usp_TalentSearch_Manage 3 and the profile share (rule 0.26): the account id, the reach and
    /// when the profile was last changed.
    /// </summary>
    public class TalentPersonBaseResult
    {
        /// <summary>Gets or sets the person's account id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets why the person is in reach (TalentReach).</summary>
        public int Reach { get; set; }

        /// <summary>Gets or sets when the profile was last changed (UTC), or null without a profile.</summary>
        public DateTime? ProfileUpdatedAt { get; set; }
    }

    /// <summary>
    /// The person row of usp_TalentSearch_Manage 3 (result set 2); only the repository reads it.
    /// </summary>
    public class TalentPersonRowResult: TalentPersonBaseResult
    {
        /// <summary>Gets or sets the profile JSON (the snapshot keys without Email).</summary>
        public string? Profile { get; set; }
    }

    /// <summary>
    /// The profile of one person in reach (usp_TalentSearch_Manage 3, PHASE.md D7-5): never the e-mail, a résumé, the birth date or a source id.
    /// </summary>
    public class TalentProfileResult: TalentPersonBaseResult
    {
        /// <summary>Gets or sets the JSON the procedure built (the snapshot keys without Email); read into Profile by the service, never sent.</summary>
        [JsonIgnore]
        public string? ProfileJson { get; set; }

        /// <summary>Gets or sets the live profile (the keys of the application snapshot without the e-mail).</summary>
        public SnapshotProfileResult Profile { get; set; } = new();

        /// <summary>Gets or sets what the person wants.</summary>
        public TalentPreferencesResult Preferences { get; set; } = new();

        /// <summary>Gets or sets the unit's invitations to the person, newest first.</summary>
        public List<InvitationRowResult> Invitations { get; set; } = [];
    }

    /// <summary>
    /// One job of the invite form (usp_Invitation_Manage 4): an Open job of the unit and whether it can be chosen.
    /// </summary>
    public class InviteJobResult
    {
        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the hiring unit's name.</summary>
        public string HiringName { get; set; } = string.Empty;

        /// <summary>Gets or sets the closing date (a calendar date).</summary>
        public DateTime ClosingDate { get; set; }

        /// <summary>Gets or sets a value indicating whether the job can be chosen.</summary>
        public bool CanInvite { get; set; }

        /// <summary>Gets or sets why (InviteJobReason: 0 can invite, 1 already invited, 2 already applied, 3 cannot see this job).</summary>
        public int Reason { get; set; }
    }

    /// <summary>
    /// The invite form of one person (usp_Invitation_Manage 4, GetInviteJobs).
    /// </summary>
    public class InviteJobsResult
    {
        /// <summary>Gets or sets the person's name.</summary>
        public string SeekerName { get; set; } = string.Empty;

        /// <summary>Gets or sets one page of the unit's Open jobs, title A to Z.</summary>
        public PagedResult<InviteJobResult> Page { get; set; } = new();
    }
}
