namespace CatholicConnect.Parish.Infrastructure.Models.Output.FamilyTransfer
{
    /// <summary>
    /// The columns every transfer request row shares: the reference, the parishes and dioceses, the reason, the dates and the status.
    /// </summary>
    public class FamilyTransferBaseResult
    {
        /// <summary>Gets or sets the request identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the transfer reference (FT0001).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the source parish.</summary>
        public string FromParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the source diocese.</summary>
        public string FromDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination parish.</summary>
        public string ToParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination diocese.</summary>
        public string ToDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the reason.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the proposed transfer date.</summary>
        public DateTime? ProposedOn { get; set; }

        /// <summary>Gets or sets the status (FamilyTransferState).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the request was made (UTC).</summary>
        public DateTime RequestedAt { get; set; }

        /// <summary>Gets or sets the effective transfer date (the acceptance date).</summary>
        public DateTime? EffectiveOn { get; set; }
    }

    /// <summary>
    /// A request of the member's own family (Parish.usp_FamilyTransferRequest_Manage ActionId 6).
    /// </summary>
    public class MyFamilyTransferResult: FamilyTransferBaseResult
    {
        /// <summary>Gets or sets the note of the source parish.</summary>
        public string? SourceNote { get; set; }

        /// <summary>Gets or sets the note of the destination parish.</summary>
        public string? DestinationNote { get; set; }

        /// <summary>Gets or sets whether the caller made the request.</summary>
        public bool IsRequester { get; set; }
    }

    /// <summary>
    /// One row of the staff list (ActionId 5).
    /// </summary>
    public class FamilyTransferListResult: FamilyTransferBaseResult
    {
        /// <summary>Gets or sets the family.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family reference.</summary>
        public string FamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the Head of Family.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets who asked.</summary>
        public string? RequestedByName { get; set; }
    }

    /// <summary>
    /// The request of the details page (ActionId 4, result set 1).
    /// </summary>
    public class FamilyTransferResult: FamilyTransferListResult
    {
        /// <summary>Gets or sets the source parish identifier.</summary>
        public int FromParishId { get; set; }

        /// <summary>Gets or sets the destination parish identifier.</summary>
        public int ToParishId { get; set; }

        /// <summary>Gets or sets the remarks.</summary>
        public string? Remarks { get; set; }

        /// <summary>Gets or sets when the source parish decided (UTC).</summary>
        public DateTime? SourceDecidedAt { get; set; }

        /// <summary>Gets or sets who decided for the source parish.</summary>
        public string? SourceDecidedByName { get; set; }

        /// <summary>Gets or sets the note of the source parish.</summary>
        public string? SourceNote { get; set; }

        /// <summary>Gets or sets when the destination parish decided (UTC).</summary>
        public DateTime? DestinationDecidedAt { get; set; }

        /// <summary>Gets or sets who decided for the destination parish.</summary>
        public string? DestinationDecidedByName { get; set; }

        /// <summary>Gets or sets the note of the destination parish.</summary>
        public string? DestinationNote { get; set; }

        /// <summary>Gets or sets whether the caller made the request.</summary>
        public bool IsRequester { get; set; }
    }

    /// <summary>
    /// A member of the family the request moves (ActionId 4, result set 2).
    /// </summary>
    public class FamilyTransferMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member reference.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name (last, first).</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the member is the Head of Family.</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets whether the member is archived.</summary>
        public bool IsArchived { get; set; }
    }

    /// <summary>
    /// One action of the history of a request (ActionId 4, result set 3).
    /// </summary>
    public class FamilyTransferActionResult
    {
        /// <summary>Gets or sets the history row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the action (1 requested, 2 resubmitted, 3 approved by the source, 4 returned, 5 rejected, 6 canceled, 7 accepted).</summary>
        public byte Action { get; set; }

        /// <summary>Gets or sets the note.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets who acted.</summary>
        public string? ByName { get; set; }

        /// <summary>Gets or sets when (UTC).</summary>
        public DateTime At { get; set; }
    }

    /// <summary>
    /// The details page: the request, the members it moves and its history.
    /// </summary>
    public class FamilyTransferDetailResult
    {
        /// <summary>Gets or sets the request.</summary>
        public FamilyTransferResult Request { get; set; } = new();

        /// <summary>Gets or sets the members of the family.</summary>
        public List<FamilyTransferMemberResult> Members { get; set; } = [];

        /// <summary>Gets or sets the actions, latest first.</summary>
        public List<FamilyTransferActionResult> History { get; set; } = [];
    }

    /// <summary>
    /// A destination parish of the picker (ActionId 11).
    /// </summary>
    public class FamilyTransferDestinationResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }
    }

    /// <summary>
    /// One movement of the Transfer History of a family (ActionId 12): a request (Id positive) or a direct transfer made before script 855 (Id negative).
    /// </summary>
    public class FamilyTransferRecordResult
    {
        /// <summary>Gets or sets the row identifier (the request id, or the negative log id of a direct transfer).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the transfer reference (none for a direct transfer).</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the previous diocese.</summary>
        public string FromDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the previous parish.</summary>
        public string FromParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination diocese.</summary>
        public string ToDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination parish.</summary>
        public string ToParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the transfer date.</summary>
        public DateTime? TransferDate { get; set; }

        /// <summary>Gets or sets the reason.</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets who initiated it.</summary>
        public string? InitiatedByName { get; set; }

        /// <summary>Gets or sets who approved it for the source parish.</summary>
        public string? ApprovedByName { get; set; }

        /// <summary>Gets or sets who accepted it for the destination parish.</summary>
        public string? AcceptedByName { get; set; }

        /// <summary>Gets or sets the status.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of a transfer request write (Result, Id).
    /// </summary>
    public class FamilyTransferSaveResult
    {
        /// <summary>Gets or sets the outcome (FamilyTransferSaveStatus).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the request identifier.</summary>
        public int? Id { get; set; }
    }

    /// <summary>
    /// The outcomes of the family transfer request procedure.
    /// </summary>
    public enum FamilyTransferSaveStatus
    {
        /// <summary>The family code exists at the destination (F6).</summary>
        FamilyCodeExists = -99,

        /// <summary>A member code exists at the destination (F6).</summary>
        MemberCodeExists = -13,

        /// <summary>A moving member's sign-in holds a staff role (script 858).</summary>
        StaffAccountLinked = -6,

        /// <summary>The request is not in the state the action needs.</summary>
        NotInState = -5,

        /// <summary>Not allowed: a Member who is not the Head of Family, or a Member deciding.</summary>
        NotAllowed = -4,

        /// <summary>The family already has an active request.</summary>
        AlreadyActive = -3,

        /// <summary>The destination is the family's parish.</summary>
        SameParish = -2,

        /// <summary>The destination is not a live main parish.</summary>
        DestinationInvalid = -1,

        /// <summary>Not found, or not the caller's or not the parish's.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
