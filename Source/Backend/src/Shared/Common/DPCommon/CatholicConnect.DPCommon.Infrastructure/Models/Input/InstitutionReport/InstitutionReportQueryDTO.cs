namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.InstitutionReport
{
    /// <summary>
    /// The query of the Institutions report (Institutions phase IN4, dbo.usp_InstitutionReport_Get action 1): the paging, search (a prefix of the name or the code) and sort, and the
    /// filters. The caller's scope is never part of the query: it comes from the token.
    /// </summary>
    public class InstitutionReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the owner kind (1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic); null for all.</summary>
        public byte? SponsorKind { get; set; }

        /// <summary>Gets or sets the institution type; null for all.</summary>
        public int? InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the parish the institution is located in; null for all.</summary>
        public int? LocatedInParishId { get; set; }

        /// <summary>Gets or sets the status: true active, false closed; null for both.</summary>
        public bool? IsActive { get; set; }

        /// <summary>Gets or sets the Parish portal relation (1 owned, 2 located in, 3 supported); null for all. The other portals ignore it.</summary>
        public byte? ParishRelation { get; set; }
    }
}
