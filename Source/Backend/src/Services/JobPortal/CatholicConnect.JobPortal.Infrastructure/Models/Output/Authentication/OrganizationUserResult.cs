namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// An organization user of the Donor and Event database (dbo.UserDetails of optionccom_ed) found by e-mail at sign-in; passed on to
    /// JobPortal.usp_Account_Manage ActionId 1 as JSON.
    /// </summary>
    public class OrganizationUserResult
    {
        /// <summary>Gets or sets the user id in optionccom_ed (dbo.UserDetails.UserId).</summary>
        public int SourceId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the Donor role (DMSRoleId: 2 Admin, 3 Donor), or null.</summary>
        public int? RoleId { get; set; }

        /// <summary>Gets or sets the organization (dbo.UserDetails.OrgId).</summary>
        public int? OrganizationId { get; set; }

        /// <summary>Gets or sets the organization name, or null when the organization row is missing.</summary>
        public string? OrganizationName { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is 18 or over (an unknown date of birth counts as adult for an organization user).</summary>
        public bool IsAdult { get; set; }
    }
}
