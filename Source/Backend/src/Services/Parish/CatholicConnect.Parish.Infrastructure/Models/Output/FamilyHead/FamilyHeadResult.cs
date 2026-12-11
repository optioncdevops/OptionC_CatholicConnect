namespace CatholicConnect.Parish.Infrastructure.Models.Output.FamilyHead
{
    /// <summary>
    /// One member who may become the Head of Family (Parish.usp_FamilyHead_Manage ActionId 1): a live, active, not archived member of the family, 18 or
    /// older, whose relationship is head-eligible.
    /// </summary>
    public class FamilyHeadCandidateResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name ("Last, First").</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship name.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member is the current Head of Family.</summary>
        public bool IsHead { get; set; }
    }

    /// <summary>
    /// One change of the Head of Family (Parish.usp_FamilyHead_Manage ActionId 3): the Head Of Family History section of the Family History page.
    /// </summary>
    public class FamilyHeadHistoryResult
    {
        /// <summary>Gets or sets the history row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the previous head, or null when the family had none.</summary>
        public int? PreviousMemberId { get; set; }

        /// <summary>Gets or sets the name of the previous head, or null.</summary>
        public string? PreviousHeadName { get; set; }

        /// <summary>Gets or sets the new head, or null when the head was removed.</summary>
        public int? NewMemberId { get; set; }

        /// <summary>Gets or sets the name of the new head, or null.</summary>
        public string? NewHeadName { get; set; }

        /// <summary>Gets or sets the date the change took effect.</summary>
        public DateTime EffectiveOn { get; set; }

        /// <summary>Gets or sets the reason, or null for a change made by another save (Source 2).</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets where the change came from: 1 the Change Head Of Family action, 2 another family or member save, an import or a registration.</summary>
        public byte Source { get; set; }

        /// <summary>Gets or sets the name of the user who made the change, or null.</summary>
        public string? ChangedByName { get; set; }

        /// <summary>Gets or sets when the change was saved (UTC).</summary>
        public DateTime ChangedAt { get; set; }
    }

    /// <summary>
    /// One family of the Head Of Family Report (Parish.usp_FamilyHead_Manage ActionId 4): a live family of the parish whose head is not valid.
    /// </summary>
    public class FamilyHeadIssueResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the family code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the family is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the head the family points at, or null.</summary>
        public int? HeadMemberId { get; set; }

        /// <summary>Gets or sets the name of the head when it is a live member of the family, or null.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets the issue (a FamilyHeadIssueType).</summary>
        public byte IssueType { get; set; }

        /// <summary>Gets or sets how many members of the family could be chosen as head.</summary>
        public int EligibleMemberCount { get; set; }
    }

    /// <summary>
    /// The outcome row of a change of the Head of Family (Parish.usp_FamilyHead_Manage ActionId 2).
    /// </summary>
    public class FamilyHeadSaveResult
    {
        /// <summary>Gets or sets the result: a FamilyHeadChangeStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of a change of the Head of Family.
    /// </summary>
    public enum FamilyHeadChangeStatus
    {
        /// <summary>The member is already the Head of Family.</summary>
        AlreadyHead = -2,

        /// <summary>The member is not an eligible member of the family (not live, inactive, archived, under 18, or the relationship is not head-eligible).</summary>
        NotEligible = -1,

        /// <summary>The family is not a live family of the parish.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// Why the head of a family is not valid (the Head Of Family Report). The values are stored nowhere; they are those of Parish.usp_FamilyHead_Manage ActionId 4.
    /// </summary>
    public enum FamilyHeadIssueType: byte
    {
        /// <summary>The family has no head.</summary>
        NoHead = 1,

        /// <summary>The head is not a live member of the family.</summary>
        HeadNotInFamily = 2,

        /// <summary>The head is archived or inactive.</summary>
        HeadInactive = 3,

        /// <summary>The head's relationship is not head-eligible.</summary>
        RelationshipNotEligible = 4,

        /// <summary>The head is under 18.</summary>
        HeadUnderAge = 5
    }
}
