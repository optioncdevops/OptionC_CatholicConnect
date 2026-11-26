namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CongregationUser
{
    /// <summary>
    /// The query of CongregationUser/GetUsers: the congregation, paging, search (first name, last name or e-mail prefix), sort (name, email, role, province, house, diocese, status,
    /// lastSignInAt) and the optional role and status filters.
    /// </summary>
    public class CongregationUserQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the congregation whose accounts are listed.</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the role filter (1 Provincial, 2 Local Superior), or null for both.</summary>
        public byte? Role { get; set; }

        /// <summary>Gets or sets the status filter, or null for active and inactive accounts.</summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// The key of a portal account of a congregation: the body of CongregationUser/DeactivateUser and the base of the password reset.
    /// </summary>
    public class CongregationUserKeyDTO
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the congregation of the account.</summary>
        public int CongregationId { get; set; }
    }

    /// <summary>
    /// The body of CongregationUser/ResetUserPassword: the account and the new password typed twice (the Acutis administrator tells the Provincial).
    /// </summary>
    public class CongregationUserPasswordDTO: CongregationUserKeyDTO
    {
        /// <summary>Gets or sets the new password.</summary>
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>Gets or sets the new password typed again.</summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// The editable columns of a Provincial of a congregation: the congregation, the names, the e-mail (the login) and the province.
    /// </summary>
    public class CongregationUserBaseDTO
    {
        /// <summary>Gets or sets the congregation.</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address, the login of the account.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the province (required when the congregation has active provinces; ignored for a Local Superior, whose province follows the house).</summary>
        public int? ProvinceId { get; set; }
    }

    /// <summary>
    /// The body of CongregationUser/SaveUser: the first Provincial of a congregation or a province, with the starting password typed twice.
    /// </summary>
    public class CongregationUserDTO: CongregationUserBaseDTO
    {
        /// <summary>Gets or sets the starting password.</summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>Gets or sets the starting password typed again.</summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of CongregationUser/UpdateUser: the account, its new values and whether it may sign in.
    /// </summary>
    public class CongregationUserUpdateDTO: CongregationUserBaseDTO
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the account may sign in; null keeps the current status (an omitted field never re-activates a deactivated account).</summary>
        public bool? IsActive { get; set; }
    }
}
