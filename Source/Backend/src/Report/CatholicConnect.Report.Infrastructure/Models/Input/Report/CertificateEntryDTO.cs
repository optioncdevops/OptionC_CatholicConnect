namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The register entry a certificate prints, and the parish and role it is read for: the signed-in user's parish and role for a certificate page of the
    /// Parish portal, or the issuing parish and no role for a certificate a member views once through a claimed ticket (phase 16 step C, F9).
    /// </summary>
    public class CertificateEntryDTO
    {
        /// <summary>
        /// Gets or sets the register entry.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the parish whose register holds the entry and whose header the certificate prints.
        /// </summary>
        public int ParishId { get; set; }

        /// <summary>
        /// Gets or sets the role the procedure scopes the entry for (a parishioner sees only the own family's); null for a ticket view, which the claimed ticket
        /// already authorised for this one entry.
        /// </summary>
        public int? RoleId { get; set; }
    }
}
