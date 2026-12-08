namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.InstitutionInvitation
{
    /// <summary>
    /// What InstitutionInvitationService passes to the invitation procedure (Institution.usp_Invitation_Manage action 1): the institution and staff row, the random first password
    /// and the hash of the invitation token. Built on the server, never bound from a request.
    /// </summary>
    public class InstitutionInvitationDTO
    {
        /// <summary>Gets or sets the institution (dbo.Institution.Id) the invitation is for; the identifier the insert returned.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the staff row to invite, or null for the institution's portal Admin (IsPortalAdmin = 1).</summary>
        public int? StaffId { get; set; }

        /// <summary>Gets or sets the random password a new account starts with (nobody knows it; encrypted in SQL Server; never logged).</summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>Gets or sets the SHA-256 hash of the invitation token (64 lower-case hexadecimal characters).</summary>
        public string TokenHash { get; set; } = string.Empty;
    }

    /// <summary>
    /// The institution of an owner-side change to its Institution portal Admin (Institutions IN2, security review): revoke an access or name a new Admin. The owner scope
    /// (diocese, parish, congregation) comes from the token, never from this body.
    /// </summary>
    public class InstitutionAdministratorDTO
    {
        /// <summary>Gets or sets the institution (dbo.Institution.Id).</summary>
        public int InstitutionId { get; set; }
    }

    /// <summary>
    /// Revoke Admin Access (Institution.usp_Invitation_Manage action 2): the institution and, optionally, one staff row; without a staff row every current Admin with an
    /// account loses the access.
    /// </summary>
    public class InstitutionAdministratorRevokeDTO: InstitutionAdministratorDTO
    {
        /// <summary>Gets or sets the staff row (dbo.InstitutionStaff.Id) whose access is revoked, or null for the current portal Admin(s).</summary>
        public int? StaffId { get; set; }
    }

    /// <summary>
    /// Replace Admin (Institution.usp_Invitation_Manage action 3, then the invitation of action 1): the institution and the new Admin's names and e-mail, as on the Add
    /// Institution form.
    /// </summary>
    public class InstitutionAdministratorReplaceDTO: InstitutionAdministratorDTO
    {
        /// <summary>Gets or sets the first name of the new Admin.</summary>
        public string AdminFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name of the new Admin.</summary>
        public string AdminLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail of the new Admin (the invitation goes there).</summary>
        public string AdminEmail { get; set; } = string.Empty;
    }
}
