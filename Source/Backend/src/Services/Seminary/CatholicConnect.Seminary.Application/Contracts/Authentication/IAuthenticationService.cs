namespace CatholicConnect.Seminary.Application.Contracts.Authentication
{
    /// <summary>
    /// The sign-in, the seminary choice, the session and the server-side access check of the Seminary Portal.
    /// </summary>
    public interface IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in person: the user in the entered seminary, its menu and the seminaries the person may enter.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the app refresh its user and menu after a reload.
        /// Request Flow: AuthenticationController.GetSession() -> IAuthenticationService.GetSessionAsync() -> IAuthenticationRepository.
        /// Validation Details: The request must carry a Seminary Portal token.
        /// Business Logic: The account and the membership are read fresh; a token whose membership no longer matches answers UnAuthorized.
        /// Repository Interaction: GetAccountByIdAsync, GetMembershipsAsync, GetAccessAsync, GetMenuAsync.
        /// Response Details: Success with a SessionResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing a SessionResult.</returns>
        Task<ResultArgs> GetSessionAsync();

        /// <summary>
        /// Returns the seminaries the signed-in person may enter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Seminary page and the seminary switcher.
        /// Request Flow: AuthenticationController.GetMySeminaries() -> IAuthenticationService.GetMySeminariesAsync() -> IAuthenticationRepository.
        /// Validation Details: The request must carry a Seminary Portal token.
        /// Business Logic: The account is read fresh.
        /// Repository Interaction: GetAccountByIdAsync, GetMembershipsAsync.
        /// Response Details: Success with a list of SeminaryChoiceResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the seminaries.</returns>
        Task<ResultArgs> GetMySeminariesAsync();

        /// <summary>
        /// Checks, fresh from the database, that the signed-in person may run an action of a feature in the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every guarded action (FeatureAccessFilter), backend-api-standards 0.21.
        /// Request Flow: FeatureAccessFilter -> IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.
        /// Validation Details: The request must carry a Seminary Portal token with an entered seminary.
        /// Business Logic: Account active and not locked; membership valid and equal to the token's; feature right (Read/Write, or Read Only for a reading action); the
        /// permission group of the action held by an Admin.
        /// Repository Interaction: GetAccountByIdAsync, GetAccessAsync.
        /// Response Details: Success; UnAuthorized; Forbidden; InternalServerError.
        /// </remarks>
        /// <param name="access">The feature, whether the action changes data and the permission group it needs.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a person in to the Seminary Portal and issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in page.
        /// Request Flow: AuthenticationController.SignIn() -> IAuthenticationService.SignInAsync() -> IAuthenticationRepository.
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: Unknown e-mail and wrong password answer the same; an inactive, locked or unlinked account is told so only after a correct password. One seminary:
        /// entered at once; two or more: a token without a seminary and NeedsChoice.
        /// Repository Interaction: GetAccountByEmailAsync, GetMembershipsAsync, GetAccessAsync, GetMenuAsync, RecordSignInAsync.
        /// Response Details: Success with a SignInResult; UnAuthorized; Forbidden; InternalServerError.
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        Task<ResultArgs> SignInAsync(SignInDTO input);

        /// <summary>
        /// Enters (or switches to) one of the signed-in person's seminaries and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Seminary page and the seminary switcher.
        /// Request Flow: AuthenticationController.ChooseSeminary() -> IAuthenticationService.ChooseSeminaryAsync() -> IAuthenticationRepository.
        /// Validation Details: ChooseSeminaryDTOValidator ran before the action.
        /// Business Logic: The membership is checked in the database; a seminary the person is not linked to answers Forbidden.
        /// Repository Interaction: GetAccountByIdAsync, GetAccessAsync, GetMembershipsAsync, GetMenuAsync, RecordSignInAsync.
        /// Response Details: Success with a SignInResult; UnAuthorized; Forbidden; InternalServerError.
        /// </remarks>
        /// <param name="input">The seminary to enter.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        Task<ResultArgs> ChooseSeminaryAsync(ChooseSeminaryDTO input);

        #endregion POST Methods
    }
}
