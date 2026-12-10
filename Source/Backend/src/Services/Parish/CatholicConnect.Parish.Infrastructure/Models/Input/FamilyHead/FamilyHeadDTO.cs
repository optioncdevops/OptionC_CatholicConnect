namespace CatholicConnect.Parish.Infrastructure.Models.Input.FamilyHead
{
    /// <summary>
    /// Input DTO of the Change Head Of Family dialog: the family, the new head (an eligible member of the family), the date the change takes effect and the
    /// reason. The parish and the user who makes the change come from the token. Bound from the JSON body of FamilyHeadController.ChangeFamilyHead.
    /// </summary>
    public class FamilyHeadChangeDTO
    {
        /// <summary>
        /// Gets or sets the family (Parish.Family.Id).
        /// </summary>
        public int FamilyId { get; set; }

        /// <summary>
        /// Gets or sets the new Head of Family (Parish.Member.Id of an eligible member of the family).
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets the date the change takes effect (required, not in the future; only the date part is kept).
        /// </summary>
        public DateTime? EffectiveOn { get; set; }

        /// <summary>
        /// Gets or sets the reason of the change (required).
        /// </summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query of the Head Of Family Report (the families whose head is not valid): the shared paging, search (prefix of the family code or name) and sort
    /// (code, name, issue), and an optional issue filter.
    /// </summary>
    public class FamilyHeadIssueQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the issue the report is limited to (a FamilyHeadIssueType), or null for every issue.
        /// </summary>
        public byte? IssueType { get; set; }
    }
}
