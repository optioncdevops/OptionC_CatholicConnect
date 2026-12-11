namespace CatholicConnect.JobPortal.Application.Contracts.Authentication
{
    /// <summary>
    /// Issues the Job Portal access token (audience CatholicConnect.JobPortal, decision JP-D8).
    /// </summary>
    public interface IJwtTokenGenerator
    {
        /// <summary>
        /// Creates a signed token for a Job Portal account that ends with the session the account belongs to (SessionStartedAt plus the token lifetime).
        /// </summary>
        /// <param name="account">The account the token is issued for.</param>
        /// <param name="method">How the session was opened; written to the SignInMethod claim, it decides which accounts the session may switch to.</param>
        /// <returns>The token and when it expires, or null when the session has no start or has ended.</returns>
        TokenResult? CreateToken(AccountResult account, JobPortalSignInMethod method);
    }
}
