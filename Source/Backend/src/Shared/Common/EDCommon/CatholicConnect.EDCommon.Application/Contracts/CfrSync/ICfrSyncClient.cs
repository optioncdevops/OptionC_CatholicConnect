namespace CatholicConnect.EDCommon.Application.Contracts.CfrSync
{
    /// <summary>
    /// Client of CFR.Sync shared by the Event and Donor microservices.
    /// Service Responsibility:
    /// - Signs in to CFR.Sync with the client of a product (Event or Donor, settings CfrSync:Event / CfrSync:Donor) and sends one authenticated JSON request.
    /// </summary>
    public interface ICfrSyncClient
    {
        /// <summary>
        /// Gets a value indicating whether the CFR.Sync base URL and the clients of both products (Event and Donor) are configured.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Tells whether the CFR.Sync base URL and the client of one product are configured.
        /// </summary>
        /// <remarks>
        /// Purpose: Check only the products an organisation has enabled before a push.
        /// Request Flow: ICfrSyncService -> ICfrSyncClient.IsConfiguredFor().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Service Interaction: None.
        /// Response Details: True when the base URL, the client id and the client secret of the product are set.
        /// </remarks>
        /// <param name="product">The CFR product.</param>
        /// <returns>True when the product can be pushed to.</returns>
        bool IsConfiguredFor(EDApp product);

        /// <summary>
        /// Sends one authenticated JSON request to CFR.Sync.
        /// </summary>
        /// <remarks>
        /// Purpose: Push an organization or a user to CFR.Sync.
        /// Request Flow: ICfrSyncService.SyncOrganizationAsync() -> ICfrSyncClient.SendAsync() -> CFR.Sync.
        /// Validation Details: Throws InvalidOperationException when CFR.Sync is not configured or its sign-in fails.
        /// Business Logic: Signs in with the product's client when there is no usable token (one token per client); on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: None.
        /// Response Details: The status code, the reported outcome and, for a refused request, the start of the body; a non-2xx answer is returned, not thrown.
        /// </remarks>
        /// <param name="product">The CFR product the request is sent to (its client is used).</param>
        /// <param name="method">The HTTP method.</param>
        /// <param name="pathAndQuery">The path below the base URL, with its query string.</param>
        /// <param name="payload">The body, serialized as JSON.</param>
        /// <returns>The answer of CFR.Sync.</returns>
        Task<CfrSyncHttpResult> SendAsync(EDApp product, HttpMethod method, string pathAndQuery, object payload);
    }
}
