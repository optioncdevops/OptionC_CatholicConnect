namespace CatholicConnect.Seminary.Application.Contracts.Authentication
{
    /// <summary>
    /// Issues the access tokens of the Seminary Portal (audience JWTSetting:Audience ending with ".Seminary": no other service accepts them). The implementation, JwtTokenGenerator,
    /// lives in the Seminary API project because it reads the shared JWTSetting of CatholicConnect.Core.
    /// </summary>
    public interface IJwtTokenGenerator
    {
        /// <summary>
        /// Signs a Seminary Portal access token.
        /// </summary>
        /// <remarks>
        /// Purpose: The bearer token of the portal.
        /// Request Flow: AuthenticationService.SignInAsync() / ChooseSeminaryAsync() -> IJwtTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password, the account state and the membership.
        /// Business Logic: Claims UserId, UserName, Email, FirstName, LastName, SeminaryId, StaffId, SeminarianId, PortalRole (no RoleId, DioceseId or ParishId).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry time in UTC.
        /// </remarks>
        /// <param name="user">The signed-in person in the entered seminary (SeminaryId 0 before a choice).</param>
        /// <returns>The signed token and its expiry.</returns>
        TokenResult CreateToken(SessionUserResult user);
    }
}
