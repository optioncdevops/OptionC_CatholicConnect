namespace CatholicConnect.ParishAcutis.Application.Contracts.Authentication
{
    /// <summary>
    /// Issues the access tokens of the Acutis portal (decision D-A5 of Doc/Migration/ParishAcutis/README.md: the ParishAcutis service issues
    /// the JWT of Acutis users). The implementation, JwtTokenGenerator, lives in the ParishAcutis API project because it reads the shared
    /// JWTSetting of CatholicConnect.Core, which the Application project cannot see.
    /// </summary>
    public interface IJwtTokenGenerator
    {
        /// <summary>
        /// Signs an access token for a signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The token the client sends as the bearer token to every service.
        /// Request Flow: AuthenticationService.SignInAsync() -> IJwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password and the state.
        /// Business Logic: The claims are the Constant.SessionField names (UserId, UserName, Email, FirstName, LastName, RoleId),
        /// signed with the shared JWTSetting key, issuer and audience, valid for JWTSetting.AccessTokenMinutes. An Acutis account has no diocese claim.
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time in UTC.
        /// </remarks>
        /// <param name="account">The account and the role the session works with.</param>
        /// <returns>The signed token and its expiry.</returns>
        TokenResult CreateToken(AccountBaseResult account);
    }
}
