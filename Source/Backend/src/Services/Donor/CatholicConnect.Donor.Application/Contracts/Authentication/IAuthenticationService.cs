namespace CatholicConnect.Donor.Application.Contracts.Authentication
{
    /// <summary>
    /// Service contract for sign-in, organisation choice, role switch, session, password change and the server-side role check of the Donor app.
    /// Acts as the business-logic layer between AuthenticationController (and DonorRoleAccessFilter) and IAuthenticationRepository.
    /// </summary>
    public interface IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in user: the user, the roles and the menu of the current role.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the client refresh its menu without signing in again.
        /// Request Flow: AuthenticationController.GetSession() -> IAuthenticationService.GetSessionAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: None.
        /// Business Logic: The account must still be active and still work with the role and the organisation of the token; otherwise UnAuthorized.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: ResultArgs with a SessionResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the session.</returns>
        Task<ResultArgs> GetSessionAsync();

        /// <summary>
        /// Checks that the signed-in user may run an action limited to some roles, reading the access fresh from the database.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side half of the role menu (the legacy DMS_* APIs had no role or ownership check).
        /// Request Flow: DonorRoleAccessFilter -> IAuthenticationService.CheckRoleAccessAsync() -> IAuthenticationRepository.HasAccessAsync().
        /// Validation Details: None.
        /// Business Logic: The role of the token must be one of the allowed roles, and the database must confirm the account, the role, the
        /// organisation and its licence.
        /// Repository Interaction: Calls IAuthenticationRepository.HasAccessAsync().
        /// Response Details: Success, UnAuthorized (no user), Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="roles">The roles the action allows.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        Task<ResultArgs> CheckRoleAccessAsync(IReadOnlyCollection<DonorRole> roles);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a donor-app user in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: AuthenticationController.SignIn() -> IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: One message for an unknown e-mail and a wrong password; after a correct password a deactivated account or one
        /// without an active licence is told so; an Admin of several organisations gets a token that must be completed with SelectOrganization.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync().
        /// Response Details: ResultArgs with a SignInResult, UnAuthorized, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing the session and the token.</returns>
        Task<ResultArgs> SignInAsync(SignInDTO input);

        /// <summary>
        /// Signs a donor-app user in from the CFR app hub.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page of the app.
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> IAuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchClient and IAuthenticationRepository.
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: The e-mail comes only from the CFR exchange, never from the client; the account must not be deactivated and must have an active licence.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() without a password.
        /// Response Details: ResultArgs with a LaunchSignInResult, UnAuthorized, Forbidden, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The one-time launch code.</param>
        /// <returns>ResultArgs containing the session, the token and the CFR App Switcher values.</returns>
        Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input);

        /// <summary>
        /// Chooses the organisation an Admin works in and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation chooser (legacy Check-Admin-Access) and the organisation switch of an Admin.
        /// Request Flow: AuthenticationController.SelectOrganization() -> IAuthenticationService.SelectOrganizationAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: SelectOrganizationDTOValidator ran before the action.
        /// Business Logic: Only an active organisation where the user is Admin.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() with the role Admin.
        /// Response Details: ResultArgs with a SignInResult, UnAuthorized, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>ResultArgs containing the new session and token.</returns>
        Task<ResultArgs> SelectOrganizationAsync(SelectOrganizationDTO input);

        /// <summary>
        /// Switches the signed-in user to another role the user holds and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The role switch of the header (legacy switch-role, which switched to any role).
        /// Request Flow: AuthenticationController.SwitchRole() -> IAuthenticationService.SwitchRoleAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: SwitchRoleDTOValidator ran before the action.
        /// Business Logic: Only a role the account holds; the account must be active.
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
        /// Validation Details: ChangePasswordDTOValidator ran before the action (strength rule).
        /// Business Logic: The current password must match (the legacy reported success even when it was wrong).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and ChangePasswordAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input);

        #endregion POST Methods
    }
}
