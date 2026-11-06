namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// Signs in to a remote HTTP service and caches the bearer token until shortly before it expires, so the sign-in is
    /// not repeated on every outgoing call. Used by the services that call external APIs.
    /// </summary>
    public interface IHttpBearerTokenCache
    {
        /// <summary>
        /// Gets a bearer token for the remote service: the cached one when it is still valid, otherwise a new one.
        /// </summary>
        /// <param name="client">HTTP client used for the sign-in request.</param>
        /// <param name="request">Where and how to sign in, and what to do on failure.</param>
        /// <param name="cancellationToken">Cancels the sign-in.</param>
        /// <returns>The token, or the request's fallback token when no sign-in is possible or it fails without throwing.</returns>
        /// <exception cref="InvalidOperationException">The sign-in failed and <see cref="BearerTokenRequest.ThrowOnFailure"/> is true.</exception>
        Task<string> GetTokenAsync(HttpClient client, BearerTokenRequest request, CancellationToken cancellationToken = default);
    }
}
