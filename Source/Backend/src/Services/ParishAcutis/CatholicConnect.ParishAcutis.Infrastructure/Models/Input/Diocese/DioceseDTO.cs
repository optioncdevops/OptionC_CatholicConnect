namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Diocese
{
    /// <summary>
    /// The editable columns every diocese save sends (add and update), as the multipart form fields of the diocese form: the diocese, its optional
    /// logo and the account of its administrator. The audit columns, the portal flags, the role and every user or diocese identifier are never part
    /// of the shared base (the administrator is addressed through the diocese). The password is optional on an update.
    /// </summary>
    public class DioceseBaseDTO
    {
        /// <summary>
        /// Gets or sets the diocese code (unique among the dioceses that are not deleted).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the diocese name (unique among the dioceses that are not deleted).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the motto, or null.
        /// </summary>
        public string? Motto { get; set; }

        /// <summary>
        /// Gets or sets the start date (sent as yyyy-MM-dd).
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date (sent as yyyy-MM-dd), not before the start date.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id); null for a country without states.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip or postal code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the diocese.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the landline number, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the fax number (digits only), or null.
        /// </summary>
        public string? Fax { get; set; }

        /// <summary>
        /// Gets or sets the website address (http or https), or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the diocese is temporarily closed.
        /// </summary>
        public bool IsClosed { get; set; }

        /// <summary>
        /// Gets or sets the legacy school system diocese this diocese is linked to (dbo.Diocese.LegacyDioceseId, owner decision O15), or null when it is
        /// not linked. Given together with LegacyUserId; no other live diocese may use the same value. Only the Acutis form sets it, never the Diocese portal.
        /// </summary>
        public int? LegacyDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the legacy school system user every call of this diocese is made as (dbo.Diocese.LegacyUserId), or null when it is not linked.
        /// Given together with LegacyDioceseId.
        /// </summary>
        public int? LegacyUserId { get; set; }

        /// <summary>
        /// Gets or sets the first name of the administrator account.
        /// </summary>
        public string AdminFirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name of the administrator account.
        /// </summary>
        public string AdminLastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender of the administrator: 0 male, 1 female.
        /// </summary>
        public byte? AdminGender { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the administrator, which is also the user name of the Diocese portal sign-in.
        /// </summary>
        public string AdminEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password of the administrator account (required on an add; on an update empty means unchanged). Only its hash is stored
        /// and it is never returned.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password typed a second time.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the logo (PNG or JPEG, at most 1 MB), or null for none.
        /// </summary>
        public IFormFile? Logo { get; set; }
    }

    /// <summary>
    /// Input DTO to add a diocese with its administrator account. Bound from the multipart form of DioceseController.SaveDiocese.
    /// </summary>
    public class DioceseDTO: DioceseBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a diocese and its administrator account: the editable columns plus the identifier and the choice to remove the logo.
    /// Bound from the multipart form of DioceseController.UpdateDiocese.
    /// </summary>
    public class DioceseUpdateDTO: DioceseBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the diocese to update.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current logo is removed (ignored when a new logo is sent, which replaces it).
        /// </summary>
        public bool RemoveLogo { get; set; }
    }

    /// <summary>
    /// Query of the diocese list: paging, search (prefix of the code or the name), sort (name, code, startedOn, establishedOn) and an optional closed
    /// filter. Bound from the query string of DioceseController.GetDioceses.
    /// </summary>
    public class DioceseQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the closed filter: true for the closed dioceses only, false for the open ones only, null for all.
        /// </summary>
        public bool? IsClosed { get; set; }
    }

    /// <summary>
    /// Query of the users of one diocese: the diocese plus paging, search (prefix of the last name, first name or e-mail) and sort (name, email, role,
    /// status). Bound from the query string of DioceseController.GetDioceseUsers.
    /// </summary>
    public class DioceseUserQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the diocese whose portal users are listed.
        /// </summary>
        public int Id { get; set; }
    }
}
