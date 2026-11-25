namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CfrSync
{
    /// <summary>
    /// The body of POST Dioceses/UpsertDiocese of the CFR DataSync API (the property names are the ones CFR reads). The product id is the Catholic Connect diocese id.
    /// </summary>
    public class CfrDioceseUpsertDTO
    {
        /// <summary>
        /// Gets or sets the Catholic Connect diocese id (dbo.Diocese.Id).
        /// </summary>
        [JsonPropertyName("productDioceseId")]
        public int ProductDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the diocese name (at most 255 characters).
        /// </summary>
        [JsonPropertyName("dioceseName")]
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the diocese code (at most 20 characters).
        /// </summary>
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the address: both address lines joined (at most 255 characters).
        /// </summary>
        [JsonPropertyName("address")]
        public string? Address { get; set; }

        /// <summary>
        /// Gets or sets the city (at most 100 characters).
        /// </summary>
        [JsonPropertyName("city")]
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name (at most 100 characters).
        /// </summary>
        [JsonPropertyName("state")]
        public string? State { get; set; }

        /// <summary>
        /// Gets or sets the zip code (at most 20 characters).
        /// </summary>
        [JsonPropertyName("zip")]
        public string? Zip { get; set; }

        /// <summary>
        /// Gets or sets the country name (at most 100 characters).
        /// </summary>
        [JsonPropertyName("country")]
        public string? Country { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail (at most 255 characters).
        /// </summary>
        [JsonPropertyName("contactEmail")]
        public string? ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the contact person: the administrator of the diocese (at most 255 characters).
        /// </summary>
        [JsonPropertyName("contactPerson")]
        public string? ContactPerson { get; set; }

        /// <summary>
        /// Gets or sets the contact phone: the mobile number, else the phone (at most 50 characters).
        /// </summary>
        [JsonPropertyName("contactPhone")]
        public string? ContactPhone { get; set; }

        /// <summary>
        /// Gets or sets the website (at most 500 characters).
        /// </summary>
        [JsonPropertyName("website")]
        public string? Website { get; set; }
    }

    /// <summary>
    /// The body of POST Parishes/UpsertParish of the CFR DataSync API. The product ids are the Catholic Connect ids; the diocese must already be synced.
    /// </summary>
    public class CfrParishUpsertDTO
    {
        /// <summary>
        /// Gets or sets the Catholic Connect parish id (dbo.Parish.Id).
        /// </summary>
        [JsonPropertyName("productParishId")]
        public int ProductParishId { get; set; }

        /// <summary>
        /// Gets or sets the Catholic Connect diocese id the parish belongs to (required by CFR).
        /// </summary>
        [JsonPropertyName("productDioceseId")]
        public int ProductDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the Catholic Connect id of the main parish of a mission parish, or null for a main parish.
        /// </summary>
        [JsonPropertyName("productMainParishId")]
        public int? ProductMainParishId { get; set; }

        /// <summary>
        /// Gets or sets the parish name (at most 255 characters).
        /// </summary>
        [JsonPropertyName("parishName")]
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicariate name (at most 100 characters).
        /// </summary>
        [JsonPropertyName("vicariateName")]
        public string? VicariateName { get; set; }

        /// <summary>
        /// Gets or sets the address: both address lines joined (at most 500 characters).
        /// </summary>
        [JsonPropertyName("address")]
        public string? Address { get; set; }

        /// <summary>
        /// Gets or sets the city (at most 100 characters).
        /// </summary>
        [JsonPropertyName("city")]
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name (at most 100 characters).
        /// </summary>
        [JsonPropertyName("state")]
        public string? State { get; set; }

        /// <summary>
        /// Gets or sets the zip code (at most 20 characters).
        /// </summary>
        [JsonPropertyName("zip")]
        public string? Zip { get; set; }

        /// <summary>
        /// Gets or sets the country name (at most 100 characters).
        /// </summary>
        [JsonPropertyName("country")]
        public string? Country { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail (at most 255 characters).
        /// </summary>
        [JsonPropertyName("contactEmail")]
        public string? ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the contact person: the administrator of the parish (at most 255 characters).
        /// </summary>
        [JsonPropertyName("contactPerson")]
        public string? ContactPerson { get; set; }

        /// <summary>
        /// Gets or sets the contact phone: the mobile number, else the landline (at most 50 characters).
        /// </summary>
        [JsonPropertyName("contactPhone")]
        public string? ContactPhone { get; set; }

        /// <summary>
        /// Gets or sets the website (at most 500 characters).
        /// </summary>
        [JsonPropertyName("website")]
        public string? Website { get; set; }
    }

    /// <summary>
    /// The body of POST Users/CreateUser of the CFR DataSync API for the administrator of a diocese or a parish. It carries the Catholic Connect password in clear (CFR encrypts it);
    /// the object is never logged, never audited and never returned by any endpoint.
    /// </summary>
    public class CfrUserUpsertDTO
    {
        /// <summary>
        /// Gets or sets the Catholic Connect account id (dbo.UserDetails.Id) as text, a positive whole number.
        /// </summary>
        [JsonPropertyName("externalUserId")]
        public string ExternalUserId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind of organisation the user administers: diocese or parish.
        /// </summary>
        [JsonPropertyName("entityType")]
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Catholic Connect id of the diocese or parish the user administers.
        /// </summary>
        [JsonPropertyName("productOrgId")]
        public int ProductOrgId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address (at most 254 characters).
        /// </summary>
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name (at most 100 characters).
        /// </summary>
        [JsonPropertyName("firstName")]
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name (at most 100 characters).
        /// </summary>
        [JsonPropertyName("lastName")]
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the CFR role (CfrSyncLimits.AdministratorRoleId).
        /// </summary>
        [JsonPropertyName("roleId")]
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether sign-in is disabled (the account is locked).
        /// </summary>
        [JsonPropertyName("isLoginDisabled")]
        public bool IsLoginDisabled { get; set; }

        /// <summary>
        /// Gets or sets the password in clear (at most 50 characters).
        /// </summary>
        [JsonPropertyName("password")]
        public string Password { get; set; } = string.Empty;
    }
}
