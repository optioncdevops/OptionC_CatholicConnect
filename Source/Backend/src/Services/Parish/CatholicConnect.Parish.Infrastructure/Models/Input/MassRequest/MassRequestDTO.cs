namespace CatholicConnect.Parish.Infrastructure.Models.Input.MassRequest
{
    /// <summary>
    /// Who asks for a mass (the legacy RequestBy ids, Parish.MassRequest.RequesterKind).
    /// </summary>
    public enum MassRequestKind
    {
        /// <summary>A family, through one of its members.</summary>
        Family = 1,

        /// <summary>A visitor who is not a member of the parish.</summary>
        Visitor = 2,

        /// <summary>A member for himself or herself (always the kind of a parishioner of role 10).</summary>
        Member = 3
    }

    /// <summary>
    /// The status of a mass request (Parish.MassRequest.Status).
    /// </summary>
    public enum MassRequestStatus
    {
        /// <summary>Asked, not decided yet: the only status in which the request may be changed or deleted.</summary>
        Requested = 1,

        /// <summary>Approved, with the amount recorded.</summary>
        Approved = 2,

        /// <summary>Rejected, with the reason.</summary>
        Rejected = 3
    }

    /// <summary>
    /// The columns every mass request save sends (add and update). The parish, the caller and the audit values are the token's; for a parishioner of role 10 the
    /// requester kind, the family, the member, the names, the e-mail and the mobile are ignored and taken from the caller's own member.
    /// </summary>
    public class MassRequestBaseDTO
    {
        /// <summary>Gets or sets the church of the mass: the signed-in parish or one of its mission parishes; null for the parish.</summary>
        public int? ChurchId { get; set; }

        /// <summary>Gets or sets who asks (1 Family, 2 Visitor, 3 Member).</summary>
        public MassRequestKind RequesterKind { get; set; } = MassRequestKind.Family;

        /// <summary>Gets or sets the family of a family request, or null (checked against the member's family; the member's family is kept).</summary>
        public int? FamilyId { get; set; }

        /// <summary>Gets or sets the member of a family or member request (a live member of the parish), or null for a visitor.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the visitor's first name (required for a visitor; the member's name is copied otherwise).</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the visitor's last name (required for a visitor; the member's name is copied otherwise).</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the e-mail (required for a visitor; the member's e-mail when empty for a family or member request).</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number (required for a visitor; the member's mobile when empty for a family or member request).</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets whom the mass is dedicated to, or null.</summary>
        public string? DedicatedTo { get; set; }

        /// <summary>Gets or sets the intention (required).</summary>
        public string Intention { get; set; } = string.Empty;

        /// <summary>Gets or sets the first choice date (required).</summary>
        public DateTime? FirstChoiceDate { get; set; }

        /// <summary>Gets or sets the second choice date, or null (after the first choice date).</summary>
        public DateTime? SecondChoiceDate { get; set; }

        /// <summary>Gets or sets the additional information, or null.</summary>
        public string? AdditionalInformation { get; set; }
    }

    /// <summary>
    /// Input DTO to add a mass request. Bound from the JSON body of MassRequestController.SaveMassRequest.
    /// </summary>
    public class MassRequestDTO: MassRequestBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a mass request while it is Requested. Bound from the JSON body of MassRequestController.UpdateMassRequest.
    /// </summary>
    public class MassRequestUpdateDTO: MassRequestBaseDTO
    {
        /// <summary>Gets or sets the identifier of the request to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The identifier of a mass request a decision is about.
    /// </summary>
    public class MassRequestDecisionDTO
    {
        /// <summary>Gets or sets the identifier of the request.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to approve a mass request: the request and the amount recorded (no payment transaction, as the legacy). Bound from the JSON body of
    /// MassRequestController.ApproveMassRequest.
    /// </summary>
    public class MassRequestApproveDTO: MassRequestDecisionDTO
    {
        /// <summary>Gets or sets the amount (required, zero or more, two decimals).</summary>
        public decimal? PaymentAmount { get; set; }
    }

    /// <summary>
    /// Input DTO to reject a mass request: the request and the reason. Bound from the JSON body of MassRequestController.RejectMassRequest.
    /// </summary>
    public class MassRequestRejectDTO: MassRequestDecisionDTO
    {
        /// <summary>Gets or sets the reason (required, at most 500 characters).</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query of the mass request list and of the mass request report (feature 75): the paging, the search (a prefix of the requester's first or last name, the
    /// dedicated to or the intention), the sort (requestedAt, firstChoiceDate, requesterName, status, intention) and the filters, each optional. The parish and,
    /// for role 10, the own member are the token's.
    /// </summary>
    public class MassRequestQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status (1 Requested, 2 Approved, 3 Rejected), or null for all.</summary>
        public MassRequestStatus? Status { get; set; }

        /// <summary>Gets or sets the church (the parish or one of its mission parishes), or null for all.</summary>
        public int? ChurchId { get; set; }

        /// <summary>Gets or sets the first request date, or null.</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last request date (not before the first), or null.</summary>
        public DateTime? ToDate { get; set; }
    }

    /// <summary>
    /// Query of the member lookup of the mass request form: the paging and the search (a prefix of the last name, the member code or the family name).
    /// </summary>
    public class MassRequestMemberQueryDTO: PagedQueryDTO
    {
    }
}
