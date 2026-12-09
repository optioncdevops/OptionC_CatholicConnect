namespace CatholicConnect.Institution.Infrastructure.Models.Input.Institution
{
    /// <summary>
    /// The multipart body of InstitutionController.UpdateInstitutionProfile: the fields the institution keeps itself (decision IN22) and the logo. The owner fields (name, code,
    /// type, owner, diocese, parishes, dates, active) are not here: the portal can never change them. The institution comes from the token. Checked by InstitutionDTOValidator.
    /// </summary>
    public class InstitutionDTO
    {
        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state (dbo.State.Id) of the country, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country (dbo.Country.Id), or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the phone number, or null.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the e-mail address of the institution, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the website (an http or https address), or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the motto, or null.</summary>
        public string? Motto { get; set; }

        /// <summary>Gets or sets the vision statement (plain text), or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission statement (plain text), or null.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets a new logo (PNG or JPEG, at most 1 MB), or null to keep or remove the present one; its client name is never used as a path.</summary>
        public IFormFile? Logo { get; set; }

        /// <summary>Gets or sets a value indicating whether the present logo is removed (ignored when a new logo is sent).</summary>
        public bool RemoveLogo { get; set; }
    }
}
