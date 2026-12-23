namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Diocese
{
    /// <summary>
    /// Input DTO of the diocese details form: the editable columns of the signed-in user's diocese.
    /// Bound from the request body of DioceseController.UpdateDiocese and checked by DioceseDTOValidator. The diocese is never part of
    /// the body (it is the user's own diocese, from the token), and the code is not editable on this screen.
    /// </summary>
    public class DioceseDTO
    {
        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the motto.
        /// </summary>
        public string? Motto { get; set; }

        /// <summary>
        /// Gets or sets the bishop (dbo.UserDetails.Id), or null.
        /// </summary>
        public int? BishopId { get; set; }

        /// <summary>
        /// Gets or sets the bishop's secretary (dbo.UserDetails.Id), or null.
        /// </summary>
        public int? BishopSecretaryId { get; set; }

        /// <summary>
        /// Gets or sets the vicar general (dbo.UserDetails.Id), or null.
        /// </summary>
        public int? VicarGeneralId { get; set; }

        /// <summary>
        /// Gets or sets the administrator (dbo.UserDetails.Id), or null.
        /// </summary>
        public int? AdministratorId { get; set; }

        /// <summary>
        /// Gets or sets the date the new bishop joined (a date), used only when the bishop changed; null means today.
        /// </summary>
        public DateTime? BishopJoinedOn { get; set; }

        /// <summary>
        /// Gets or sets the date the new bishop's secretary joined (a date), used only when the secretary changed; null means today.
        /// </summary>
        public DateTime? BishopSecretaryJoinedOn { get; set; }

        /// <summary>
        /// Gets or sets the date the new vicar general joined (a date), used only when the vicar general changed; null means today.
        /// </summary>
        public DateTime? VicarGeneralJoinedOn { get; set; }

        /// <summary>
        /// Gets or sets the date the new administrator joined (a date), used only when the administrator changed; null means today.
        /// </summary>
        public DateTime? AdministratorJoinedOn { get; set; }

        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets address line 1.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets address line 2.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id).
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country calling code of the landline number ("+1", "+91"); null for a number without one.
        /// </summary>
        public string? LandlineCountryCode { get; set; }

        /// <summary>
        /// Gets or sets the landline number, typed with or without formatting characters; the service stores its national digits.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the fax number.
        /// </summary>
        public string? Fax { get; set; }

        /// <summary>
        /// Gets or sets the website address.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the history text.
        /// </summary>
        public string? History { get; set; }

        /// <summary>
        /// Gets or sets the notes.
        /// </summary>
        public string? Notes { get; set; }
    }
}
