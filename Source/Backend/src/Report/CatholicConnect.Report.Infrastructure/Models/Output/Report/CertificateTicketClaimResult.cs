namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The outcome of a ticket claim (Parish.usp_CertificateRequest_Manage ActionId 11): 1 with the certificate to print, or 0 when the ticket is unknown,
    /// expired, used, of another user, or its certificate is no longer approved.
    /// </summary>
    public class CertificateTicketClaimResult
    {
        /// <summary>Gets or sets the outcome (1 claimed, 0 refused).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets whether this call made the claim (true) or refilled a viewer the same ticket already opened (false); only a first claim may be released.</summary>
        public bool IsFirstClaim { get; set; }

        /// <summary>Gets or sets the kind of certificate (1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony).</summary>
        public byte? Kind { get; set; }

        /// <summary>Gets or sets the register entry.</summary>
        public int? EntryId { get; set; }

        /// <summary>Gets or sets the parish whose register holds the entry (its header prints on the certificate).</summary>
        public int? IssuingParishId { get; set; }
    }
}
