namespace CatholicConnect.Parish.Infrastructure.Models.Input.SacramentRequest
{
    /// <summary>
    /// The register a request is about; the values are the legacy SacramentType of Parish.SacramentRequest.Kind.
    /// </summary>
    public enum SacramentRequestKind: byte
    {
        /// <summary>The baptism register.</summary>
        Baptism = 1,

        /// <summary>The holy eucharist register.</summary>
        Eucharist = 2,

        /// <summary>The confirmation register.</summary>
        Confirmation = 3,

        /// <summary>The matrimony register.</summary>
        Matrimony = 4,

        /// <summary>The bereavement and funerals register.</summary>
        Funeral = 5
    }

    /// <summary>
    /// What a request asks for (Parish.SacramentRequest.RequestFor).
    /// </summary>
    public enum SacramentRequestFor: byte
    {
        /// <summary>A certificate of the entry.</summary>
        Certificate = 1,

        /// <summary>A correction of the entry.</summary>
        Correction = 2
    }

    /// <summary>
    /// The state of a request (Parish.SacramentRequest.Status).
    /// </summary>
    public enum SacramentRequestState: byte
    {
        /// <summary>Waiting for a decision.</summary>
        Requested = 1,

        /// <summary>Approved.</summary>
        Approved = 2,

        /// <summary>Rejected.</summary>
        Rejected = 3
    }

    /// <summary>
    /// Input DTO of a request about one register entry (the register is the action's). Bound from the JSON body of the SacramentRequestController.Request{Register}Entry
    /// actions.
    /// </summary>
    public class SacramentRequestDTO
    {
        /// <summary>Gets or sets the identifier of the register entry.</summary>
        public int EntryId { get; set; }

        /// <summary>Gets or sets what is asked for (1 certificate, 2 correction).</summary>
        public byte RequestFor { get; set; }

        /// <summary>Gets or sets the reason of the request.</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the approval of a request: the request and an optional note to the requester. Bound from the JSON body of
    /// SacramentRequestController.ApproveSacramentRequest.
    /// </summary>
    public class SacramentRequestDecisionDTO
    {
        /// <summary>Gets or sets the identifier of the request.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the note sent to the requester, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Input DTO of the rejection of a request: the request and the reason, which is required. Bound from the JSON body of
    /// SacramentRequestController.RejectSacramentRequest.
    /// </summary>
    public class SacramentRequestRejectDTO: SacramentRequestDecisionDTO
    {
    }

    /// <summary>
    /// Query of the register requests of the parish: the paging, the search (prefix of the entry code or of the requester's name) and the optional register and
    /// status. Bound from the query string of SacramentRequestController.GetSacramentRequests.
    /// </summary>
    public class SacramentRequestQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the register (1 to 5), or null for every register.</summary>
        public byte? Kind { get; set; }

        /// <summary>Gets or sets the status (1 requested, 2 approved, 3 rejected), or null for every status.</summary>
        public byte? Status { get; set; }
    }
}
