namespace CatholicConnect.ParishAcutis.Application.Services.CfrSync
{
    /// <summary>
    /// Calls the CFR DataSync API with the CFR identity of the kind being synced (the "CfrSync" configuration section: CfrSync:Diocese and CfrSync:Parish). Registered as a singleton, so the
    /// access tokens are shared by every request of the host; the token cache keys a token by the sign-in URL and a hash of the credentials, so each identity has its own token.
    /// Both identities must belong to the same CFR product: every call is scoped to the product of its ApiClient, and a parish can only be linked to a diocese that the same product synced.
    /// Service Responsibility:
    /// - Signs in through IHttpBearerTokenCache, keeps the token until shortly before it expires, retries once on 401, and reports every answer as a CfrDataSyncHttpResult;
    ///   the client secret, the token and the request body are never logged and never returned.
    /// </summary>
    public sealed class CfrDataSyncClient(IHttpClientFactory httpClientFactory, IHttpBearerTokenCache tokenCache, IOptions<CfrDataSyncSetting> options): ICfrDataSyncClient
    {
        /// <summary>
        /// Tells whether the CFR base URL and the client id and client secret of a kind are all configured.
        /// </summary>
        /// <param name="kind">The kind of page.</param>
        /// <returns>True when the kind can sign in to CFR.</returns>
        public bool IsConfigured(CfrSyncKind kind)
        {
            return options.Value.IsConfigured(kind);
        }

        #region POST Methods

        /// <summary>
        /// Sends one authenticated JSON request to the CFR DataSync API.
        /// </summary>
        /// <remarks>
        /// Purpose: The one place a request to CFR is made.
        /// Request Flow: CfrDataSyncClient.UpsertDioceseAsync(), UpsertParishAsync() or UpsertUserAsync() -> CfrDataSyncClient.SendAsync() -> CFR.
        /// Validation Details: Throws InvalidOperationException when the kind is not configured or its sign-in fails.
        /// Business Logic: Signs in with the identity of the request's kind when there is no usable token; on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: Calls IHttpBearerTokenCache.GetTokenAsync().
        /// Response Details: The status code, the outcome (Created, Updated, NoChange) of a 2xx answer, and for a refusal its error code and the start of its body; a non-2xx answer is returned, not thrown.
        /// </remarks>
        /// <param name="request">The kind, the method, the path and the body.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up or the batch deadline passes; the request to CFR is then abandoned.</param>
        /// <returns>The answer of CFR.</returns>
        /// <exception cref="InvalidOperationException">The kind is not configured, or the sign-in was refused.</exception>
        public async Task<CfrDataSyncHttpResult> SendAsync(CfrDataSyncRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var settings = options.Value;
            if (!settings.IsConfigured(request.Kind))
            {
                throw new InvalidOperationException(ParishAcutisMessages.CfrSyncNotConfigured);
            }

            var identity = settings.IdentityOf(request.Kind);
            var client = httpClientFactory.CreateClient(CfrSyncConstants.HttpClientName);
            var signIn = new BearerTokenRequest
            {
                TokenUrl = settings.BaseUrl + CfrSyncConstants.LoginPath,
                Credentials = new Dictionary<string, string> { ["clientId"] = identity.ClientId, ["clientSecret"] = identity.ClientSecret },
                ThrowOnFailure = true
            };
            string body = JsonSerializer.Serialize(request.Payload, request.Payload.GetType());
            for (int attempt = 0; ; attempt++)
            {
                signIn.ForceRefresh = attempt > 0;
                string token = await tokenCache.GetTokenAsync(client, signIn, cancellationToken);
                using var message = new HttpRequestMessage(request.Method, settings.BaseUrl + request.Path) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await client.SendAsync(message, cancellationToken);
                if (attempt == 0 && response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    continue;
                }

                string text = await response.Content.ReadAsStringAsync(cancellationToken);
                var result = new CfrDataSyncHttpResult { Success = response.IsSuccessStatusCode, StatusCode = (int)response.StatusCode };
                _ = CommonMethods.TryDeserializeObject<CfrDataSyncAnswer>(text, out var answer);
                if (result.Success)
                {
                    result.Outcome = answer?.ResultData?.Outcome;
                }
                else
                {
                    result.ErrorCode = answer?.Errors?.FirstOrDefault(error => string.Equals(error.Field, CfrSyncConstants.ErrorCodeField, StringComparison.OrdinalIgnoreCase))?.Message;
                    result.ErrorBody = text.Length <= CfrSyncLimits.ErrorBodyMaxLength ? text : text[..CfrSyncLimits.ErrorBodyMaxLength];
                }

                return result;
            }
        }

