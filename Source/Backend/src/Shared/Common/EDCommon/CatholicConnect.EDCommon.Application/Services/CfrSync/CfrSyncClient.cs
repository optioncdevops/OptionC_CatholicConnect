namespace CatholicConnect.EDCommon.Application.Services.CfrSync
{
    /// <summary>
    /// Calls CFR.Sync with the client of a product (EDCfrSyncSetting: CfrSync:Event or CfrSync:Donor; owner 2026-12-03: Event and Donor are two products in CFR).
    /// Registered as a singleton, so each client's access token is shared by every request of the host.
    /// Service Responsibility:
    /// - Signs in to CFR.Sync through IHttpBearerTokenCache, keeps the token until a minute before it expires and retries once on 401.
    /// </summary>
    public sealed class CfrSyncClient(IHttpClientFactory httpClientFactory, IHttpBearerTokenCache tokenCache, IOptions<EDCfrSyncSetting> options): ICfrSyncClient
    {
        /// <summary>
        /// Gets a value indicating whether the CFR.Sync base URL and the clients of both products (Event and Donor) are configured.
        /// </summary>
        public bool IsConfigured => options.Value.IsConfigured;

        /// <summary>
        /// Tells whether the CFR.Sync base URL and the client of one product are configured.
        /// </summary>
        /// <remarks>
        /// Purpose: Check only the products an organisation has enabled before a push.
        /// Request Flow: CfrSyncService -> CfrSyncClient.IsConfiguredFor().
        /// Validation Details: None.
        /// Business Logic: Reads EDCfrSyncSetting.IsConfiguredFor().
        /// Service Interaction: None.
        /// Response Details: True when the base URL, the client id and the client secret of the product are set.
        /// </remarks>
        /// <param name="product">The CFR product.</param>
        /// <returns>True when the product can be pushed to.</returns>
        public bool IsConfiguredFor(EDApp product)
        {
            return options.Value.IsConfiguredFor(product);
        }

        /// <summary>
        /// Sends one authenticated JSON request to CFR.Sync.
        /// </summary>
        /// <remarks>
        /// Purpose: Push an organization or a user to CFR.Sync.
        /// Request Flow: CfrPushService.PushOrganizationAsync() or PushUserAsync() -> CfrSyncClient.SendAsync() -> CFR.Sync.
        /// Validation Details: Throws InvalidOperationException when CFR.Sync is not configured or its sign-in fails.
        /// Business Logic: Signs in with the product's client when there is no usable token (the token cache keys on the client, so each product has its own token); on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: Calls IHttpBearerTokenCache.GetTokenAsync().
        /// Response Details: The status code, the reported outcome and, for a refused request, the start of the body; a non-2xx answer is returned, not thrown.
        /// </remarks>
        /// <param name="product">The CFR product the request is sent to (its client is used).</param>
        /// <param name="method">The HTTP method.</param>
        /// <param name="pathAndQuery">The path below the base URL, with its query string.</param>
        /// <param name="payload">The body, serialized as JSON.</param>
        /// <returns>The answer of CFR.Sync.</returns>
        public async Task<CfrSyncHttpResult> SendAsync(EDApp product, HttpMethod method, string pathAndQuery, object payload)
        {
            ArgumentNullException.ThrowIfNull(method);
            ArgumentNullException.ThrowIfNull(payload);
            var settings = options.Value;
            if (!settings.IsConfiguredFor(product))
            {
                throw new InvalidOperationException(EDCommonMessages.CfrSyncNotConfigured);
            }

            var client = httpClientFactory.CreateClient(CfrSyncConstants.HttpClientName);
            var signIn = new BearerTokenRequest
            {
                TokenUrl = settings.BaseUrl + CfrSyncConstants.LoginPath,
                Credentials = new Dictionary<string, string> { ["clientId"] = settings.ClientOf(product).ClientId, ["clientSecret"] = settings.ClientOf(product).ClientSecret },
                ThrowOnFailure = true
            };
            string body = JsonSerializer.Serialize(payload);
            for (int attempt = 0; ; attempt++)
            {
                signIn.ForceRefresh = attempt > 0;
                string token = await tokenCache.GetTokenAsync(client, signIn);
                using var request = new HttpRequestMessage(method, settings.BaseUrl + pathAndQuery) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await client.SendAsync(request);
                if (attempt == 0 && response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    continue;
                }

                string text = await response.Content.ReadAsStringAsync();
                var result = new CfrSyncHttpResult { Success = response.IsSuccessStatusCode, StatusCode = (int)response.StatusCode };
                if (result.Success)
                {
                    try
                    {
                        using var document = JsonDocument.Parse(text);
                        result.Outcome = document.RootElement.TryGetProperty("resultData", out var data) && data.ValueKind == JsonValueKind.Object && data.TryGetProperty("outcome", out var outcome) ? outcome.GetString() : null;
                    }
                    catch (JsonException)
                    {
                        result.Outcome = null;
                    }
                }
                else
                {
                    result.ErrorBody = text.Length <= CfrSyncConstants.ErrorBodyMaxLength ? text : text[..CfrSyncConstants.ErrorBodyMaxLength];
                }

                return result;
            }
        }
    }
}
