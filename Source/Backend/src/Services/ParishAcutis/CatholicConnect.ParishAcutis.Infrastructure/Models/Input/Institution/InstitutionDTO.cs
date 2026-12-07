namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Institution
{
    /// <summary>
    /// Query of the platform admin's read-only institution list across every diocese (Institutions phase IN4): paging, search (prefix of the name or of the code),
    /// sort (name by default; diocese, name, code, type, owner, parish, establishedOn, status) and the optional diocese, owner kind, type and status filters.
    /// Bound from the query string of InstitutionController.GetInstitutions.
    /// </summary>
    public class InstitutionQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the diocese filter, or null for every diocese.
        /// </summary>
        public int? DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the owner kind filter (1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic), or null for all.
        /// </summary>
        public byte? SponsorKind { get; set; }

        /// <summary>
        /// Gets or sets the institution type filter (dbo.InstitutionType.Id), or null for all.
        /// </summary>
        public int? InstitutionTypeId { get; set; }

        /// <summary>
        /// Gets or sets the status filter: true active, false closed, or null for both.
        /// </summary>
        public bool? IsActive { get; set; }
    }
}
