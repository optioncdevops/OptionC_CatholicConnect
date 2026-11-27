namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.LegacySync
{
    /// <summary>
    /// One diocese as dbo.usp_LegacySync_GetDiocese returns it (script 156, owner decisions O16 and O17): the values its legacy diocese is created or
    /// updated from and its legacy link (dbo.LegacyDioceseXref). Never a password.
    /// </summary>
    public class LegacySyncDioceseResult
    {
        /// <summary>Gets or sets the diocese identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the diocese name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state code.</summary>
        public string? StateCode { get; set; }

        /// <summary>Gets or sets the state name.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the postal code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country name.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the phone number (the mobile when no phone is stored).</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the fax number.</summary>
        public string? Fax { get; set; }

        /// <summary>Gets or sets the web address.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the administrator's first name.</summary>
        public string? AdminFirstName { get; set; }

        /// <summary>Gets or sets the administrator's last name.</summary>
        public string? AdminLastName { get; set; }

        /// <summary>Gets or sets the administrator's e-mail.</summary>
        public string? AdminEmail { get; set; }

        /// <summary>Gets or sets the legacy diocese id, or null when not linked.</summary>
        public int? LegacyDioceseId { get; set; }

        /// <summary>Gets or sets a value indicating whether the diocese is closed (sent to the legacy IsDioceseClosed).</summary>
        public bool IsClosed { get; set; }

        /// <summary>Gets or sets a value indicating whether the diocese is deleted.</summary>
        public bool IsDeleted { get; set; }
    }
}
