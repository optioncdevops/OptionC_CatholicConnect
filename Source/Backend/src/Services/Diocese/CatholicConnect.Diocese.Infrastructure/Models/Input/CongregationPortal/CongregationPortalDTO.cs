namespace CatholicConnect.Diocese.Infrastructure.Models.Input.CongregationPortal
{
    /// <summary>
    /// The query of PortalPresence/GetPresences: paging, search (a diocese name prefix), sort (diocese, province, arrivedOn, status, agreementValidTo) and an optional status.
    /// The congregation and the province come from the token, never from the query.
    /// </summary>
    public class PortalPresenceQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 Present, 2 Withdrawn), or null for every presence.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The query of PortalHouse/GetHouseOptions: an optional presence (its houses, and the parishes of its diocese for the parish picker) and a parish name prefix.
    /// Without a presence every house in the token's scope is returned and no parish.
    /// </summary>
    public class PortalHouseOptionQueryDTO
    {
        /// <summary>Gets or sets the presence whose houses and parishes are wanted, or null for every house in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the parish name prefix, or null.</summary>
        public string? Search { get; set; }
    }

    /// <summary>
    /// The query of PortalUser/GetUsers: paging, search (first name, last name or e-mail prefix), sort (name, email, role, province, house, diocese, status, lastSignInAt), and the
    /// optional role and status filters. The congregation and the province come from the token.
    /// </summary>
    public class PortalUserQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the role filter (1 Provincial, 2 Local Superior), or null for both.</summary>
        public byte? Role { get; set; }

        /// <summary>Gets or sets the status filter, or null for active and inactive accounts.</summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// The body of PortalUser/DeactivateUser and PortalUser/ResetUserPassword: the account.
    /// </summary>
    public class PortalUserIdDTO
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The body of PortalUser/SaveUser (the invite of a Local Superior): the names, the e-mail the invite is sent to and the house. No password: the invite link sets it.
    /// </summary>
    public class PortalUserBaseDTO
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address, the login of the account.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the house the Local Superior leads (a house of a presence in the Provincial's scope).</summary>
        public int HouseId { get; set; }
    }

    /// <summary>
    /// The body of PortalUser/UpdateUser: the account and its new names, e-mail and house.
    /// </summary>
    public class PortalUserDTO: PortalUserBaseDTO
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }
    }
}
