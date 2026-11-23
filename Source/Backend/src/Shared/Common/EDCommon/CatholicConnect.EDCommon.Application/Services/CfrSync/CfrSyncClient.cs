namespace CatholicConnect.EDCommon.Application.Services.CfrSync
{
    /// <summary>
    /// Calls CFR.Sync with this product's client credentials (the "CfrSync" configuration section). Registered as a singleton, so the access token is shared by
    /// every request of the host.
    /// Service Responsibility:
    /// - Signs in to CFR.Sync through IHttpBearerTokenCache, keeps the token until a minute before it expires and retries once on 401.
    /// </summary>
    public sealed class CfrSyncClient(IHttpClientFactory httpClientFactory, IHttpBearerTokenCache tokenCache, IOptions<CfrSyncSetting> options): ICfrSyncClient
    {
        /// <summary>
        /// Gets a value indicating whether the CFR.Sync base URL and client credentials are configured.
        /// </summary>
        public bool IsConfigured => options.Value.IsConfigured;

        /// <summary>
        /// Sends one authenticated JSON request to CFR.Sync.
        /// </summary>
        /// <remarks>
        /// Purpose: Push an organization or a user to CFR.Sync.
        /// Request Flow: CfrPushService.PushOrganizationAsync() or PushUserAsync() -> CfrSyncClient.SendAsync() -> CFR.Sync.
        /// Validation Details: Throws InvalidOperationException when CFR.Sync is not configured or its sign-in fails.
        /// Business Logic: Signs in when there is no usable token; on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: Calls IHttpBearerTokenCache.GetTokenAsync().
        /// Response Details: The status code, the reported outcome and, for a refused request, the start of the body; a non-2xx answer is returned, not thrown.
        /// </remarks>
        /// <param name="method">The HTTP method.</param>
        /// <param name="pathAndQuery">The path below the base URL, with its query string.</param>
        /// <param name="payload">The body, serialized as JSON.</param>
        /// <returns>The answer of CFR.Sync.</returns>
        public async Task<CfrSyncHttpResult> SendAsync(HttpMethod method, string pathAndQuery, object payload)
        {
            ArgumentNullException.ThrowIfNull(method);
            ArgumentNullException.ThrowIfNull(payload);
            var settings = options.Value;
            if (!settings.IsConfigured)
            {
                throw new InvalidOperationException(EDCommonMessages.CfrSyncNotConfigured);
            }

            var client = httpClientFactory.CreateClient(CfrSyncConstants.HttpClientName);
            var signIn = new BearerTokenRequest
            {
                TokenUrl = settings.BaseUrl + CfrSyncConstants.LoginPath,
                Credentials = new Dictionary<string, string> { ["clientId"] = settings.ClientId, ["clientSecret"] = settings.ClientSecret },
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
