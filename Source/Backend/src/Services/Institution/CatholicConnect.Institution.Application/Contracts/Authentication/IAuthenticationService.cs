namespace CatholicConnect.Institution.Application.Contracts.Authentication
{
    /// <summary>
    /// The sign-in, the institution choice (IN19), the session, the password change, the forgot / set password flow and the access check of the Institution portal.
    /// </summary>
    public interface IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in account in the institution of its token: the user, its role and its menu.
        /// </summary>
        /// <returns>ResultArgs containing a SessionResult.</returns>
        Task<ResultArgs> GetSessionAsync();

        /// <summary>
        /// Returns the institutions the signed-in account may open (Choose Your Institution).
        /// </summary>
        /// <returns>ResultArgs containing the list of InstitutionOptionResult.</returns>
        Task<ResultArgs> GetInstitutionsAsync();

        /// <summary>
        /// Checks, fresh from the database, that the signed-in account may use a menu feature in the institution of its token.
        /// </summary>
        /// <param name="access">The feature of the action and whether it changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs an account in with e-mail and password and starts its session.
        /// </summary>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        Task<ResultArgs> SignInAsync(SignInDTO input);

        /// <summary>
        /// Issues the token of the institution the signed-in account chose on Choose Your Institution.
        /// </summary>
        /// <param name="input">The chosen institution.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        Task<ResultArgs> SelectInstitutionAsync(SelectInstitutionDTO input);

        /// <summary>
        /// Starts the session of an account whose identity is proven (password, CFR launch or a valid token): the institution named, the only institution, or the choice token.
        /// </summary>
        /// <param name="input">The account and the institution to open (0 = choose automatically).</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        Task<ResultArgs> StartSessionAsync(SessionStartDTO input);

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
        /// Sets a password with an invitation or forgot-password token.
        /// </summary>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetPasswordAsync(SetPasswordDTO input);

        #endregion POST Methods
    }
}
