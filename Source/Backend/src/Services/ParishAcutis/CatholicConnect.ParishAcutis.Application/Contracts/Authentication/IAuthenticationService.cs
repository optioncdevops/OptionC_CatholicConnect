namespace CatholicConnect.ParishAcutis.Application.Contracts.Authentication
{
    /// <summary>
    /// Service contract for sign-in, session, password change and the server-side permission check of the Acutis portal.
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
        /// Purpose: The server-side half of the menu rights (the legacy Acutis rights were only checked in the browser).
        /// Request Flow: FeatureAccessFilter -> IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync().
        /// Validation Details: None.
        /// Business Logic: Read Only allows reading; a change needs Read/Write; Deny or no row refuses everything.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccessRightAsync().
        /// Response Details: Success, UnAuthorized (no user), Forbidden (no right) or InternalServerError.
        /// </remarks>
        /// <param name="feature">The feature of the action.</param>
        /// <param name="requiresWrite">True when the action changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        Task<ResultArgs> CheckFeatureAccessAsync(ParishAcutisFeature feature, bool requiresWrite);

        /// <summary>
        /// Returns the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only contact panel of the profile page.
        /// Request Flow: AuthenticationController.GetProfile() -> IAuthenticationService.GetProfileAsync() -> IAuthenticationRepository.GetProfileAsync().
        /// Validation Details: None; the user is the one in the token, never a value of the request.
        /// Business Logic: The account must be active and unlocked (the same check as the session); only the profile of the signed-in user is read, so no User Details right is needed.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and GetProfileAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> GetProfileAsync();

        /// <summary>
        /// Returns the photo of the signed-in user as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo in the page header and on the profile page.
        /// Request Flow: AuthenticationController.GetMyPhoto() -> IAuthenticationService.GetMyPhotoAsync() -> IAuthenticationRepository.GetProfileAsync().
        /// Validation Details: None; the user is the one in the token, never a value of the request.
        /// Business Logic: The account must be active and unlocked; the file is read from the user photo folder under the service file root; no photo or a missing file answers NotFound.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and GetProfileAsync().
        /// Response Details: Success with the image file; UnAuthorized; NotFound with "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> GetMyPhotoAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs an Acutis user in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: AuthenticationController.SignIn() -> IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: Verifies the password against the stored hash; one message for an unknown e-mail and a wrong password; a
        /// disabled or locked account is refused after the password check; issues the token for the role of the account.
        /// An allowed sign-in is written to the login history (client address, browser, time) and sets the last sign-in of the user; a refused attempt is not recorded.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() and, after an allowed sign-in, RecordLoginAsync().
        /// Response Details: ResultArgs with a SignInResult, UnAuthorized, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <param name="client">The client address and browser the controller read from the request, kept in the login history of an allowed sign-in; null when unknown.</param>
        /// <returns>ResultArgs containing the session and the token.</returns>
        Task<ResultArgs> SignInAsync(SignInDTO input, SignInClientDTO? client = null);

        /// <summary>
        /// Changes the password of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form.
        /// Request Flow: AuthenticationController.ChangePassword() -> IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.
        /// Validation Details: ChangePasswordDTOValidator ran before the action (strength, confirmation).
        /// Business Logic: The current password must match the stored hash and the new one must differ from it (UnprocessableEntity otherwise); the new one is stored as a hash.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and ChangePasswordAsync(); only the signed-in user's own password changes.
        /// Response Details: ResultArgs with Success, UnAuthorized, UnprocessableEntity, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input);

        #endregion POST Methods
    }
}