        /// <summary>
        /// Creates or updates a diocese in CFR, signed in with the Diocese identity.
        /// </summary>
        /// <remarks>
        /// Purpose: Push a diocese.
        /// Request Flow: CfrPushService.PushRowAsync() -> CfrDataSyncClient.UpsertDioceseAsync() -> POST Dioceses/UpsertDiocese.
        /// Validation Details: As SendAsync.
        /// Business Logic: 201 Created, or 200 Updated / NoChange.
        /// Service Interaction: Calls CfrDataSyncClient.SendAsync().
        /// Response Details: The answer of CFR.
        /// </remarks>
        /// <param name="body">The diocese.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up or the batch deadline passes; the request to CFR is then abandoned.</param>
        /// <returns>The answer of CFR.</returns>
        public async Task<CfrDataSyncHttpResult> UpsertDioceseAsync(CfrDioceseUpsertDTO body, CancellationToken cancellationToken = default)
        {
            return await SendAsync(new CfrDataSyncRequest { Kind = CfrSyncKind.Diocese, Method = HttpMethod.Post, Path = CfrSyncConstants.UpsertDiocesePath, Payload = body }, cancellationToken);
        }

        /// <summary>
        /// Creates or updates a parish or a mission parish in CFR, signed in with the Parish identity.
        /// </summary>
        /// <remarks>
        /// Purpose: Push a parish.
        /// Request Flow: CfrPushService.PushRowAsync() -> CfrDataSyncClient.UpsertParishAsync() -> POST Parishes/UpsertParish.
        /// Validation Details: As SendAsync.
        /// Business Logic: 422 DIOCESE_NOT_ONBOARDED when the diocese was not pushed yet by the same CFR product, 422 MAIN_PARISH_INVALID for a mission whose main parish is unknown.
        /// Service Interaction: Calls CfrDataSyncClient.SendAsync().
        /// Response Details: The answer of CFR.
        /// </remarks>
        /// <param name="body">The parish.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up or the batch deadline passes; the request to CFR is then abandoned.</param>
        /// <returns>The answer of CFR.</returns>
        public async Task<CfrDataSyncHttpResult> UpsertParishAsync(CfrParishUpsertDTO body, CancellationToken cancellationToken = default)
        {
            return await SendAsync(new CfrDataSyncRequest { Kind = CfrSyncKind.Parish, Method = HttpMethod.Post, Path = CfrSyncConstants.UpsertParishPath, Payload = body }, cancellationToken);
        }

        /// <summary>
        /// Creates a user of a diocese or a parish in CFR (idempotent), signed in with the identity of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Push a user with his password.
        /// Request Flow: CfrPushService.PushRowAsync() -> CfrDataSyncClient.UpsertUserAsync() -> POST Users/CreateUser.
        /// Validation Details: As SendAsync.
        /// Business Logic: A user who already has the membership answers 200 Updated or NoChange.
        /// Service Interaction: Calls CfrDataSyncClient.SendAsync().
        /// Response Details: The answer of CFR.
        /// </remarks>
        /// <param name="kind">The kind whose identity signs in: Diocese for a diocese user, Parish for a parish user.</param>
        /// <param name="body">The user, with his password.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up or the batch deadline passes; the request to CFR is then abandoned.</param>
        /// <returns>The answer of CFR.</returns>
        public async Task<CfrDataSyncHttpResult> UpsertUserAsync(CfrSyncKind kind, CfrUserUpsertDTO body, CancellationToken cancellationToken = default)
        {
            return await SendAsync(new CfrDataSyncRequest { Kind = kind, Method = HttpMethod.Post, Path = CfrSyncConstants.UpsertUserPath, Payload = body }, cancellationToken);
        }

        #endregion POST Methods
    }
}
