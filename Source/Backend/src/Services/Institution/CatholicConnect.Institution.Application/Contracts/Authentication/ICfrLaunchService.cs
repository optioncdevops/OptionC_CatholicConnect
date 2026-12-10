namespace CatholicConnect.Institution.Application.Contracts.Authentication
{
    /// <summary>
    /// The sign-in of the Institution portal from the CFR app hub (decision IN19): CFR proves the e-mail, the launch names the institution the person clicked.
    /// </summary>
    public interface ICfrLaunchService
    {
        #region POST Methods

        /// <summary>
        /// Signs an Institution portal account in from a CFR launch.
        /// </summary>
        /// <param name="input">The one-time launch code, the entity-type hint and the institution of the launch.</param>
        /// <returns>ResultArgs containing a LaunchSignInResult.</returns>
        Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input);

        #endregion POST Methods
    }
}
