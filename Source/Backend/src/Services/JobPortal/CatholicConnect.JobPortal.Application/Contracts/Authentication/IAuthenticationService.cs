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
        /// Returns the active accounts of the signed-in person's e-mail: all of them for a CFR launch session, only the own account otherwise.
        /// </summary>
        /// <returns>ResultArgs with the list of AccountResult, or UnAuthorized when the account is no longer active.</returns>
        Task<ResultArgs> GetAccountsAsync();

        /// <summary>
        /// Checks that the signed-in account is still an active Poster of a diocese, parish or school.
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
        /// Issues a token for another account of the signed-in person (a token without the CFR launch claim may choose only its own account).
        /// </summary>
        /// <param name="input">The account chosen.</param>
        /// <returns>ResultArgs with a SignInResult, or the refusal.</returns>
        Task<ResultArgs> ChooseAccountAsync(ChooseAccountDTO input);

        #endregion POST Methods
    }
}
