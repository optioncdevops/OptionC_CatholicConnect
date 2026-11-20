namespace CatholicConnect.Parish.Infrastructure.Models.Output.MassRequest
{
    /// <summary>
    /// One row of the mass request list and report (Parish.usp_MassRequest_Manage ActionId 5).
    /// </summary>
    public class MassRequestListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the church of the mass (the parish or one of its mission parishes).</summary>
        public int ChurchId { get; set; }

        /// <summary>Gets or sets the church name.</summary>
        public string ChurchName { get; set; } = string.Empty;

        /// <summary>Gets or sets who asks (1 Family, 2 Visitor, 3 Member).</summary>
        public byte RequesterKind { get; set; }

        /// <summary>Gets or sets the family, or null for a visitor.</summary>
        public int? FamilyId { get; set; }

        /// <summary>Gets or sets the family name, or null for a visitor.</summary>
        public string? FamilyName { get; set; }

        /// <summary>Gets or sets the member, or null for a visitor.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the requester's first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the requester's last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets the requester's full name.</summary>
        public string RequesterName => $"{FirstName} {LastName}".Trim();

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets whom the mass is dedicated to, or null.</summary>
        public string? DedicatedTo { get; set; }

        /// <summary>Gets or sets the intention.</summary>
        public string Intention { get; set; } = string.Empty;

        /// <summary>Gets or sets the first choice date.</summary>
        public DateTime FirstChoiceDate { get; set; }

        /// <summary>Gets or sets the second choice date, or null.</summary>
        public DateTime? SecondChoiceDate { get; set; }

        /// <summary>Gets or sets the status (1 Requested, 2 Approved, 3 Rejected).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the amount recorded with the approval, or null.</summary>
        public decimal? PaymentAmount { get; set; }

        /// <summary>Gets or sets the reason of a rejection, or null.</summary>
        public string? DecisionReason { get; set; }

        /// <summary>Gets or sets when the request was made (UTC).</summary>
        public DateTime RequestedAt { get; set; }

        /// <summary>Gets or sets when the request was approved or rejected (UTC), or null (the legacy "Date Of Response").</summary>
        public DateTime? DecidedAt { get; set; }
    }

    /// <summary>
    /// One mass request with its detail columns (Parish.usp_MassRequest_Manage ActionId 4).
    /// </summary>
    public class MassRequestResult: MassRequestListResult
    {
        /// <summary>Gets or sets the additional information, or null.</summary>
        public string? AdditionalInformation { get; set; }

        /// <summary>Gets or sets the name of the user who decided, or null.</summary>
        public string? DecidedByName { get; set; }
    }

    /// <summary>
    /// The columns of a member that the mass request form shows (the family, the names and the contact), shared by the own member of ActionId 7 and the rows of
    /// the member lookup of ActionId 8.
    /// </summary>
    public class MassRequestMemberBaseResult
    {
        /// <summary>Gets or sets the family.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail (the member's, else the login), or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;
    }

    /// <summary>
    /// The own member of a parishioner of role 10 (ActionId 7, second result set): the requester of every request the parishioner makes.
    /// </summary>
    public class MassRequestOwnMemberResult: MassRequestMemberBaseResult
    {
        /// <summary>Gets or sets the member.</summary>
        public int MemberId { get; set; }
    }

    /// <summary>
    /// The lists of the mass request form (ActionId 7): the churches, whether the caller has the member view (role 10) and that caller's own member.
    /// </summary>
    public class MassRequestOptionsResult
    {
        /// <summary>Gets or sets the parish and its live mission parishes (the parish first).</summary>
        public List<LookupResult> Churches { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the caller is a parishioner of role 10 (the member view: own requests, the simpler form, no decision).</summary>
        public bool IsMemberView { get; set; }

        /// <summary>Gets or sets the caller's own member (role 10 only), or null.</summary>
        public MassRequestOwnMemberResult? OwnMember { get; set; }
    }

    /// <summary>
    /// One member of the member lookup of the mass request form (ActionId 8).
    /// </summary>
    public class MassRequestMemberResult: MassRequestMemberBaseResult
    {
        /// <summary>Gets or sets the member.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome of a mass request insert, update or delete: the new id or 1 on success, otherwise a <see cref="MassRequestSaveStatus"/> value.
    /// </summary>
    public class MassRequestSaveResult
    {
        /// <summary>Gets or sets the outcome.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome of an approval or rejection with, on success, the values of the decision mail (ActionId 6).
    /// </summary>
    public class MassRequestDecisionResult: MassRequestSaveResult
    {
        /// <summary>Gets or sets the e-mail of the request, or null on a refusal.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the requester's first name, or null on a refusal.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the requester's last name, or null on a refusal.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the intention, or null on a refusal.</summary>
        public string? Intention { get; set; }

        /// <summary>Gets or sets whom the mass is dedicated to, or null.</summary>
        public string? DedicatedTo { get; set; }

        /// <summary>Gets or sets the first choice date, or null on a refusal.</summary>
        public DateTime? FirstChoiceDate { get; set; }

        /// <summary>Gets or sets the second choice date, or null.</summary>
        public DateTime? SecondChoiceDate { get; set; }

        /// <summary>Gets or sets the church name, or null on a refusal.</summary>
        public string? ChurchName { get; set; }

        /// <summary>Gets or sets the amount of an approval, or null.</summary>
        public decimal? PaymentAmount { get; set; }

        /// <summary>Gets or sets the reason of a rejection, or null.</summary>
        public string? DecisionReason { get; set; }
    }

    /// <summary>
    /// The refusal codes of Parish.usp_MassRequest_Manage (script 149).
    /// </summary>
    public enum MassRequestSaveStatus
    {
        /// <summary>The member already has a live request (not rejected) for the same first choice date (the legacy -99).</summary>
        Duplicate = -99,

        /// <summary>The request is no longer Requested (approved or rejected).</summary>
        AlreadyDecided = -98,

        /// <summary>No e-mail or mobile: none typed and none on the member.</summary>
        ContactMissing = -8,

        /// <summary>A parishioner of role 10 who is not a member of the parish.</summary>
        NotAMember = -7,

        /// <summary>The requester does not fit the kind (a visitor without both names, a family request whose member is not of the family, an unknown kind).</summary>
        RequesterInvalid = -6,

        /// <summary>A parishioner of role 10 tried to decide.</summary>
        DecisionForbidden = -5,

        /// <summary>The second choice date is not after the first.</summary>
        SecondDateInvalid = -3,

        /// <summary>Not found (the request, the church or the member is not of the parish, or the request is not the caller's own for role 10).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
