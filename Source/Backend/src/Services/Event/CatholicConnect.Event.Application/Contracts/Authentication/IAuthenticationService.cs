namespace CatholicConnect.Event.Application.Contracts.Authentication
{
    /// <summary>
    /// Service contract for sign-in, session, role switch, password change and the server-side permission check of the Event portal.
    /// Acts as the business-logic layer between AuthenticationController (and FeatureAccessFilter) and IAuthenticationRepository.
    /// </summary>
    public interface IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in user: the user, the roles and the menu of the current role.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the client refresh its menu and rights without signing in again.
        /// Request Flow: AuthenticationController.GetSession() -> IAuthenticationService.GetSessionAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: None.
        /// Business Logic: The account must still exist, be active and unlocked; otherwise UnAuthorized.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: ResultArgs with a SessionResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the session.</returns>
        Task<ResultArgs> GetSessionAsync();

        /// <summary>
        /// Checks that the signed-in user may use a feature, reading the right fresh from the database.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side half of the menu rights.
        /// Request Flow: FeatureAccessFilter -> IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync().
        /// Validation Details: None.
        /// Business Logic: Read Only allows reading; a change needs Read/Write; Deny or no row refuses everything.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccessRightAsync().
        /// Response Details: Success, UnAuthorized (no user), Forbidden (no right) or InternalServerError.
        /// </remarks>
        /// <param name="feature">The feature of the action.</param>
        /// <param name="requiresWrite">True when the action changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        Task<ResultArgs> CheckFeatureAccessAsync(EventFeature feature, bool requiresWrite);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs an Event portal user in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: AuthenticationController.SignIn() -> IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: Verifies the password against the stored one in SQL Server; one message for an unknown e-mail and a wrong password; a
        /// disabled or locked account is refused after the password check; issues the token for the primary role.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync().
        /// Response Details: ResultArgs with a SignInResult, UnAuthorized, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing the session and the token.</returns>
        Task<ResultArgs> SignInAsync(SignInDTO input);

        /// <summary>
        /// Signs an Event portal user in from the CFR app hub.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page of the app.
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> IAuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchClient and IAuthenticationRepository.
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: The e-mail comes only from the CFR exchange, never from the client; the matching account must be active and unlocked.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() without a password.
        /// Response Details: ResultArgs with a LaunchSignInResult, UnAuthorized, Forbidden, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The one-time launch code.</param>
        /// <returns>ResultArgs containing the session, the token and the CFR App Switcher values.</returns>
        Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input);

        /// <summary>
        /// Switches the signed-in user to another role the user holds and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The role menu of the header.
        /// Request Flow: AuthenticationController.SwitchRole() -> IAuthenticationService.SwitchRoleAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: SwitchRoleDTOValidator ran before the action.
        /// Business Logic: Only a role the account holds; the account must be active and unlocked.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: ResultArgs with a SignInResult, UnAuthorized, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="input">The role to switch to.</param>
        /// <returns>ResultArgs containing the new session and token.</returns>
        Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input);

        /// <summary>
        /// Changes the password of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form.
        /// Request Flow: AuthenticationController.ChangePassword() -> IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.
        /// Validation Details: ChangePasswordDTOValidator ran before the action (strength, confirmation).
        /// Business Logic: The current password must match the stored one; the new one is stored encrypted.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and ChangePasswordAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input);

        #endregion POST Methods
    }
}
