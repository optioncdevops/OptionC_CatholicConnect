namespace CatholicConnect.AIAssistant.Application.Contracts.AIAction
{
    /// <summary>
    /// The only way the assistant calls a portal: one request (a POST or a PUT that makes an approved change, or a GET that reads at proposal time to resolve names) to the fixed route of a catalog action on the fixed address of
    /// the portal of the token, carrying the user's OWN bearer token, so the portal API validates, checks the user's rights, scopes by the token and writes its audit exactly as when the user saves on the screen.
    /// </summary>
    public interface IAIPortalApiClient
    {
        #region GET Methods

        /// <summary>
        /// Reads data from the portal API (a GET with a fixed route and a query) and turns the resultData of its envelope into the expected shape.
        /// </summary>
        /// <typeparam name="T">The shape of the resultData.</typeparam>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="route">The fixed route from the catalog.</param>
        /// <param name="query">The query values; each is encoded onto the address.</param>
        /// <returns>What the portal answered; Value is set only for a 2xx answer with data of that shape.</returns>
        Task<AIPortalReadResponse<T>> GetAsync<T>(string portal, string route, IReadOnlyList<KeyValuePair<string, string>> query)
            where T : class;

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends one request to the portal API and reads its ResultArgs envelope.
        /// </summary>
        /// <param name="request">The portal, the fixed route of the catalog action, the method, the JSON body (or the query of a GET).</param>
        /// <returns>What the portal answered; Answered is false when it gave no usable answer (no address, no token, a timeout, a refused connection).</returns>
        Task<AIPortalApiResponse> SendAsync(AIPortalApiRequest request);

        #endregion POST Methods
    }
}
