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
    /// The request form of the Family Formations page: the two members, their relationships in the new family, its head, its parish and its contact details.
    /// The requesting parish and the user come from the token.
    /// </summary>
    public class FamilyFormationDTO: IPhysicalAddressDTO
    {
        /// <summary>Gets or sets the first member (a member of the signed-in user's parish).</summary>
        public int FirstMemberId { get; set; }

        /// <summary>Gets or sets the second member (of the same parish, or of another parish found by the partner lookup).</summary>
        public int SecondMemberId { get; set; }

        /// <summary>Gets or sets the second member's reference when that member is of another parish (it must match the member).</summary>
        public string? SecondMemberCode { get; set; }

        /// <summary>Gets or sets the second member's date of birth when that member is of another parish (it must match the member).</summary>
        public DateTime? SecondMemberDateOfBirth { get; set; }

        /// <summary>Gets or sets the first member's relationship in the new family.</summary>
        public int FirstRelationshipTypeId { get; set; }

        /// <summary>Gets or sets the second member's relationship in the new family.</summary>
        public int SecondRelationshipTypeId { get; set; }

        /// <summary>Gets or sets the Head of Family of the new family (one of the two members).</summary>
        public int HeadMemberId { get; set; }

        /// <summary>Gets or sets the parish the new family belongs to (the parish of one of the two members, F24).</summary>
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
    /// The partner lookup: a member of another parish is found only by the parish, the Member Reference and the date of birth together.
    /// </summary>
    public class FamilyFormationPartnerQueryDTO
    {
        /// <summary>Gets or sets the partner's parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the partner's Member Reference.</summary>
        public string MemberCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the partner's date of birth.</summary>
        public DateTime DateOfBirth { get; set; }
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
