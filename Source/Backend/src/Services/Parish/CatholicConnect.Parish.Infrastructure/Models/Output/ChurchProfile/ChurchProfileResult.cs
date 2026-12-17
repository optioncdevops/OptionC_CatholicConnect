namespace CatholicConnect.Parish.Infrastructure.Models.Output.ChurchProfile
{
    /// <summary>
    /// The diocese of the signed-in user's parish as the Diocese page shows it (Parish.usp_ChurchProfile_Get ActionId 1): the details, the bishop and
    /// the counts that exist today (the people, council and group counts come with their phases).
    /// </summary>
    public class DioceseProfileResult
    {
        /// <summary>
        /// Gets or sets the diocese identifier.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the code.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the motto.
        /// </summary>
        public string? Motto { get; set; }

        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country name.
        /// </summary>
        public string? CountryName { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the phone number.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the fax number.
        /// </summary>
        public string? Fax { get; set; }

        /// <summary>
        /// Gets or sets the website.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the history.
        /// </summary>
        public string? History { get; set; }

        /// <summary>
        /// Gets or sets the bishop's name (empty when none is set).
        /// </summary>
        public string BishopName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the bishop's e-mail address.
        /// </summary>
        public string? BishopEmail { get; set; }

        /// <summary>
        /// Gets or sets the number of parishes of the diocese.
        /// </summary>
        public int ParishCount { get; set; }

        /// <summary>
        /// Gets or sets the number of mission parishes of the diocese.
        /// </summary>
        public int MissionParishCount { get; set; }

        /// <summary>
        /// Gets or sets the number of vicariates of the diocese.
        /// </summary>
        public int VicariateCount { get; set; }
    }

    /// <summary>
    /// The vicariate of the signed-in user's parish as the Vicariate page shows it (Parish.usp_ChurchProfile_Get ActionId 2); no row when the parish has none.
    /// The notes the procedure also returns are written by the diocese for itself and are not mapped, so no parish user receives them (owner decision 2026-12-16).
    /// </summary>
    public class VicariateProfileResult
    {
        /// <summary>
        /// Gets or sets the vicariate identifier.
        /// </summary>
        public int VicariateId { get; set; }

        /// <summary>
        /// Gets or sets the code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicar's name (empty when none is set).
        /// </summary>
        public string VicarName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicar's e-mail address.
        /// </summary>
        public string? VicarEmail { get; set; }

        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the landline.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of parishes of the vicariate.
        /// </summary>
        public int ParishCount { get; set; }

        /// <summary>
        /// Gets or sets the number of mission parishes of the vicariate.
        /// </summary>
        public int MissionParishCount { get; set; }
    }
}
