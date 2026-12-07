namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Milestone
{
    /// <summary>
    /// The lists of the Milestones pages and what the caller may do.
    /// </summary>
    public class MilestoneLookupsResult
    {
        /// <summary>Gets or sets what the caller may do.</summary>
        public FormationCallerResult Caller { get; set; } = new();

        /// <summary>Gets or sets the Active seminarians (Formation Decisions only).</summary>
        public List<SeminarianOptionResult> Seminarians { get; set; } = [];
    }

    /// <summary>
    /// The columns a petition shows in the list and on its page.
    /// </summary>
    public class PetitionBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the seminarian's name.</summary>
        public string SeminarianName { get; set; } = string.Empty;

        /// <summary>Gets or sets the sponsor's name.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the milestone: 1 Candidacy, 2 Lector, 3 Acolyte, 4 Diaconate, 5 Priesthood.</summary>
        public byte Milestone { get; set; }

        /// <summary>Gets or sets the day of the petition.</summary>
        public DateTime PetitionDate { get; set; }

        /// <summary>Gets or sets the planned day of the ceremony, or null.</summary>
        public DateTime? PlannedDate { get; set; }

        /// <summary>Gets or sets the status: 1 Petitioned, 2 Voting, 3 Sent To Sponsor, 4 Called, 5 Deferred, 6 Not Called, 7 Received.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the result of the last check of the canonical checks, or null when not checked since the last change.</summary>
        public bool? ChecksPassed { get; set; }

        /// <summary>Gets or sets the Admin's recommendation (1 Recommend, 2 Do Not Recommend), or null.</summary>
        public byte? AdminRecommendation { get; set; }

        /// <summary>Gets or sets the day of the sponsor's decision, or null.</summary>
        public DateTime? DecisionDate { get; set; }

        /// <summary>Gets or sets the day of the ceremony, or null.</summary>
        public DateTime? CeremonyDate { get; set; }
    }

    /// <summary>
    /// One row of the petitions list.
    /// </summary>
    public class PetitionListResult: PetitionBaseResult
    {
        /// <summary>Gets or sets the number of votes cast.</summary>
        public int VotesCount { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller is his spiritual director (cannot vote).</summary>
        public bool Locked { get; set; }
    }

    /// <summary>
    /// One petition with the caller's permissions.
    /// </summary>
    public class PetitionResult: PetitionBaseResult
    {
        /// <summary>Gets or sets the sponsor type: 1 Diocese, 2 Congregation.</summary>
        public byte SponsorType { get; set; }

        /// <summary>Gets or sets a value indicating whether he is a professed religious (Candidacy is not needed).</summary>
        public bool IsProfessedReligious { get; set; }

        /// <summary>Gets or sets the petition letter, or null.</summary>
        public string? PetitionLetter { get; set; }

        /// <summary>Gets or sets the day of the declaration of freedom, or null.</summary>
        public DateTime? DeclarationOfFreedomOn { get; set; }

        /// <summary>Gets or sets the day of the retreat, or null.</summary>
        public DateTime? RetreatDate { get; set; }

        /// <summary>Gets or sets the place of the retreat, or null.</summary>
        public string? RetreatPlace { get; set; }

        /// <summary>Gets or sets the day the certificates were received, or null.</summary>
        public DateTime? CertificatesReceivedOn { get; set; }

        /// <summary>Gets or sets the day of the scrutiny, or null.</summary>
        public DateTime? ScrutinyOn { get; set; }

        /// <summary>Gets or sets the day of the promise of celibacy, or null.</summary>
        public DateTime? CelibacyPromiseOn { get; set; }

        /// <summary>Gets or sets the day of perpetual vows, or null.</summary>
        public DateTime? PerpetualVowsOn { get; set; }

        /// <summary>Gets or sets the note of the recommendation, or null.</summary>
        public string? RecommendationNote { get; set; }

        /// <summary>Gets or sets when it was sent to the sponsor, or null.</summary>
        public DateTime? SentToSponsorAt { get; set; }

        /// <summary>Gets or sets who decided for the sponsor, or null.</summary>
        public string? SponsorAuthorityName { get; set; }

        /// <summary>Gets or sets the office of who decided, or null.</summary>
        public byte? SponsorAuthorityOffice { get; set; }

        /// <summary>Gets or sets the note of the decision, or null.</summary>
        public string? DecisionNote { get; set; }

        /// <summary>Gets or sets who issued the dimissorial letter, or null.</summary>
        public string? DimissorialIssuedBy { get; set; }

        /// <summary>Gets or sets the day of the dimissorial letter, or null.</summary>
        public DateTime? DimissorialDate { get; set; }

        /// <summary>Gets or sets the place of the ceremony, or null.</summary>
        public string? CeremonyPlace { get; set; }

        /// <summary>Gets or sets the ordaining bishop, or null.</summary>
        public string? OrdainingBishopName { get; set; }

        /// <summary>Gets or sets the see of the ordaining bishop, or null.</summary>
        public string? OrdainingBishopSee { get; set; }

        /// <summary>Gets or sets the number of staff who may vote.</summary>
        public int VotersTotal { get; set; }

        /// <summary>Gets or sets the caller's vote, or null.</summary>
        public byte? MyVote { get; set; }

        /// <summary>Gets or sets the comment of the caller's vote, or null.</summary>
        public string? MyVoteComment { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller is his spiritual director and cannot vote.</summary>
        public bool ExcludedAsDirector { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller holds Formation Decisions (every step but the vote).</summary>
        public bool CanDecide { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may vote now.</summary>
        public bool CanVote { get; set; }
    }

    /// <summary>
    /// One canonical check of a petition.
    /// </summary>
    public class MilestoneCheckResult
    {
        /// <summary>Gets or sets the check (1 to 15).</summary>
        public byte CheckType { get; set; }

        /// <summary>Gets or sets the state: 1 passed, 0 failed, 2 not applicable.</summary>
        public byte State { get; set; }

        /// <summary>Gets or sets the day the check refers to, or null.</summary>
        public DateTime? On { get; set; }

        /// <summary>Gets or sets his age on the planned day (age checks), or null.</summary>
        public int? Age { get; set; }

        /// <summary>Gets or sets the label of the check (written by the API).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the canon of the check (written by the API), or an empty text.</summary>
        public string Canon { get; set; } = string.Empty;
    }

    /// <summary>
    /// One petition page: the outcome, the petition and its parts.
    /// </summary>
    public class PetitionDetailResult
    {
        /// <summary>Gets or sets the outcome: 1 found, -6 not found or not visible.</summary>
        [JsonIgnore]
        public int Result { get; set; }

        /// <summary>Gets or sets the petition, or null when it is refused.</summary>
        public PetitionResult? Petition { get; set; }

        /// <summary>Gets or sets the canonical checks.</summary>
        public List<MilestoneCheckResult> Checks { get; set; } = [];

        /// <summary>Gets or sets the votes.</summary>
        public List<VoteResult> Votes { get; set; } = [];

        /// <summary>Gets or sets the history (the audit rows of the petition).</summary>
        public List<SeminarianHistoryResult> History { get; set; } = [];
    }
}
