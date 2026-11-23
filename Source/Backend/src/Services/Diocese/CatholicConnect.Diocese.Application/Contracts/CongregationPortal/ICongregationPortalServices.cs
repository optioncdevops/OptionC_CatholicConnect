namespace CatholicConnect.Diocese.Application.Contracts.CongregationPortal
{
    /// <summary>
    /// Issues the access tokens of the Congregation portal (scheme "Congregation", audience JWTSetting:Audience + ".Congregation", README decision RC16). The implementation,
    /// CongregationTokenGenerator, lives in the Diocese API project because it reads the shared JWTSetting of CatholicConnect.Core.
    /// </summary>
    public interface ICongregationTokenGenerator
    {
        /// <summary>
        /// Signs a Congregation portal access token.
        /// </summary>
        /// <remarks>
        /// Purpose: The bearer token of the portal; no staff endpoint of any service accepts it (another audience).
        /// Request Flow: CongregationAuthenticationService.SignInAsync() -> ICongregationTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password and the state.
        /// Business Logic: Claims UserId, UserName, Email, FirstName, LastName, CongregationId, ProvinceId, HouseId, PortalRole (no RoleId, DioceseId or ParishId).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time in UTC.
        /// </remarks>
        /// <param name="account">The signed-in account.</param>
        /// <returns>The signed token and its expiry.</returns>
        TokenResult CreateToken(CongregationAccountResult account);
    }

    /// <summary>
    /// The sign-in, profile, password change, forgot / reset password and the access check of the Congregation portal.
    /// </summary>
    public interface ICongregationAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in account (the same object as the sign-in answer's user).
        /// </summary>
        /// <returns>ResultArgs containing a CongregationAccountResult.</returns>
        Task<ResultArgs> GetProfileAsync();

        /// <summary>
        /// Checks, fresh from the database, that the signed-in account may use the portal (and has the required role), and that the token still matches it.
        /// </summary>
        /// <param name="requiredRole">The role the action needs, or null for any portal role.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        Task<ResultArgs> CheckPortalAccessAsync(CongregationPortalRole? requiredRole);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a congregation account in and issues the Congregation token.
        /// </summary>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing a CongregationSignInResult.</returns>
        Task<ResultArgs> SignInAsync(SignInDTO input);

        /// <summary>
        /// Changes the signed-in account's password.
        /// </summary>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input);

        /// <summary>
        /// Starts the forgot-password flow for an e-mail (always the same neutral answer).
        /// </summary>
        /// <param name="input">The e-mail address.</param>
        /// <returns>ResultArgs with the neutral answer.</returns>
        Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input);

        /// <summary>
        /// Sets a new password with a reset or invite token.
        /// </summary>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input);

        #endregion POST Methods
    }

    /// <summary>
    /// The dashboard of the Congregation portal.
    /// </summary>
    public interface IPortalDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts in the token's scope.
        /// </summary>
        /// <returns>ResultArgs containing a PortalDashboardResult.</returns>
        Task<ResultArgs> GetDashboardAsync();

        #endregion GET Methods
    }

    /// <summary>
    /// The presences (dioceses) of the Congregation portal, read only.
    /// </summary>
    public interface IPortalPresenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the presences in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPresenceListAsync(PortalPresenceQueryDTO query);

        /// <summary>
        /// Returns one presence in the token's scope.
        /// </summary>
        /// <param name="id">The presence identifier.</param>
        /// <returns>ResultArgs containing the presence.</returns>
        Task<ResultArgs> GetPresenceByIdAsync(int id);

        #endregion GET Methods
    }

    /// <summary>
    /// The houses of the Congregation portal: the house picker (RC6) and the house pages (RC7: list, one house, add, update, delete).
    /// </summary>
    public interface IPortalHouseService
    {
        #region GET Methods

        /// <summary>
        /// Returns the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>ResultArgs containing a PortalHouseOptionsResult.</returns>
        Task<ResultArgs> GetHouseOptionsAsync(PortalHouseOptionQueryDTO query);

        /// <summary>
        /// Returns one page of the houses in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, presence and active values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetHouseListAsync(PortalHouseQueryDTO query);

        /// <summary>
        /// Returns one house in the token's scope.
        /// </summary>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs containing the house.</returns>
        Task<ResultArgs> GetHouseByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence in the token's scope.
        /// </summary>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddHouseAsync(CongregationHouseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house in the token's scope.
        /// </summary>
        /// <param name="input">The house and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateHouseAsync(CongregationHouseUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house in the token's scope.
        /// </summary>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteHouseAsync(int id);

        #endregion DELETE Methods
    }

    /// <summary>
    /// The accounts a Provincial manages in the Congregation portal: the Local Superiors of the houses in scope.
    /// </summary>
    public interface IPortalUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the accounts in the Provincial's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, role and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetUserListAsync(PortalUserQueryDTO query);

        /// <summary>
        /// Returns one account in the Provincial's scope.
        /// </summary>
        /// <param name="id">The account identifier.</param>
        /// <returns>ResultArgs containing the account.</returns>
        Task<ResultArgs> GetUserByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a Local Superior of a house: creates the account and mails the invite link.
        /// </summary>
        /// <param name="input">The names, e-mail and house.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddUserAsync(PortalUserBaseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Local Superior.
        /// </summary>
        /// <param name="input">The account and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateUserAsync(PortalUserDTO input);

        /// <summary>
        /// Deactivates a Local Superior.
        /// </summary>
        /// <param name="input">The account.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeactivateUserAsync(PortalUserIdDTO input);

        /// <summary>
        /// Mails a new password reset link to a Local Superior.
        /// </summary>
        /// <param name="input">The account.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetUserPasswordAsync(PortalUserIdDTO input);

        #endregion PUT Methods
    }
}
