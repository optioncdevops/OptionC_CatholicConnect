namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.CongregationUser
{
    /// <summary>
    /// One portal account of a congregation (dbo.usp_CongregationUser_Manage ActionIds 4 and 5; same columns, one class): the Users tab of the Acutis congregation form.
    /// </summary>
    public class CongregationUserResult
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the congregation.</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address (the login).</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the portal role (1 Provincial, 2 Local Superior).</summary>
        public int Role { get; set; }

        /// <summary>Gets or sets the province, or null.</summary>
        public int? ProvinceId { get; set; }

        /// <summary>Gets or sets the name of the province, or null.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the house of a Local Superior, or null.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the name of the house, or null.</summary>
        public string? HouseName { get; set; }

        /// <summary>Gets or sets the presence of the house, or null.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the diocese of the house's presence, or null for a Provincial.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets a value indicating whether the account may sign in.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the time of the last sign-in in UTC, or null.</summary>
        public DateTime? LastSignInAt { get; set; }
    }
}
