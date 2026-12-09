namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.InstitutionCompliance
{
    /// <summary>
    /// The query of the Safe Environment Compliance report (Institutions phase IN5): the shared paging, search (a prefix of the name or the code) and sort, and the filters. The
    /// scope comes from the token, never from the query. Checked by InstitutionComplianceQueryDTOValidator.
    /// </summary>
    public class InstitutionComplianceQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the owner kind filter (1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic), or null.</summary>
        public byte? SponsorKind { get; set; }

        /// <summary>Gets or sets the institution type filter, or null.</summary>
        public int? InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the compliance filter (1 every person compliant, 2 some due soon, 3 some expired or not cleared), or null.</summary>
        public byte? ComplianceStatus { get; set; }
    }
}
