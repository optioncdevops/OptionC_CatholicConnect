namespace CatholicConnect.EDCommon.Application.Contracts.CfrSync
{
    /// <summary>
    /// Client of CFR.Sync shared by the Event and Donor microservices.
    /// Service Responsibility:
    /// - Signs in to CFR.Sync with this product's client credentials and sends one authenticated JSON request.
    /// </summary>
    public interface ICfrSyncClient
    {
        /// <summary>
        /// Gets a value indicating whether the CFR.Sync base URL and client credentials are configured.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Sends one authenticated JSON request to CFR.Sync.
        /// </summary>
        /// <remarks>
        /// Purpose: Push an organization or a user to CFR.Sync.
        /// Request Flow: ICfrSyncService.SyncOrganizationAsync() -> ICfrSyncClient.SendAsync() -> CFR.Sync.
        /// Validation Details: Throws InvalidOperationException when CFR.Sync is not configured or its sign-in fails.
        /// Business Logic: Signs in when there is no usable token; on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: None.
        /// Response Details: The status code, the reported outcome and, for a refused request, the start of the body; a non-2xx answer is returned, not thrown.
        /// </remarks>
        /// <param name="method">The HTTP method.</param>
        /// <param name="pathAndQuery">The path below the base URL, with its query string.</param>
        /// <param name="payload">The body, serialized as JSON.</param>
        /// <returns>The answer of CFR.Sync.</returns>
        Task<CfrSyncHttpResult> SendAsync(HttpMethod method, string pathAndQuery, object payload);
    }
}
