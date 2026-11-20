namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationFormation
{
    /// <summary>
    /// The member columns every formation output shows: the member and the derived kind.
    /// </summary>
    public class CongregationFormationMemberBaseResult
    {
        /// <summary>Gets or sets the member identifier (dbo.CongregationMember.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind (CongregationMemberKind: 1 Priest, 2 Brother, 3 Seminarian, 4 Sister), derived on read.</summary>
        public byte MemberKind { get; set; }
    }

    /// <summary>
    /// One row of the Formation tab of the Congregation Details page (result 1 of dbo.usp_CongregationFormation_Manage ActionId 1): a member in formation with the current
    /// stage (the latest formation row of the person), its start date and the profession dates.
    /// </summary>
    public class CongregationFormationListResult: CongregationFormationMemberBaseResult
    {
        /// <summary>Gets or sets the presence of the member.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the religious person (dbo.ReligiousPerson.Id); a pastor is never listed.</summary>
        public int ReligiousPersonId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member status (1 Active or 2 In Formation).</summary>
        public byte MemberStatus { get; set; }

        /// <summary>Gets or sets the current stage (dbo.FormationStage.Id), or null when the person has no formation row.</summary>
        public int? FormationStageId { get; set; }

        /// <summary>Gets or sets the name of the current stage, or null.</summary>
        public string? FormationStageName { get; set; }

        /// <summary>Gets or sets the start date of the current stage, or null.</summary>
        public DateTime? StageSince { get; set; }

        /// <summary>Gets or sets the entry date, or null.</summary>
        public DateTime? EntryDate { get; set; }

        /// <summary>Gets or sets the first profession date, or null.</summary>
        public DateTime? FirstProfessionDate { get; set; }

        /// <summary>Gets or sets the perpetual profession date, or null.</summary>
        public DateTime? PerpetualProfessionDate { get; set; }
    }

    /// <summary>
    /// The member of the Formation tab of the Member Details page (result 1 of dbo.usp_CongregationFormation_Manage ActionId 2): who the person is, so the page can open the
    /// right person form for a change. Its own row type next to the list row (backend Dapper pitfall).
    /// </summary>
    public class CongregationMemberFormationResult: CongregationFormationMemberBaseResult
    {
        /// <summary>Gets or sets the religious person, or null for a pastor.</summary>
        public int? ReligiousPersonId { get; set; }

        /// <summary>Gets or sets the pastor (dbo.UserDetails.Id), or null for a religious person.</summary>
        public int? UserId { get; set; }

        /// <summary>Gets or sets the formation rows in date order (result 2; read only, changed on the person form).</summary>
        public IReadOnlyList<CongregationFormationStageResult> Stages { get; set; } = [];
    }

    /// <summary>
    /// One formation row of a member (result 2 of dbo.usp_CongregationFormation_Manage ActionId 2): dbo.ReligiousPersonFormation for a religious person,
    /// Diocese.PersonFormation for a pastor.
    /// </summary>
    public class CongregationFormationStageResult
    {
        /// <summary>Gets or sets the formation row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the stage (dbo.FormationStage.Id).</summary>
        public int FormationStageId { get; set; }

        /// <summary>Gets or sets the stage name.</summary>
        public string FormationStageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the head of the institution.</summary>
        public string HeadOfInstitution { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the end date.</summary>
        public DateTime DateTo { get; set; }

        /// <summary>Gets or sets the place, or null.</summary>
        public string? Place { get; set; }
    }
}
