namespace CatholicConnect.JobPortal.Application.Contracts.Authentication
{
    /// <summary>
    /// The Job Portal sign-in: CFR launch, the session, the accounts of the person's e-mail and the account switch.
    /// </summary>
    public interface IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in account, re-read from the database.
        /// </summary>
        /// <returns>ResultArgs with the AccountResult, or UnAuthorized when the account is no longer active.</returns>
        Task<ResultArgs> GetSessionAsync();

        /// <summary>
        /// Returns the active accounts of the signed-in person's e-mail: all of them for a CFR launch session, only the own account for a password session.
        /// </summary>
        /// <returns>ResultArgs with the list of AccountResult, or UnAuthorized when the account is no longer active.</returns>
        Task<ResultArgs> GetAccountsAsync();

        /// <summary>
        /// Checks that the signed-in account is still an active Poster of a diocese, parish or organization.
        /// </summary>
        /// <returns>ResultArgs with Success, UnAuthorized for an account that is no longer active, or Forbidden for an account that is not a Poster.</returns>
        Task<ResultArgs> CheckPosterAccessAsync();

        /// <summary>
        /// Checks that the signed-in account is still an active Job Seeker (phase JP3, decision D3-1).
        /// </summary>
        /// <returns>ResultArgs with Success, UnAuthorized for an account that is no longer active, or Forbidden for an account that is not a Job Seeker.</returns>
        Task<ResultArgs> CheckSeekerAccessAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a person in from the CFR app hub with a one-time launch code.
        /// </summary>
        /// <param name="input">The launch code.</param>
        /// <returns>ResultArgs with a LaunchSignInResult, or the refusal.</returns>
        Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input);

        /// <summary>
        /// Issues a token for another account of the signed-in person's e-mail (a password session may choose only its own account); the sign-in method is kept.
        /// </summary>
        /// <param name="input">The account chosen.</param>
        /// <returns>ResultArgs with a SignInResult, or the refusal.</returns>
        Task<ResultArgs> ChooseAccountAsync(ChooseAccountDTO input);

        /// <summary>
        /// Signs a person in with the e-mail and the password of the parish site (dbo.UserDetails, phase JP0b), into that user's own account only.
        /// </summary>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>ResultArgs with a PasswordSignInResult, or UnAuthorized with one text for every refusal.</returns>
        Task<ResultArgs> SignInAsync(PasswordSignInDTO input);

        /// <summary>
        /// Starts a password reset for an e-mail; the answer is the same neutral text in every case.
        /// </summary>
        /// <param name="input">The e-mail.</param>
        /// <returns>ResultArgs with the neutral answer.</returns>
        Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input);

        /// <summary>
        /// Sets a new password with a reset token.
        /// </summary>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input);

        #endregion POST Methods
    }
}
