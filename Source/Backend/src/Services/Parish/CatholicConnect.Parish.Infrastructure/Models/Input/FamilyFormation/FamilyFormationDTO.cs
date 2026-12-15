namespace CatholicConnect.Parish.Infrastructure.Models.Input.FamilyFormation
{
    /// <summary>
    /// The status of a family formation request (Parish.FamilyFormationRequest.Status, script 857). The values are stored and never change.
    /// </summary>
    public enum FamilyFormationState: byte
    {
        /// <summary>Waiting for the partner parish (the members are in two parishes and the new family belongs to the requesting one).</summary>
        PendingPartner = 1,

        /// <summary>Waiting for the destination parish, whose approval completes the formation.</summary>
        PendingDestination = 2,

        /// <summary>Rejected by the parish whose turn it was.</summary>
        Rejected = 3,

        /// <summary>Canceled by the requesting parish.</summary>
        Canceled = 4,

        /// <summary>The new family exists and both members are in it.</summary>
        Completed = 5
    }

    /// <summary>
    /// The list of the Family Formations page (ActionId 5 @Box).
    /// </summary>
    public enum FamilyFormationBox: byte
    {
        /// <summary>The requests waiting for the caller's parish.</summary>
        AwaitingMyParish = 1,

        /// <summary>Every request the caller's parish requested, takes part in or receives.</summary>
        All = 2
    }

    /// <summary>
    /// A member of the new family on the request form: the member and the relationship in the new family.
    /// </summary>
    public class FamilyFormationMemberDTO
    {
        /// <summary>Gets or sets the member (of the signed-in user's parish or of the partner parish).</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the member's relationship in the new family.</summary>
        public int RelationshipTypeId { get; set; }
    }

    /// <summary>
    /// The request form of the Family Formations page: the members (one or more, of the signed-in user's parish and at most one other parish), their
    /// relationships in the new family, its head, its parish and its contact details. The requesting parish and the user come from the token.
    /// </summary>
    public class FamilyFormationDTO: IPhysicalAddressDTO
    {
        /// <summary>Gets or sets the members of the new family (1 to FamilyFormationLimits.MaxMembers, each once).</summary>
        public List<FamilyFormationMemberDTO> Members { get; set; } = [];

        /// <summary>Gets or sets the other parish when a member is of it (a live main parish other than the signed-in user's), or null.</summary>
        public int? PartnerParishId { get; set; }

        /// <summary>Gets or sets the Head of Family of the new family (one of the members, an adult).</summary>
        public int HeadMemberId { get; set; }

        /// <summary>Gets or sets the parish the new family belongs to (the signed-in user's parish or the partner parish, F24).</summary>
        public int DestinationParishId { get; set; }

        /// <summary>Gets or sets the new family's name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the new family's home phone.</summary>
        public string HomePhone { get; set; } = string.Empty;

        /// <summary>Gets or sets the new family's e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the street address (required).</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second address line.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city (required).</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code (required).</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country (required).</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the proposed effective date (information only; the formation takes effect on completion).</summary>
        public DateTime? ProposedOn { get; set; }

        /// <summary>Gets or sets the reason or remarks.</summary>
        public string? Remarks { get; set; }
    }

    /// <summary>
    /// The query of the Family Formations grid: the list, the status filter, the paging, search and sort.
    /// </summary>
    public class FamilyFormationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the list (awaiting the caller's parish, or every request involving it).</summary>
        public FamilyFormationBox Box { get; set; } = FamilyFormationBox.AwaitingMyParish;

        /// <summary>Gets or sets the status filter, or null for every status.</summary>
        public FamilyFormationState? Status { get; set; }
    }

    /// <summary>
    /// The query of the pickers of the request form and the approval dialog (the parish's members, the parishes, the parish's households).
    /// </summary>
    public class FamilyFormationPickerQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// The query of the member picker of the other parish on the request form: the parish and the paging, search and sort.
    /// </summary>
    public class FamilyFormationPartnerCandidateQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the other parish (a live main parish other than the signed-in user's).</summary>
        public int ParishId { get; set; }
    }

    /// <summary>
    /// A request named by its identifier (the cancel).
    /// </summary>
    public class FamilyFormationItemDTO
    {
        /// <summary>Gets or sets the request.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// A rejection: the request and the reason.
    /// </summary>
    public class FamilyFormationRejectDTO: FamilyFormationItemDTO
    {
        /// <summary>Gets or sets the reason (required).</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// An approval: the request, an optional note and, for the destination parish, the new family's code (required when the parish uses manual codes) and an
    /// optional household of the parish.
    /// </summary>
    public class FamilyFormationApprovalDTO: FamilyFormationRejectDTO
    {
        /// <summary>Gets or sets the new family's code when the destination parish uses manual codes.</summary>
        public string? NewFamilyCode { get; set; }

        /// <summary>Gets or sets the household of the destination parish the new family joins, or null.</summary>
        public int? HouseholdId { get; set; }
    }
}
