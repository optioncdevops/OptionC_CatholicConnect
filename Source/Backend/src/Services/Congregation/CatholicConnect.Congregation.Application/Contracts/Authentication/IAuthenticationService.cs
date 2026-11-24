namespace CatholicConnect.Congregation.Application.Contracts.Authentication
{
    /// <summary>
    /// The sign-in, profile, password change, forgot / reset password and the access check of the Congregation portal.
    /// </summary>
    public interface IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in account (the same object as the sign-in answer's user).
        /// </summary>
        /// <returns>ResultArgs containing a AccountResult.</returns>
        Task<ResultArgs> GetProfileAsync();

        /// <summary>
        /// Returns the session of the signed-in account: the user, its one role and the menu of that role.
        /// </summary>
        /// <returns>ResultArgs containing a SessionResult.</returns>
        Task<ResultArgs> GetSessionAsync();

        /// <summary>
        /// Checks, fresh from the database, that the signed-in account may use a menu feature (active account, token still matching, Provincial-only actions, the role's right).
        /// </summary>
        /// <param name="access">The feature of the action, whether it changes data and whether only a Provincial may run it.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a congregation account in and issues the Congregation token.
        /// </summary>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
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
}
