namespace CatholicConnect.Institution.Infrastructure.Models.Output.Profile
{
    /// <summary>
    /// My Profile of the signed-in account in its institution (Institution.usp_Profile_Manage ActionId 1).
    /// </summary>
    public class ProfileResult: AccountBaseResult
    {
        /// <summary>Gets or sets the role in the institution (1 Institution Admin, 2 Staff).</summary>
        public int PortalRole { get; set; }

        /// <summary>Gets or sets the name of the role.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the institution.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the name of the institution.</summary>
        public string InstitutionName { get; set; } = string.Empty;

        /// <summary>Gets or sets the current job role of the staff row the access comes from, or null.</summary>
        public string? JobRoleName { get; set; }

        /// <summary>Gets or sets the last sign-in into this institution (UTC), or null.</summary>
        public DateTime? LastSignInAt { get; set; }
    }
}
