namespace CatholicConnect.Parish.Infrastructure.Models.Input.ParishProfile
{
    /// <summary>
    /// The place fields a parish and a mission parish share: the name, the patron, the dates, the address and the contact details. The narrowest base of
    /// the parish profile and mission parish input DTOs. The parish, the diocese and the audit columns are never part of a request.
    /// </summary>
    public class ParishPlaceBaseDTO
    {
        /// <summary>
        /// Gets or sets the name (required, at most 250 characters).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron (required, at most 250 characters).
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start date (required, not in the future).
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date (required, not in the future, not before the start date).
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the first address line (required).
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second address line.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city (required).
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id); required when the country has states.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code (required; the United States format for that country).
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id, required).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the mobile number (required, at least 10 digits).
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the landline (at least 10 digits when given).
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address (required, unique among parishes).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the website (an http or https address when given).
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the history.
        /// </summary>
        public string? History { get; set; }

        /// <summary>
        /// Gets or sets the notes.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO of the parish profile edit form: the place fields plus the vicariate, the parish priest and clergy, the landmark and the logo. The code and the
    /// diocese are never part of the request. Bound from the multipart form of ParishProfileController.UpdateParish (the lists as repeated fields).
    /// </summary>
    public class ParishProfileUpdateDTO: ParishPlaceBaseDTO
    {
        /// <summary>
        /// Gets or sets the vicariate (dbo.Vicariate.Id of the diocese), or null for none.
        /// </summary>
        public int? VicariateId { get; set; }

        /// <summary>
        /// Gets or sets the parish priest (dbo.Parish.PastorId: a Pastor-role user of the diocese who serves no other parish), or null for none.
        /// </summary>
        public int? PastorId { get; set; }

        /// <summary>
        /// Gets or sets the pastors who are not the parish priest (dbo.ParishClergy role 6: Pastor-role users of the diocese who serve no other parish).
        /// </summary>
        public List<int> PastorIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the associate pastors (users of the diocese).
        /// </summary>
        public List<int> AssociatePastorIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the assistant pastors (users of the diocese).
        /// </summary>
        public List<int> AssistantPastorIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the landmark.
        /// </summary>
        public string? Landmark { get; set; }

        /// <summary>
        /// Gets or sets the new logo (PNG or JPEG, at most 1 MB), or null to keep the current one.
        /// </summary>
        public IFormFile? Logo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current logo is removed (ignored when a new logo is uploaded).
        /// </summary>
        public bool RemoveLogo { get; set; }
    }
}
