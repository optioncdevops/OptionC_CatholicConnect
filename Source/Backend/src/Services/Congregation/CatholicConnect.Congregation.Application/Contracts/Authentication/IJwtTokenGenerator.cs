namespace CatholicConnect.Congregation.Application.Contracts.Authentication
{
    /// <summary>
    /// Issues the access tokens of the Congregation portal (the default scheme of the Congregation API, whose JWTSetting:Audience ends with ".Congregation"; RC10, which replaced decision RC16). The implementation,
    /// JwtTokenGenerator, lives in the Congregation API project because it reads the shared JWTSetting of CatholicConnect.Core.
    /// </summary>
    public interface IJwtTokenGenerator
    {
        /// <summary>
        /// Signs a Congregation portal access token.
        /// </summary>
        /// <remarks>
        /// Purpose: The bearer token of the portal; no staff endpoint of any service accepts it (another audience).
        /// Request Flow: AuthenticationService.SignInAsync() -> IJwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password and the state.
        /// Business Logic: Claims UserId, UserName, Email, FirstName, LastName, CongregationId, ProvinceId, HouseId, PortalRole (no RoleId, DioceseId or ParishId).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time in UTC.
        /// </remarks>
        /// <param name="account">The signed-in account.</param>
        /// <returns>The signed token and its expiry.</returns>
        TokenResult CreateToken(AccountResult account);
    }
}
