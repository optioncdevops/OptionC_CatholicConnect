namespace CatholicConnect.AIAssistant.Application.Contracts.AIAction
{
    /// <summary>
    /// Gives the bearer token of the CURRENT request, the one the signed-in user sent to this service. It is forwarded to the portal API on an approved change and is never stored, logged or put in a payload.
    /// </summary>
    public interface IAIUserTokenProvider
    {
        #region GET Methods

        /// <summary>
        /// Returns the bearer token of the current request.
        /// </summary>
        /// <returns>The token text; null when the request carries no bearer token.</returns>
        string? GetBearerToken();

        #endregion GET Methods
    }
}
