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
        /// Returns the active accounts of the signed-in person's e-mail.
        /// </summary>
        /// <returns>ResultArgs with the list of AccountResult, or UnAuthorized when the account is no longer active.</returns>
        Task<ResultArgs> GetAccountsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a person in from the CFR app hub with a one-time launch code.
        /// </summary>
        /// <param name="input">The launch code.</param>
        /// <returns>ResultArgs with a LaunchSignInResult, or the refusal.</returns>
        Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input);

        /// <summary>
        /// Issues a token for another account of the signed-in person's e-mail.
        /// </summary>
        /// <param name="input">The account chosen.</param>
        /// <returns>ResultArgs with a SignInResult, or the refusal.</returns>
        Task<ResultArgs> ChooseAccountAsync(ChooseAccountDTO input);

        #endregion POST Methods
    }
}
