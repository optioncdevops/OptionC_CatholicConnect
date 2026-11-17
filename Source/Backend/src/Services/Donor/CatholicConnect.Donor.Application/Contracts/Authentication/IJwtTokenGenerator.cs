namespace CatholicConnect.Donor.Application.Contracts.Authentication
{
    /// <summary>
    /// Issues the access tokens of the Donor app (the Donor service issues the JWT of donor-app users, as the Parish service does for parish
    /// users). The implementation, JwtTokenGenerator, lives in the Donor API project because it reads the shared JWTSetting of
    /// CatholicConnect.Core, which the Application project cannot see.
    /// </summary>
    public interface IJwtTokenGenerator
    {
        /// <summary>
        /// Signs an access token for a signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The token the client sends as the bearer token to the Donor API.
        /// Request Flow: AuthenticationService.SignInAsync() / SelectOrganizationAsync() / SwitchRoleAsync() -> IJwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password, the state, the role and the organisation.
        /// Business Logic: The claims are the Constant.SessionField names (UserId, UserName, Email, FirstName, LastName, RoleId, OrganizationId),
        /// signed with the shared JWTSetting key, issuer and audience, valid for JWTSetting.AccessTokenMinutes.
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time in UTC.
        /// </remarks>
        /// <param name="account">The account, the role and the organisation the session works with.</param>
        /// <returns>The signed token and its expiry.</returns>
        TokenResult CreateToken(AccountBaseResult account);
    }
}
