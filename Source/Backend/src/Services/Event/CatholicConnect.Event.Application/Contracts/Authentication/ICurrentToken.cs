namespace CatholicConnect.Event.Application.Contracts.Authentication
{
    /// <summary>
    /// The access token of the current request, as the Application layer needs it for Sign Out (QA D68): its id (jti claim) and its expiry time.
    /// The API implements it from the validated claims, so the Application layer does not depend on ASP.NET.
    /// </summary>
    public interface ICurrentToken
    {
        /// <summary>Gets the jti claim of the token; empty when the request has none (a token issued before the claim existed).</summary>
        string TokenId { get; }

        /// <summary>Gets the expiry time of the token (UTC); the minimum date when the request has none.</summary>
        DateTime ExpiresAtUtc { get; }
    }
}
