namespace CatholicConnect.Parish.Application.Contracts.Authentication
{
    /// <summary>
    /// Issues the access tokens of the Parish portal (decision P1 of Doc/Migration/ParishPortal/README.md: the Parish service issues
    /// the JWT of parish users). The implementation, JwtTokenGenerator, lives in the Parish API project because it reads the shared
    /// JWTSetting of CatholicConnect.Core, which the Application project cannot see.
    /// </summary>
    public interface IJwtTokenGenerator
    {
        /// <summary>
        /// Signs an access token for a signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The token the client sends as the bearer token to every service.
        /// Request Flow: AuthenticationService.SignInAsync() / SwitchRoleAsync() -> IJwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password, the state and the role.
        /// Business Logic: The claims are the Constant.SessionField names (UserId, UserName, Email, FirstName, LastName, RoleId, DioceseId, ParishId),
        /// signed with the shared JWTSetting key, issuer and audience, valid for JWTSetting.AccessTokenMinutes.
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time in UTC.
        /// </remarks>
        /// <param name="account">The account and the role the session works with.</param>
        /// <returns>The signed token and its expiry.</returns>
        TokenResult CreateToken(AccountBaseResult account);
    }
}
