namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Data access of the sign-in and the access checks of the Seminary Portal (Seminary.usp_Authentication_Manage, script 623).
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an account by its e-mail with the outcome of the password check made in SQL Server.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in of the Seminary Portal.
        /// Request Flow: AuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: None; SignInDTOValidator ran before the action.
        /// Business Logic: The password is compared in SQL Server and never returned.
        /// Repository Interaction: StoredProcedure.AuthenticationManage, ActionId DefaultNumber.One.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="email">The e-mail typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, or null when no account has the e-mail.</returns>
        Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password);

        /// <summary>
        /// Reads an account by its identifier, without a password check.
        /// </summary>
        /// <remarks>
        /// Purpose: The session refresh, the seminary choice and the access check before every guarded action.
        /// Request Flow: AuthenticationService -> IAuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account is read fresh, never trusted from the token.
        /// Repository Interaction: StoredProcedure.AuthenticationManage, ActionId DefaultNumber.One.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null when it is unknown or deleted.</returns>
        Task<AccountCredentialResult?> GetAccountByIdAsync(int userId);

        /// <summary>
        /// Lists the seminaries an account may enter today.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Seminary page and the seminary switcher.
        /// Request Flow: AuthenticationService -> IAuthenticationRepository.GetMembershipsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Active staff rows within their dates and seminarian rows in formation, of active seminaries, of an active account; by seminary name.
        /// Repository Interaction: StoredProcedure.AuthenticationManage, ActionId DefaultNumber.Two.
        /// Response Details: The seminaries (a handful at most).
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The seminaries the account may enter.</returns>
        Task<List<SeminaryChoiceResult>> GetMembershipsAsync(int userId);

        /// <summary>
        /// Reads the membership of an account in one seminary with its right on one feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every guarded action, and the session of a seminary choice.
        /// Request Flow: AuthenticationService -> IAuthenticationRepository.GetAccessAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The right is resolved in SQL Server (script 623 header): seminarian pages for a seminarian, the Administration pages for an Admin with the
        /// Administration group, every staff page for the Administrator, otherwise the staff member's ModuleRight row.
        /// Repository Interaction: StoredProcedure.AuthenticationManage, ActionId DefaultNumber.Three.
        /// Response Details: The membership with AccessRight (0 when featureId is null), or null when there is no valid membership.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="seminaryId">The seminary.</param>
        /// <param name="featureId">The Seminary.ModuleFeature, or null when only the membership is asked for.</param>
        /// <returns>The membership, or null.</returns>
        Task<MembershipAccessResult?> GetAccessAsync(int userId, int seminaryId, int? featureId);

        /// <summary>
        /// Reads the menu of an account in one seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The menu of the session after the sign-in, a seminary choice or a reload.
        /// Request Flow: AuthenticationService -> IAuthenticationRepository.GetMenuAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the active features the membership has a right on, with that right, in menu order.
        /// Repository Interaction: StoredProcedure.AuthenticationManage, ActionId DefaultNumber.Four.
        /// Response Details: The menu entries; empty when there is no valid membership.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="seminaryId">The seminary.</param>
        /// <returns>The menu entries.</returns>
        Task<List<MenuEntryResult>> GetMenuAsync(int userId, int seminaryId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes a Sign In row to the audit log of a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: URD 9.2, every sign-in into a seminary is in its audit log.
        /// Request Flow: AuthenticationService -> IAuthenticationRepository.RecordSignInAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seminary.AuditLog Action 7 Sign In.
        /// Repository Interaction: StoredProcedure.AuthenticationManage, ActionId DefaultNumber.Five.
        /// Response Details: The rows written (1, or 0 when the seminary is unknown).
        /// </remarks>
        /// <param name="userId">The account that signed in.</param>
        /// <param name="seminaryId">The seminary entered.</param>
        /// <returns>The rows written.</returns>
        Task<int> RecordSignInAsync(int userId, int seminaryId);

        #endregion POST Methods
    }
}
