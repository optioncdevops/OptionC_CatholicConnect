namespace CatholicConnect.Parish.Infrastructure.Models.Output.FamilyFormation
{
    /// <summary>
    /// The columns every family formation request row shares: the reference, the new family and its parish, the status, the dates, the people who asked and
    /// decided, and what the caller's parish may do.
    /// </summary>
    public class FamilyFormationBaseResult
    {
        /// <summary>Gets or sets the request identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the formation reference (FF0001).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the new family's name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the new family's reference once completed.</summary>
        public string? NewFamilyCode { get; set; }

        /// <summary>Gets or sets the new family once completed.</summary>
        public int? NewFamilyId { get; set; }

        /// <summary>Gets or sets the parish the new family belongs to.</summary>
        public string DestinationParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese of that parish.</summary>
        public string DestinationDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the status (FamilyFormationState).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the request was made (UTC).</summary>
        public DateTime RequestedAt { get; set; }

        /// <summary>Gets or sets the effective date (the completion date).</summary>
        public DateTime? EffectiveOn { get; set; }

        /// <summary>Gets or sets who asked.</summary>
        public string? RequestedByName { get; set; }

        /// <summary>Gets or sets who approved or rejected for the partner parish.</summary>
        public string? PartnerDecidedByName { get; set; }

        /// <summary>Gets or sets who approved or rejected for the destination parish.</summary>
        public string? DestinationDecidedByName { get; set; }

        /// <summary>Gets or sets whether the caller's parish must approve or reject now.</summary>
        public bool IsMyTurn { get; set; }

        /// <summary>Gets or sets whether the caller's parish may cancel (it requested and the request is pending).</summary>
        public bool CanCancel { get; set; }
    }

    /// <summary>
    /// One row of the Family Formations grid and of a family's formations (Parish.usp_FamilyFormation_Manage ActionIds 5 and 11): the request, both members
    /// with their previous families and parishes, the new family and parish, the approvals and what the caller's parish may do.
    /// </summary>
    public class FamilyFormationListResult: FamilyFormationBaseResult
    {
        /// <summary>Gets or sets the first member.</summary>
        public string FirstMemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first member's previous family.</summary>
        public string FirstPreviousFamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first member's previous parish.</summary>
        public string FirstPreviousParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the second member.</summary>
        public string SecondMemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the second member's previous family.</summary>
        public string SecondPreviousFamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the second member's previous parish.</summary>
        public string SecondPreviousParishName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The request of the details dialog (ActionId 4, result set 1).
    /// </summary>
    public class FamilyFormationResult: FamilyFormationBaseResult
    {
        /// <summary>Gets or sets the requesting parish.</summary>
        public int RequestingParishId { get; set; }

        /// <summary>Gets or sets the name of the requesting parish.</summary>
        public string RequestingParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the partner parish (the second member's).</summary>
        public int PartnerParishId { get; set; }

        /// <summary>Gets or sets the name of the partner parish.</summary>
        public string PartnerParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination parish.</summary>
        public int DestinationParishId { get; set; }

        /// <summary>Gets or sets the new family's home phone.</summary>
        public string HomePhone { get; set; } = string.Empty;

        /// <summary>Gets or sets the new family's e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the street address.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second address line.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the name of the state.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the name of the country.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the Head of Family of the new family.</summary>
        public int HeadMemberId { get; set; }

        /// <summary>Gets or sets the proposed effective date.</summary>
        public DateTime? ProposedOn { get; set; }

        /// <summary>Gets or sets the reason or remarks.</summary>
        public string? Remarks { get; set; }

        /// <summary>Gets or sets when the partner parish decided (UTC).</summary>
        public DateTime? PartnerDecidedAt { get; set; }

        /// <summary>Gets or sets the note of the partner parish.</summary>
        public string? PartnerNote { get; set; }

        /// <summary>Gets or sets when the destination parish decided (UTC).</summary>
        public DateTime? DestinationDecidedAt { get; set; }

        /// <summary>Gets or sets the note of the destination parish.</summary>
        public string? DestinationNote { get; set; }

        /// <summary>Gets or sets whether the approval must carry the new family's code (the destination uses manual codes and it is its turn).</summary>
        public bool NeedsFamilyCode { get; set; }
    }

    /// <summary>
    /// One member of a request, the XRef (ActionId 4, result set 2).
    /// </summary>
    public class FamilyFormationMemberResult
    {
        /// <summary>Gets or sets the order (1 the first member, 2 the second).</summary>
        public byte Seq { get; set; }

        /// <summary>Gets or sets the member identifier.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the Member Reference.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's name.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the previous family.</summary>
        public int PreviousFamilyId { get; set; }

        /// <summary>Gets or sets the previous family's reference.</summary>
        public string PreviousFamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the previous family's name.</summary>
        public string PreviousFamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the previous parish.</summary>
        public int PreviousParishId { get; set; }

        /// <summary>Gets or sets the previous parish's name.</summary>
        public string PreviousParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship in the new family.</summary>
        public int RelationshipTypeId { get; set; }

        /// <summary>Gets or sets the name of the relationship.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the member heads the previous family now (completion is refused until it is changed, F25).</summary>
        public bool IsHeadOfPreviousFamily { get; set; }
    }

    /// <summary>
    /// One action of the history of a request (ActionId 4, result set 3).
    /// </summary>
    public class FamilyFormationActionResult
    {
        /// <summary>Gets or sets the history row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the action (1 requested, 2 approved by the partner parish, 3 rejected, 4 canceled, 5 completed).</summary>
        public byte Action { get; set; }

        /// <summary>Gets or sets the note.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets who acted.</summary>
        public string? ByName { get; set; }

        /// <summary>Gets or sets when (UTC).</summary>
        public DateTime At { get; set; }
    }

    /// <summary>
    /// The details of a request: the request, its two members and its history.
    /// </summary>
    public class FamilyFormationDetailResult
    {
        /// <summary>Gets or sets the request.</summary>
        public FamilyFormationResult Request { get; set; } = new();

        /// <summary>Gets or sets the two members.</summary>
        public List<FamilyFormationMemberResult> Members { get; set; } = [];

        /// <summary>Gets or sets the history, latest first.</summary>
        public List<FamilyFormationActionResult> History { get; set; } = [];
    }

    /// <summary>
    /// A member of the signed-in user's parish who may take part in a formation (ActionId 3): the member, the current family and relationship, and whether the
    /// member heads that family.
    /// </summary>
    public class FamilyFormationCandidateResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the Member Reference.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's name.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth (staff of the member's own parish).</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the current family.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the current family's reference.</summary>
        public string FamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the current family's name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the current relationship.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the member heads the current family.</summary>
        public bool IsHead { get; set; }
    }

    /// <summary>
    /// The member of another parish the partner lookup found (ActionId 8): only what confirms the person (security review of step F).
    /// </summary>
    public class FamilyFormationPartnerResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member's name.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the parish's name.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish's diocese.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A parish of the partner picker (ActionId 9).
    /// </summary>
    public class FamilyFormationParishResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese name.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }
    }

    /// <summary>
    /// An active household of the signed-in user's parish (ActionId 10).
    /// </summary>
    public class FamilyFormationHouseholdResult
    {
        /// <summary>Gets or sets the household identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the household reference.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the household name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A relationship a member may have in the new family (ActionId 12, result set 1).
    /// </summary>
    public class FamilyFormationRelationshipResult
    {
        /// <summary>Gets or sets the relationship type identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the relationship name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets whether a member with this relationship may be the Head of Family (F2).</summary>
        public bool IsHeadEligible { get; set; }
    }

    /// <summary>
    /// The lists of the request form (ActionId 12): the relationships, the countries and states of the address, and the parish's country and state.
    /// </summary>
    public class FamilyFormationOptionsResult
    {
        /// <summary>Gets or sets the active relationship types.</summary>
        public List<FamilyFormationRelationshipResult> Relationships { get; set; } = [];

        /// <summary>Gets or sets the active countries.</summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states.</summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the parish's country and state (the defaults of the address).</summary>
        public HouseholdSettingResult Setting { get; set; } = new();
    }

    /// <summary>
    /// The outcome of a write (Result and the request identifier).
    /// </summary>
    public class FamilyFormationSaveResult
    {
        /// <summary>Gets or sets the result code (FamilyFormationSaveStatus).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the request identifier.</summary>
        public int? Id { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_FamilyFormation_Manage writes (script 857).
    /// </summary>
    public enum FamilyFormationSaveStatus
    {
        /// <summary>The family code exists at the destination.</summary>
        FamilyCodeExists = -99,

        /// <summary>The destination uses manual codes and none was given.</summary>
        FamilyCodeRequired = -98,

        /// <summary>A member code exists at the destination.</summary>
        MemberCodeExists = -13,

        /// <summary>A moving member's sign-in holds a staff role.</summary>
        StaffAccountLinked = -10,

        /// <summary>An active formation or transfer request.</summary>
        AlreadyActive = -9,

        /// <summary>The destination or the household is not valid.</summary>
        DestinationInvalid = -8,

        /// <summary>A relationship or the head is not valid.</summary>
        RelationshipInvalid = -7,

        /// <summary>A leaving Head of Family whose old family keeps other live members (F25).</summary>
        HeadMustChange = -6,

        /// <summary>The request is not in the state the action needs.</summary>
        NotInState = -5,

        /// <summary>Not allowed (a Member).</summary>
        NotAllowed = -4,

        /// <summary>The two members are of the same family (F15).</summary>
        SameFamily = -3,

        /// <summary>The same member twice.</summary>
        SameMember = -2,

        /// <summary>A member is not valid, or changed since the request.</summary>
        MemberInvalid = -1,

        /// <summary>Not found, or not the caller's turn.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
