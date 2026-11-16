namespace CatholicConnect.Parish.Infrastructure.Models.Input.Institution
{
    /// <summary>
    /// The columns every institution save sends (add and update): the code, name, managed-by flag, dates, motto, vision, mission, the address and contact
    /// details and the notes. The parish and the audit columns come from the token. Bound from the JSON body of InstitutionController.SaveInstitution.
    /// </summary>
    public class InstitutionDTO
    {
        /// <summary>Gets or sets the institution code (required, unique among the live institutions of the parish).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name (required).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the parish manages the institution (legacy "Is Managed by Parish").</summary>
        public bool IsManagedByParish { get; set; } = true;

        /// <summary>Gets or sets the start date (legacy "Start Date", required, not in the future).</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets the establishment date (required, not before the start date, not in the future).</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the motto, or null.</summary>
        public string? Motto { get; set; }

        /// <summary>Gets or sets the vision, or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission, or null.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets address line 1 (required).</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets address line 2.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city (required).</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state (required when the country has states).</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code (required).</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country (required).</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the mobile number (required, at least 10 digits).</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the landline (at least 10 digits when given).</summary>
        public string? Landline { get; set; }

        /// <summary>Gets or sets the e-mail address (required, unique among the live institutions of the parish).</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the website (http or https), or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the notes (legacy "Additional Notes"), or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO to update an institution: the same columns plus the identifier. Bound from the JSON body of InstitutionController.UpdateInstitution.
    /// </summary>
    public class InstitutionUpdateDTO: InstitutionDTO
    {
        /// <summary>Gets or sets the identifier of the institution to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the institution list: the shared paging, search (prefix of the name or the code) and sort (code, name, managedBy, establishedOn, city). Bound
    /// from the query string of InstitutionController.GetInstitutions.
    /// </summary>
    public class InstitutionQueryDTO: PagedQueryDTO
    {
    }
}
