namespace CatholicConnect.EDCommon.Infrastructure.Models.Input.CfrSync
{
    /// <summary>
    /// Body of CFR.Sync POST /api/v1/Organizations/UpsertOrganization (the same body the other products send).
    /// </summary>
    public class CfrOrganizationUpsertDTO
    {
        /// <summary>
        /// Gets or sets the product's organization identifier (dbo.Organizations.OrganizationId).
        /// </summary>
        [JsonPropertyName("productOrgId")]
        public int ProductOrgId { get; set; }

        /// <summary>
        /// Gets or sets the organization name.
        /// </summary>
        [JsonPropertyName("orgName")]
        public string? OrgName { get; set; }

        /// <summary>
        /// Gets or sets the organization state.
        /// </summary>
        [JsonPropertyName("orgState")]
        public string? OrgState { get; set; }

        /// <summary>
        /// Gets or sets the organization country.
        /// </summary>
        [JsonPropertyName("orgCountry")]
        public string? OrgCountry { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail.
        /// </summary>
        [JsonPropertyName("contactEmail")]
        public string? ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the web site.
        /// </summary>
        [JsonPropertyName("website")]
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the contact phone.
        /// </summary>
        [JsonPropertyName("contactPhone")]
        public string? ContactPhone { get; set; }

        /// <summary>
        /// Gets or sets the street address.
        /// </summary>
        [JsonPropertyName("address")]
        public string? Address { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        [JsonPropertyName("city")]
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        [JsonPropertyName("state")]
        public string? State { get; set; }

        /// <summary>
        /// Gets or sets the postal code.
        /// </summary>
        [JsonPropertyName("zip")]
        public string? Zip { get; set; }

        /// <summary>
        /// Gets or sets the contact person (the primary administrator).
        /// </summary>
        [JsonPropertyName("contactPerson")]
        public string? ContactPerson { get; set; }
    }

    /// <summary>
    /// Body of CFR.Sync POST /api/v1/Users/CreateUser and PUT /api/v1/Users/UpdateUser. The user's current password is sent too, so the same password signs in to CFR.
    /// </summary>
    public class CfrUserSyncDTO
    {
        /// <summary>
        /// Gets or sets the product's user identifier (dbo.UserDetails.UserId), as text.
        /// </summary>
        [JsonPropertyName("externalUserId")]
        public string ExternalUserId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the product's organization identifier.
        /// </summary>
        [JsonPropertyName("productOrgId")]
        public int ProductOrgId { get; set; }

        /// <summary>
        /// Gets or sets the login e-mail.
        /// </summary>
        [JsonPropertyName("email")]
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        [JsonPropertyName("firstName")]
        public string? FirstName { get; set; }

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        [JsonPropertyName("lastName")]
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the CFR role of the user (the administrator role for the primary administrator).
        /// </summary>
        [JsonPropertyName("roleId")]
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the login is disabled.
        /// </summary>
        [JsonPropertyName("isLoginDisabled")]
        public bool IsLoginDisabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user is active.
        /// </summary>
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the user's current sign-in password, so the same password works in CFR; null leaves CFR to set its own. Never logged or audited.
        /// </summary>
        [JsonPropertyName("password")]
        public string? Password { get; set; }
    }
}
