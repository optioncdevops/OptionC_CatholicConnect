namespace CatholicConnect.Institution.Application.Contracts.Authentication
{
    /// <summary>
    /// Issues the access tokens of the Institution portal (the default scheme of the Institution API, whose JWTSetting:Audience ends with ".Institution"). The implementation,
    /// JwtTokenGenerator, lives in the Institution API project because it reads the shared JWTSetting of CatholicConnect.Core.
    /// </summary>
    public interface IJwtTokenGenerator
    {
        /// <summary>
        /// Signs an Institution portal access token.
        /// </summary>
        /// <remarks>
        /// Purpose: The bearer token of the portal; no staff or congregation endpoint accepts it (another audience).
        /// Request Flow: AuthenticationService.StartSessionAsync() -> IJwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the account and the institution.
        /// Business Logic: Claims UserId, UserName, Email, FirstName, LastName, InstitutionId (0 = the choice token) and PortalRole (0 = the choice token); no RoleId, DioceseId,
        /// ParishId or CongregationId. The choice token lives InstitutionPortal:ChoiceTokenMinutes (short), a token of one institution JWTSetting:AccessTokenMinutes.
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time in UTC.
        /// </remarks>
        /// <param name="user">The signed-in account and its institution.</param>
        /// <returns>The signed token and its expiry.</returns>
        TokenResult CreateToken(SessionUserResult user);
    }
}
