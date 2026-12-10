namespace CatholicConnect.Unified.Models
{
    /// <summary>
    /// The signed-in user of the current request, rebuilt once per request from the claims of the validated JWT (the claim names are
    /// <c>Constant.SessionField</c>). It is registered per request by <c>AddCommonServicesSetup</c> in CatholicConnect.Core and read by the
    /// repositories (audit columns, scope) and services (role checks); no feature writes to it, and no value comes from the request body.
    /// </summary>
    public class UserContextData
    {
        /// <summary>
        /// Gets or sets the user rows; the first row is the signed-in user.
        /// </summary>
        public IEnumerable<UserDetails> UserDetails { get; set; } = [];

        /// <summary>
        /// Gets or sets the identifier of the user; 0 when the request carries no valid token.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the diocese the user works in; 0 when the token carries no diocese.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the parish the user works in; 0 when the token carries no parish (a token of another portal).
        /// </summary>
        public int ParishId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the organisation the user works in; 0 when the token carries no organisation (a token of another portal, or a Donor SuperAdmin).
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the role the user signed in with; 0 when the request carries no valid token.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the congregation of a Congregation portal account; 0 when the token is not a congregation token.
        /// </summary>
        public int CongregationId { get; set; }

        /// <summary>
        /// Gets or sets the province a Congregation portal account works in; 0 for every presence of the congregation, or when the token is not a congregation token.
        /// </summary>
        public int ProvinceId { get; set; }

        /// <summary>
        /// Gets or sets the house of a Local Superior of the Congregation portal; 0 for a Provincial, or when the token is not a congregation token.
        /// </summary>
        public int HouseId { get; set; }

        /// <summary>
        /// Gets or sets the role of a portal account: Congregation portal 1 Provincial, 2 Local Superior; Seminary Portal 1 Staff, 2 Seminarian; 0 for any other token.
        /// </summary>
        public int PortalRole { get; set; }

        /// <summary>
        /// Gets or sets the seminary a Seminary Portal account has entered; 0 before a seminary is chosen, or when the token is not a Seminary Portal token.
        /// </summary>
        public int SeminaryId { get; set; }

        /// <summary>
        /// Gets or sets the Seminary.Staff row of a Seminary Portal staff member in the entered seminary; 0 for a seminarian, or when the token is not a Seminary Portal token.
        /// </summary>
        public int StaffId { get; set; }

        /// <summary>
        /// Gets or sets the Seminary.Seminarian row of a Seminary Portal seminarian in the entered seminary; 0 for staff, or when the token is not a Seminary Portal token.
        /// </summary>
        public int SeminarianId { get; set; }

        /// <summary>
        /// Gets or sets the portal the user signed in to (the Portal claim: diocese or parish, written only by the Diocese and the Parish service); empty when the token carries none (another portal, staff).
        /// </summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>
        /// Builds the user context of a request from the claims of its validated token.
        /// </summary>
        /// <remarks>
        /// Purpose: The one place where claims become the user context (backend-api-standards rule 0.9).
        /// Business Logic: An absent or unauthenticated principal gives an empty context (UserId 0), which services answer with UnAuthorized.
        /// The numbers (also the congregation claims of a Congregation portal token) are read with ConversionHelper.ToInt32, so a missing or malformed claim gives 0. The first UserDetails row is the
        /// signed-in user, marked active because a token is only issued to an active account.
        /// </remarks>
        /// <param name="principal">The user of the HTTP request, or null outside a request.</param>
        /// <returns>The user context; an empty one when the principal is not authenticated.</returns>
        public static UserContextData FromClaims(ClaimsPrincipal? principal)
        {
            if (principal?.Identity?.IsAuthenticated != true)
            {
                return new UserContextData();
            }

            int userId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.UserId)?.Value);
            int roleId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.RoleId)?.Value);
            return new UserContextData
            {
                UserId = userId,
                DioceseId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.DioceseId)?.Value),
                ParishId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.ParishId)?.Value),
                OrganizationId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.OrganizationId)?.Value),
                RoleId = roleId,
                CongregationId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.CongregationId)?.Value),
                ProvinceId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.ProvinceId)?.Value),
                HouseId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.HouseId)?.Value),
                PortalRole = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.PortalRole)?.Value),
                SeminaryId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.SeminaryId)?.Value),
                StaffId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.StaffId)?.Value),
                SeminarianId = ConversionHelper.ToInt32(principal.FindFirst(Constant.SessionField.SeminarianId)?.Value),
                Portal = principal.FindFirst(Constant.SessionField.Portal)?.Value ?? string.Empty,
                UserDetails =
                [
                    new UserDetails
                    {
                        UserId = userId,
                        UserName = principal.FindFirst(Constant.SessionField.UserName)?.Value ?? string.Empty,
                        Email = principal.FindFirst(Constant.SessionField.Email)?.Value ?? string.Empty,
                        FirstName = principal.FindFirst(Constant.SessionField.FirstName)?.Value ?? string.Empty,
                        LastName = principal.FindFirst(Constant.SessionField.LastName)?.Value ?? string.Empty,
                        RoleId = roleId,
                        IsActive = true
                    }
                ]
            };
        }
    }

    /// <summary>
    /// Identity, name and role of one user.
    /// </summary>
    public class UserDetails
    {
        /// <summary>
        /// Gets or sets the identifier of the user.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the login name.
        /// </summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the user's role.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the name of the user's role.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        public bool IsActive { get; set; }
    }
}
