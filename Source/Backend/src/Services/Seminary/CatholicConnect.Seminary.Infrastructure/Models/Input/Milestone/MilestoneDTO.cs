namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Milestone
{
    /// <summary>
    /// The petitions: paging, search, sort (PetitionDate, Seminarian, Milestone, Status) and the milestone and status filters.
    /// </summary>
    public class PetitionQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the milestone filter (1 Candidacy to 5 Priesthood), or null for all.</summary>
        public byte? Milestone { get; set; }

        /// <summary>Gets or sets the status filter (1 Petitioned to 7 Received), or null for all.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The text a new petition and its later facts share: the planned day of the ceremony and the petition letter.
    /// </summary>
    public class PetitionTextDTO
    {
        /// <summary>Gets or sets the planned day of the ceremony, or null.</summary>
        public DateTime? PlannedDate { get; set; }

        /// <summary>Gets or sets the petition letter, or null.</summary>
        public string? PetitionLetter { get; set; }
    }

    /// <summary>
    /// Add Petition (Formation Decisions group): a paper petition the Admin enters for the seminarian.
    /// </summary>
    public class AddPetitionDTO: PetitionTextDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the milestone: 1 Candidacy, 2 Lector, 3 Acolyte, 4 Diaconate, 5 Priesthood.</summary>
        public byte Milestone { get; set; }

        /// <summary>Gets or sets the day of the petition.</summary>
        public DateTime PetitionDate { get; set; }
    }

    /// <summary>
    /// Save Petition Details (Formation Decisions group): the facts the canonical checks need.
    /// </summary>
    public class PetitionFactsDTO: PetitionTextDTO
    {
        /// <summary>Gets or sets the petition.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the day of the declaration of freedom, or null.</summary>
        public DateTime? DeclarationOfFreedomOn { get; set; }

        /// <summary>Gets or sets the day of the retreat, or null.</summary>
        public DateTime? RetreatDate { get; set; }

        /// <summary>Gets or sets the place of the retreat, or null.</summary>
        public string? RetreatPlace { get; set; }

        /// <summary>Gets or sets the day the baptism and confirmation certificates were received, or null.</summary>
        public DateTime? CertificatesReceivedOn { get; set; }

        /// <summary>Gets or sets the day of the scrutiny, or null.</summary>
        public DateTime? ScrutinyOn { get; set; }

        /// <summary>Gets or sets the day of the promise of celibacy (diocesan), or null.</summary>
        public DateTime? CelibacyPromiseOn { get; set; }

        /// <summary>Gets or sets the day of perpetual vows (religious), or null.</summary>
        public DateTime? PerpetualVowsOn { get; set; }
    }

    /// <summary>
    /// One petition: the identifier every petition step carries (Open Voting takes only this).
    /// </summary>
    public class PetitionRefDTO
    {
        /// <summary>Gets or sets the petition.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// A vote on a petition (Formators and Faculty, while Voting).
    /// </summary>
    public class PetitionVoteDTO: PetitionRefDTO
    {
        /// <summary>Gets or sets the vote: 1 Recommend, 2 Do Not Recommend, 3 Abstain.</summary>
        public byte Vote { get; set; }

        /// <summary>Gets or sets the comment, or null.</summary>
        public string? Comment { get; set; }
    }

    /// <summary>
    /// Send To Sponsor (Formation Decisions group): the Admin's recommendation and a note.
    /// </summary>
    public class SendToSponsorDTO: PetitionRefDTO
    {
        /// <summary>Gets or sets the recommendation: 1 Recommend, 2 Do Not Recommend.</summary>
        public byte Recommendation { get; set; }

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Record Decision (Formation Decisions group): the sponsor's decision, recorded by the Admin.
    /// </summary>
    public class PetitionDecisionDTO: PetitionRefDTO
    {
        /// <summary>Gets or sets the decision: 4 Called, 5 Deferred, 6 Not Called.</summary>
        public byte Decision { get; set; }

        /// <summary>Gets or sets who decided for the sponsor.</summary>
        public string AuthorityName { get; set; } = string.Empty;

        /// <summary>Gets or sets the office of who decided: 1 Diocesan Bishop, 2 Provincial.</summary>
        public byte AuthorityOffice { get; set; }

        /// <summary>Gets or sets the day of the decision.</summary>
        public DateTime DecisionDate { get; set; }

        /// <summary>Gets or sets a note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Record Ceremony (Formation Decisions group): the day, the place and, for an ordination, the ordaining bishop and the dimissorial letter.
    /// </summary>
    public class CeremonyDTO: PetitionRefDTO
    {
        /// <summary>Gets or sets the day of the ceremony.</summary>
        public DateTime CeremonyDate { get; set; }

        /// <summary>Gets or sets the place, or null.</summary>
        public string? CeremonyPlace { get; set; }

        /// <summary>Gets or sets the ordaining bishop (Diaconate, Priesthood), or null.</summary>
        public string? BishopName { get; set; }

        /// <summary>Gets or sets the see of the ordaining bishop, or null.</summary>
        public string? BishopSee { get; set; }

        /// <summary>Gets or sets a value indicating whether the ordaining bishop is not the sponsor's own bishop (a dimissorial letter is then needed).</summary>
        public bool OtherBishop { get; set; }

        /// <summary>Gets or sets who issued the dimissorial letter, or null.</summary>
        public string? DimissorialIssuedBy { get; set; }

        /// <summary>Gets or sets the day of the dimissorial letter, or null.</summary>
        public DateTime? DimissorialDate { get; set; }
    }
}
