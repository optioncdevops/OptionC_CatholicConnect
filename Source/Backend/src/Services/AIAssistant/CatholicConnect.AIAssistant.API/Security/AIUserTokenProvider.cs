namespace CatholicConnect.AIAssistant.API.Security
{
    /// <summary>
    /// Implementation of IAIUserTokenProvider: reads the bearer token from the Authorization header of the CURRENT request, the one the signed-in user sent to this service. The token is handed to the portal API client for one
    /// approved change and is never stored, logged or put in a payload; the same token the JWT scheme already validated for this request is the only one used.
    /// </summary>
    public class AIUserTokenProvider(IHttpContextAccessor httpContextAccessor): IAIUserTokenProvider
    {
        /// <summary>The scheme name of the Authorization header value.</summary>
        public const string BearerScheme = "Bearer";

        #region GET Methods

        /// <summary>
        /// Returns the bearer token of the current request.
        /// </summary>
        /// <remarks>
        /// Purpose: Let an approved change go to the portal API with the user's own rights.
        /// Request Flow: AIPortalApiClient.SendAsync() -> AIUserTokenProvider.GetBearerToken().
        /// Validation Details: The header must be "Bearer" followed by one token; anything else gives null.
        /// Business Logic: None; the request was already authenticated by the JWT bearer scheme.
        /// Repository Interaction: None.
        /// Response Details: The token text, or null when there is no HTTP request or no bearer token.
        /// </remarks>
        /// <returns>The token text; null when the request carries no bearer token.</returns>
        public string? GetBearerToken()
        {
            string? header = httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(header))
            {
                return null;
            }

            string[] parts = header.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 2 && parts[0].Equals(BearerScheme, StringComparison.OrdinalIgnoreCase) ? parts[1] : null;
        }

        #endregion GET Methods
    }
}
