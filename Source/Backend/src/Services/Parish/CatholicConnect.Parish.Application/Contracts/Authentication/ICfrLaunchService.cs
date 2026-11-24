namespace CatholicConnect.Parish.Application.Contracts.Authentication
{
    /// <summary>
    /// Business-logic contract of the sign-in from the CFR app hub in the Parish microservice.
    /// Service Responsibility:
    /// - Turns the one-time code CFR put in the launch URL into a Parish portal session, trusting only what CFR proves (the e-mail and the parish the person chose).
    /// </summary>
    public interface ICfrLaunchService
    {
        /// <summary>
        /// Signs a Parish user in from the CFR app hub.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page (/sso/authorization?code=...).
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> CfrLaunchService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync() and IAuthenticationRepository.
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR proves the e-mail and the parish the person chose by exchanging the one-time code; the browser sends neither. The account is found by that e-mail and parish id, with no password. A launch the URL names as a diocese is sent on to the Diocese app before the code is spent.
        /// Repository Interaction: Calls IAuthenticationRepository.FindLaunchUserIdAsync() and GetAccountByIdAsync().
        /// Response Details: Success with a LaunchSignInResult; UnAuthorized (CFR refused the code); Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The one-time launch code and the optional entity-type hint.</param>
        /// <returns>ResultArgs containing the session, the token and the CFR App Switcher values.</returns>
        Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input);
    }
}
