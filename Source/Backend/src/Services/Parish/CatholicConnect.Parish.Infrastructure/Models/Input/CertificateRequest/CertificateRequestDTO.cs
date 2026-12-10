namespace CatholicConnect.Parish.Infrastructure.Models.Input.CertificateRequest
{
    /// <summary>
    /// The certificates a member may ask for (Parish.CertificateRequestItem.Kind = Parish.CertificateTemplate.SacramentType).
    /// </summary>
    public enum CertificateKind: byte
    {
        /// <summary>Baptism (Parish.Baptism).</summary>
        Baptism = 1,

        /// <summary>First Holy Communion (Parish.Eucharist).</summary>
        FirstHolyCommunion = 2,

        /// <summary>Confirmation (Parish.Confirmation).</summary>
        Confirmation = 3,

        /// <summary>Matrimony (Parish.Matrimony).</summary>
        Matrimony = 4
    }

    /// <summary>
    /// The status of one certificate of a request (Parish.CertificateRequestItem.Status).
    /// </summary>
    public enum CertificateItemState: byte
    {
        /// <summary>Waiting for the issuing parish.</summary>
        Pending = 1,

        /// <summary>Approved; the requester may view it once.</summary>
        Approved = 2,

        /// <summary>Rejected by the issuing parish.</summary>
        Rejected = 3,

        /// <summary>Viewed (already downloaded); only a reissue makes it viewable again.</summary>
        Viewed = 4,

        /// <summary>Cancelled by the requester while pending.</summary>
        Cancelled = 5,

        /// <summary>Returned by the issuing parish for correction; the requester corrects the request and resubmits it (script 859).</summary>
        ReturnedForCorrection = 6
    }

    /// <summary>
    /// One certificate of a new request: the kind and the register entry.
    /// </summary>
    public class CertificateRequestItemDTO
    {
        /// <summary>
        /// Gets or sets the kind of certificate.
        /// </summary>
        public CertificateKind Kind { get; set; }

        /// <summary>
        /// Gets or sets the register entry (Parish.Baptism, Parish.Eucharist, Parish.Confirmation or Parish.Matrimony Id).
        /// </summary>
        public int EntryId { get; set; }
    }

    /// <summary>
    /// A new certificate request of the signed-in member: the purpose, the remarks and the certificates. The requester and the parish come from the token.
    /// </summary>
    public class CertificateRequestDTO
    {
        /// <summary>
        /// Gets or sets the purpose of the request (required).
        /// </summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the remarks (optional).
        /// </summary>
        public string? Remarks { get; set; }

        /// <summary>
        /// Gets or sets the certificates asked for (at least one, each entry once).
        /// </summary>
        public List<CertificateRequestItemDTO> Items { get; set; } = [];
    }

    /// <summary>
    /// Query of the certificate lists (the member's requests and the parish approvals): the shared paging, search and sort, and an optional status filter.
    /// </summary>
    public class CertificateRequestQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the status filter; null lists every status.
        /// </summary>
        public CertificateItemState? Status { get; set; }
    }

    /// <summary>
    /// One certificate of a request: cancel, view ticket, history.
    /// </summary>
    public class CertificateItemDTO
    {
        /// <summary>
        /// Gets or sets the certificate (Parish.CertificateRequestItem.Id).
        /// </summary>
        public int ItemId { get; set; }
    }

    /// <summary>
    /// The approval of a certificate, with an optional note for the requester.
    /// </summary>
    public class CertificateItemDecisionDTO: CertificateItemDTO
    {
        /// <summary>
        /// Gets or sets the note (optional for an approval).
        /// </summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The rejection or the reissue of a certificate: the reason is required.
    /// </summary>
    public class CertificateItemReasonDTO: CertificateItemDecisionDTO
    {
    }

    /// <summary>
    /// The resubmit of a certificate returned for correction: the certificate and the corrected purpose and remarks of its request.
    /// </summary>
    public class CertificateResubmitDTO: CertificateItemDTO
    {
        /// <summary>
        /// Gets or sets the corrected purpose of the request (required).
        /// </summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the corrected remarks of the request.
        /// </summary>
        public string? Remarks { get; set; }
    }
}
