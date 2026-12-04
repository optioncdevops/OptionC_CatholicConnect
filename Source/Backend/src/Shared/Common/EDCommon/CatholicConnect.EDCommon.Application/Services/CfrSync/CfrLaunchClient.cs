namespace CatholicConnect.EDCommon.Application.Services.CfrSync
{
    /// <summary>
    /// Calls the CFR launch exchange with the client of the app's own CFR product (EDCfrSyncSetting: CfrSync:Event for Event, CfrSync:Donor for Donor). Registered as a singleton; the access
    /// token is shared with CfrSyncClient through IHttpBearerTokenCache.
    /// Service Responsibility:
    /// - Signs in to CFR, posts the one-time launch code and reads the e-mail, the CFR user, the user token and the product from the answer.
    /// </summary>
    public sealed class CfrLaunchClient(IHttpClientFactory httpClientFactory, IHttpBearerTokenCache tokenCache, IOptions<EDCfrSyncSetting> options): ICfrLaunchClient
    {
        /// <summary>
        /// Exchanges the one-time launch code with CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: Prove who opened the app from the CFR app hub.
        /// Request Flow: AuthenticationService.AuthenticateLaunchAsync() -> CfrLaunchClient.ExchangeCodeAsync() -> CFR.
        /// Validation Details: The code must not be blank; throws InvalidOperationException when the app's product is not configured or its sign-in fails.
        /// Business Logic: Signs in when there is no usable token; on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: Calls IHttpBearerTokenCache.GetTokenAsync().
        /// Response Details: The exchange answer; null for a refused code, an unreadable body or an answer without an e-mail address.
        /// </remarks>
        /// <param name="app">The app that received the launch; its product's client exchanges the code.</param>
        /// <param name="code">The one-time code CFR put in the launch URL.</param>
        /// <returns>The exchange answer, or null.</returns>
        public async Task<CfrLaunchExchangeResult?> ExchangeCodeAsync(EDApp app, string code)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(code);
            var settings = options.Value;
            if (!settings.IsConfiguredFor(app))
            {
                throw new InvalidOperationException(EDCommonMessages.CfrSyncNotConfigured);
            }

            var client = httpClientFactory.CreateClient(CfrSyncConstants.HttpClientName);
            var signIn = new BearerTokenRequest
            {
                TokenUrl = settings.BaseUrl + CfrSyncConstants.LoginPath,
                Credentials = new Dictionary<string, string> { ["clientId"] = settings.ClientOf(app).ClientId, ["clientSecret"] = settings.ClientOf(app).ClientSecret },
                ThrowOnFailure = true
            };
            string body = JsonSerializer.Serialize(new { code });
            for (int attempt = 0; ; attempt++)
            {
                signIn.ForceRefresh = attempt > 0;
                string token = await tokenCache.GetTokenAsync(client, signIn);
                using var request = new HttpRequestMessage(HttpMethod.Post, settings.BaseUrl + CfrSyncConstants.ExchangeTokenPath) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await client.SendAsync(request);
                if (attempt == 0 && response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                string text = await response.Content.ReadAsStringAsync();
                try
                {
                    var data = JsonSerializer.Deserialize<CfrLaunchEnvelopeResult>(text, JsonSerializerOptions.Web)?.ResultData;
                    return data is null || data.Email.Trim().Length == 0 || data.CfrUserId == Guid.Empty ? null : data;
                }
                catch (JsonException)
                {
                    return null;
                }
            }
        }
    }
}
