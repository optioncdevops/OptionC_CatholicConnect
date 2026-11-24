namespace CatholicConnect.Diocese.Application.Contracts.Authentication
{
    /// <summary>
    /// Business-logic contract of the sign-in from the CFR app hub in the Diocese microservice.
    /// Service Responsibility:
    /// - Turns the one-time code CFR put in the launch URL into a Diocese portal session, trusting only what CFR proves (the e-mail and the diocese the person chose).
    /// </summary>
    public interface ICfrLaunchService
    {
        /// <summary>
        /// Signs a Diocese user in from the CFR app hub.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page (/sso/authorization?code=...).
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> CfrLaunchService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync() and IAuthenticationRepository.
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR proves the e-mail and the diocese the person chose by exchanging the one-time code; the browser sends neither. The account is found by that e-mail and diocese id, with no password.
        /// Repository Interaction: Calls IAuthenticationRepository.FindLaunchUserIdAsync() and GetAccountByIdAsync().
        /// Response Details: Success with a LaunchSignInResult; UnAuthorized (CFR refused the code); Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The one-time launch code and the optional entity-type hint.</param>
        /// <returns>ResultArgs containing the session, the token and the CFR App Switcher values.</returns>
        Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input);
    }
}
