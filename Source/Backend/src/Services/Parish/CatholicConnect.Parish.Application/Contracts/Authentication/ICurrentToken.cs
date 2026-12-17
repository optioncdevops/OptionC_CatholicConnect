namespace CatholicConnect.Parish.Application.Contracts.Authentication
{
    /// <summary>
    /// The access token of the current request, as the Application layer needs it for Sign Out: its id (jti claim) and its expiry time.
    /// The API implements it from the validated token, so the Application layer does not depend on the token library.
    /// </summary>
    public interface ICurrentToken
    {
        /// <summary>Gets the jti claim of the token; empty when the request has none (a token issued before the claim existed).</summary>
        string TokenId { get; }

        /// <summary>Gets the expiry time of the token (UTC); the minimum date when the request has none.</summary>
        DateTime ExpiresAtUtc { get; }
    }
}
