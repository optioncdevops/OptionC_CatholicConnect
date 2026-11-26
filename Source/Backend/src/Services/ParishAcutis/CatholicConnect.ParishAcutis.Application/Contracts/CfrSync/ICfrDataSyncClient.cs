namespace CatholicConnect.ParishAcutis.Application.Contracts.CfrSync
{
    /// <summary>
    /// Typed client of the CFR DataSync API for the ParishAcutis microservice (a copy of the client of the Event and Donor services, kept here so that the services stay independent).
    /// Service Responsibility:
    /// - Signs in with the CFR identity of the kind being synced (CfrSync:Diocese or CfrSync:Parish, the bearer token cache is keyed per identity), retries once on 401 with a forced sign-in and
    ///   reports every answer, a non-2xx one included, as a result object; it never logs or returns a credential. Both identities must belong to the same CFR product.
    /// </summary>
    public interface ICfrDataSyncClient
    {
        /// <summary>
        /// Tells whether the CFR base URL and the client id and client secret of a kind are all configured.
        /// </summary>
        /// <param name="kind">The kind of page.</param>
        /// <returns>True when the kind can sign in to CFR.</returns>
        bool IsConfigured(CfrSyncKind kind);

        /// <summary>
        /// Sends one authenticated JSON request to the CFR DataSync API.
        /// </summary>
        /// <remarks>
        /// Purpose: The one place a request to CFR is made.
        /// Request Flow: ICfrDataSyncClient.UpsertDioceseAsync(), UpsertParishAsync() or UpsertUserAsync() -> ICfrDataSyncClient.SendAsync() -> CFR.
        /// Validation Details: Throws InvalidOperationException when the kind is not configured or its sign-in fails.
        /// Business Logic: Signs in with the identity of the request's kind when there is no usable token; on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: Calls IHttpBearerTokenCache.GetTokenAsync().
        /// Response Details: The status code, the outcome (Created, Updated, NoChange) of a 2xx answer, and for a refusal its error code and the start of its body; a non-2xx answer is returned, not thrown.
        /// </remarks>
        /// <param name="request">The kind, the method, the path and the body.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up or the batch deadline passes; the request to CFR is then abandoned.</param>
        /// <returns>The answer of CFR.</returns>
        /// <exception cref="InvalidOperationException">The kind is not configured, or the sign-in was refused.</exception>
        Task<CfrDataSyncHttpResult> SendAsync(CfrDataSyncRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates or updates a diocese in CFR, signed in with the Diocese identity.
        /// </summary>
        /// <remarks>
        /// Purpose: Push a diocese.
        /// Request Flow: ICfrPushService.PushRowAsync() -> ICfrDataSyncClient.UpsertDioceseAsync() -> POST Dioceses/UpsertDiocese.
        /// Validation Details: As SendAsync.
        /// Business Logic: 201 Created, or 200 Updated / NoChange.
        /// Service Interaction: Calls ICfrDataSyncClient.SendAsync().
        /// Response Details: The answer of CFR.
        /// </remarks>
        /// <param name="body">The diocese.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up or the batch deadline passes; the request to CFR is then abandoned.</param>
        /// <returns>The answer of CFR.</returns>
        Task<CfrDataSyncHttpResult> UpsertDioceseAsync(CfrDioceseUpsertDTO body, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates or updates a parish or a mission parish in CFR, signed in with the Parish identity.
        /// </summary>
        /// <remarks>
        /// Purpose: Push a parish.
        /// Request Flow: ICfrPushService.PushRowAsync() -> ICfrDataSyncClient.UpsertParishAsync() -> POST Parishes/UpsertParish.
        /// Validation Details: As SendAsync.
        /// Business Logic: 422 DIOCESE_NOT_ONBOARDED when the diocese was not pushed yet by the same CFR product, 422 MAIN_PARISH_INVALID for a mission whose main parish is unknown.
        /// Service Interaction: Calls ICfrDataSyncClient.SendAsync().
        /// Response Details: The answer of CFR.
        /// </remarks>
        /// <param name="body">The parish.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up or the batch deadline passes; the request to CFR is then abandoned.</param>
        /// <returns>The answer of CFR.</returns>
        Task<CfrDataSyncHttpResult> UpsertParishAsync(CfrParishUpsertDTO body, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a user of a diocese or a parish in CFR (idempotent), signed in with the identity of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Push a user with his password.
        /// Request Flow: ICfrPushService.PushRowAsync() -> ICfrDataSyncClient.UpsertUserAsync() -> POST Users/CreateUser.
        /// Validation Details: As SendAsync.
        /// Business Logic: A user who already has the membership answers 200 Updated or NoChange.
        /// Service Interaction: Calls ICfrDataSyncClient.SendAsync().
        /// Response Details: The answer of CFR.
        /// </remarks>
        /// <param name="kind">The kind whose identity signs in: Diocese for a diocese user, Parish for a parish user.</param>
        /// <param name="body">The user, with his password.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up or the batch deadline passes; the request to CFR is then abandoned.</param>
        /// <returns>The answer of CFR.</returns>
        Task<CfrDataSyncHttpResult> UpsertUserAsync(CfrSyncKind kind, CfrUserUpsertDTO body, CancellationToken cancellationToken = default);
    }
}
