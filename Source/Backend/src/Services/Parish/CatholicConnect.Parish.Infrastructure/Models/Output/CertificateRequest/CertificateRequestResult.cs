namespace CatholicConnect.Parish.Infrastructure.Models.Output.CertificateRequest
{
    /// <summary>
    /// The columns every certificate row shares: the kind, the register entry, the member and the issuing parish.
    /// </summary>
    public class CertificateItemBaseResult
    {
        /// <summary>Gets or sets the kind (1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the name of the kind.</summary>
        public string KindName { get; set; } = string.Empty;

        /// <summary>Gets or sets the register entry.</summary>
        public int EntryId { get; set; }

        /// <summary>Gets or sets the member whose certificate it is.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the member's name (last, first); null when the member row is gone.</summary>
        public string? MemberName { get; set; }

        /// <summary>Gets or sets the parish that holds the entry and issues the certificate.</summary>
        public string IssuingParishName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A register entry the signed-in member may ask a certificate for (Parish.usp_CertificateRequest_Manage ActionId 3).
    /// </summary>
    public class CertificateEntryResult: CertificateItemBaseResult
    {
        /// <summary>Gets or sets the date of the sacrament.</summary>
        public DateTime? SacramentDate { get; set; }

        /// <summary>Gets or sets the register code of the entry.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the entry already has an open (pending or approved) request.</summary>
        public bool HasOpenItem { get; set; }
    }

    /// <summary>
    /// One certificate of a request, as the member's list and the parish's approvals show it (ActionIds 5 and 6).
    /// </summary>
    public class CertificateItemResult: CertificateItemBaseResult
    {
        /// <summary>Gets or sets the certificate (item) identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the request identifier.</summary>
        public int RequestId { get; set; }

        /// <summary>Gets or sets the request reference (CR0001).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets when the request was made (UTC).</summary>
        public DateTime RequestedAt { get; set; }

        /// <summary>Gets or sets the requester's name.</summary>
        public string? RequesterName { get; set; }

        /// <summary>Gets or sets the purpose of the request.</summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>Gets or sets the register code of the entry.</summary>
        public string? EntryCode { get; set; }

        /// <summary>Gets or sets the issuing parish.</summary>
        public int IssuingParishId { get; set; }

        /// <summary>Gets or sets the status (CertificateItemState).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the item was decided (UTC).</summary>
        public DateTime? DecidedAt { get; set; }

        /// <summary>Gets or sets the note of the decision.</summary>
        public string? DecisionNote { get; set; }

        /// <summary>Gets or sets when the certificate was viewed (UTC).</summary>
        public DateTime? ViewedAt { get; set; }

        /// <summary>Gets or sets how many times the certificate was reissued.</summary>
        public int ReissueCount { get; set; }
    }

    /// <summary>
    /// One action of the history of a certificate (ActionId 4).
    /// </summary>
    public class CertificateHistoryResult
    {
        /// <summary>Gets or sets the history row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the action (1 requested, 2 approved, 3 rejected, 4 viewed, 5 reissued, 6 cancelled, 7 view released).</summary>
        public byte Action { get; set; }

        /// <summary>Gets or sets the note of the action.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets who acted.</summary>
        public string? ByName { get; set; }

        /// <summary>Gets or sets when (UTC).</summary>
        public DateTime At { get; set; }
    }

    /// <summary>
    /// The outcome row of a certificate request write (Result, Id).
    /// </summary>
    public class CertificateRequestSaveResult
    {
        /// <summary>Gets or sets the outcome (CertificateRequestSaveStatus).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the request (add) or item identifier.</summary>
        public int? Id { get; set; }
    }

    /// <summary>
    /// The outcome of a view ticket (ActionId 10): the ticket, the kind and the layout code the issuing parish prints with.
    /// </summary>
    public class CertificateTicketResult
    {
        /// <summary>Gets or sets the outcome (CertificateRequestSaveStatus).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the single-use ticket (2 minutes).</summary>
        public Guid? TicketId { get; set; }

        /// <summary>Gets or sets the kind of certificate.</summary>
        public byte? Kind { get; set; }

        /// <summary>Gets or sets the layout code (a built-in template code of the issuing parish).</summary>
        public string? TemplateCode { get; set; }
    }

    /// <summary>
    /// The outcomes of the certificate request procedure.
    /// </summary>
    public enum CertificateRequestSaveStatus
    {
        /// <summary>The certificate is not Returned For Correction (resubmit, script 859).</summary>
        NotReturned = -7,

        /// <summary>A view ticket for an item that is not Approved (pending, rejected, cancelled or already viewed).</summary>
        NotApproved = -6,

        /// <summary>A reissue of an item that is not Viewed.</summary>
        NotViewed = -5,

        /// <summary>A reissue by a user who is not an Admin or Pastor of the issuing parish.</summary>
        NotAllowed = -4,

        /// <summary>The item is not Pending.</summary>
        NotPending = -3,

        /// <summary>An entry already has an open request.</summary>
        AlreadyOpen = -2,

        /// <summary>An entry is not eligible.</summary>
        NotEligible = -1,

        /// <summary>Not found, or not the caller's or not the parish's.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
