namespace CatholicConnect.Parish.Infrastructure.Models.Output.SacramentApplication
{
    /// <summary>
    /// One sacrament application (Parish.usp_SacramentApplication_Manage ActionIds 3 and 4): the member and family, what is asked, the decision and whether the
    /// sacrament is recorded by now.
    /// </summary>
    public class SacramentApplicationResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the sacrament (1 baptism, 2 first holy communion, 3 confirmation).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the member the sacrament is for.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the member's name ("Last, First").</summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's code, or null.</summary>
        public string? MemberCode { get; set; }

        /// <summary>Gets or sets the family's code, or null.</summary>
        public string? FamilyCode { get; set; }

        /// <summary>Gets or sets the family's name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the preferred date, or null.</summary>
        public DateTime? PreferredDate { get; set; }

        /// <summary>Gets or sets the notes of the head, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the status (1 pending, 2 approved, 3 rejected).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets when the application was made (UTC).</summary>
        public DateTime RequestedAt { get; set; }

        /// <summary>Gets or sets the name of the head who applied, or null.</summary>
        public string? RequestedByName { get; set; }

        /// <summary>Gets or sets when the application was decided (UTC), or null.</summary>
        public DateTime? DecidedAt { get; set; }

        /// <summary>Gets or sets the name of the decider, or null.</summary>
        public string? DecidedByName { get; set; }

        /// <summary>Gets or sets the note of the decision, or null.</summary>
        public string? DecisionNote { get; set; }

        /// <summary>Gets or sets a value indicating whether the member has the sacrament by now (a register entry in any parish or a date in the sacrament summary).</summary>
        public bool IsReceived { get; set; }
    }

    /// <summary>
    /// One member the Head of Family may apply for (Parish.usp_SacramentApplication_Manage ActionId 5, second result set): what the member received and has open.
    /// </summary>
    public class SacramentApplicationMemberResult
    {
        /// <summary>Gets or sets the member's identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member's name ("Last, First").</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship to the head.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member received Baptism.</summary>
        public bool HasBaptism { get; set; }

        /// <summary>Gets or sets a value indicating whether the member received First Holy Communion.</summary>
        public bool HasEucharist { get; set; }

        /// <summary>Gets or sets a value indicating whether the member received Confirmation.</summary>
        public bool HasConfirmation { get; set; }

        /// <summary>Gets or sets a value indicating whether an application for Baptism is open (pending, or approved and not yet recorded).</summary>
        public bool OpenBaptism { get; set; }

        /// <summary>Gets or sets a value indicating whether an application for First Holy Communion is open.</summary>
        public bool OpenEucharist { get; set; }

        /// <summary>Gets or sets a value indicating whether an application for Confirmation is open.</summary>
        public bool OpenConfirmation { get; set; }
    }

    /// <summary>
    /// The application form options of the signed-in member (Parish.usp_SacramentApplication_Manage ActionId 5): whether the member heads the family, and the members
    /// the head may apply for.
    /// </summary>
    public class SacramentApplicationOptionsResult
    {
        /// <summary>Gets or sets a value indicating whether the signed-in member is the Head of Family (only the head applies).</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets the members the head may apply for (empty for a member who is not the head).</summary>
        public List<SacramentApplicationMemberResult> Members { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the add and decide actions.
    /// </summary>
    public class SacramentApplicationSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after a decision, or a SacramentApplicationSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the application procedure.
    /// </summary>
    public enum SacramentApplicationSaveStatus
    {
        /// <summary>Confirmation needs First Holy Communion received.</summary>
        EucharistNeeded = -6,

        /// <summary>First Holy Communion and Confirmation need Baptism received.</summary>
        BaptismNeeded = -5,

        /// <summary>The caller is not the Head of Family.</summary>
        NotHead = -4,

        /// <summary>The application was already approved or rejected.</summary>
        NotPending = -3,

        /// <summary>An application for the member and the sacrament is open.</summary>
        OpenExists = -2,

        /// <summary>The member already received the sacrament.</summary>
        Received = -1,

        /// <summary>Not found (the member is not of the head's family, or the application is not of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
