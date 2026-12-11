namespace CatholicConnect.DPCommon.Application.Services.CfrLaunch
{
    /// <summary>
    /// Calls the CFR Arc Alerts alert-preference endpoints with the client credentials of the API that hosts it (the "CfrSync" configuration section of that API), on the
    /// HttpClient and token cache of the CFR launch. Registered as a singleton.
    /// Service Responsibility:
    /// - Signs in to CFR, sends the request and reads CFR's answer and message.
    /// </summary>
    public sealed class CfrArcAlertsClient(IHttpClientFactory httpClientFactory, IHttpBearerTokenCache tokenCache, IOptions<CfrSyncSetting> options): ICfrArcAlertsClient
    {
        /// <summary>
        /// Asks CFR whether the parish holds Arc Alerts.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Arc Alerts note on the Alerts tab only to a parish that has the product.
        /// Request Flow: CommunicationCenterService.GetPreferencesAsync() -> CfrArcAlertsClient.GetAccessAsync() -> CFR.
        /// Validation Details: Throws InvalidOperationException when CFR is not configured or its sign-in fails.
        /// Business Logic: Signs in when there is no usable token; on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: Calls IHttpBearerTokenCache.GetTokenAsync().
        /// Response Details: The call result; Succeeded is false when CFR refused or sent no usable answer.
        /// </remarks>
        /// <param name="productParishId">The parish, as synced to CFR.</param>
        /// <returns>The call result.</returns>
        public async Task<CfrArcAlertsCallResult> GetAccessAsync(int productParishId)
        {
            var settings = options.Value;
            if (!settings.IsConfigured)
            {
                throw new InvalidOperationException(DPCommonMessages.CfrLaunchNotConfigured);
            }

            var client = httpClientFactory.CreateClient(CfrLaunchConstants.HttpClientName);
            var signIn = new BearerTokenRequest
            {
                TokenUrl = settings.BaseUrl + CfrLaunchConstants.LoginPath,
                Credentials = new Dictionary<string, string> { ["clientId"] = settings.ClientId, ["clientSecret"] = settings.ClientSecret },
                ThrowOnFailure = true
            };
            string url = settings.BaseUrl + CfrLaunchConstants.ArcAlertsAccessPath + "?productParishId=" + productParishId.ToString(CultureInfo.InvariantCulture);
            for (int attempt = 0; ; attempt++)
            {
                signIn.ForceRefresh = attempt > 0;
                string token = await tokenCache.GetTokenAsync(client, signIn);
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await client.SendAsync(request);
                if (attempt == 0 && response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    continue;
                }

                string text = await response.Content.ReadAsStringAsync();
                try
                {
                    var envelope = JsonSerializer.Deserialize<CfrArcAlertsEnvelopeResult>(text, JsonSerializerOptions.Web);
                    return new CfrArcAlertsCallResult { Succeeded = response.IsSuccessStatusCode && envelope?.ResultData is not null, Message = envelope?.StatusMessage ?? string.Empty, Data = envelope?.ResultData };
                }
                catch (JsonException)
                {
                    return new CfrArcAlertsCallResult();
                }
            }
        }

        /// <summary>
        /// Passes a person's SMS and Email choices on to Arc Alerts through CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep the person's Arc Alerts Text and Email alerts in step with the SMS and Email switches of the Alerts tab.
        /// Request Flow: CommunicationCenterService.SavePreferencesAsync() -> CfrArcAlertsClient.SavePreferencesAsync() -> CFR -> Arc Alerts.
        /// Validation Details: Throws InvalidOperationException when CFR is not configured or its sign-in fails.
        /// Business Logic: Signs in when there is no usable token; on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: Calls IHttpBearerTokenCache.GetTokenAsync().
        /// Response Details: The call result with CFR's message.
        /// </remarks>
        /// <param name="input">The parish, the person and the choices.</param>
        /// <returns>The call result.</returns>
        public async Task<CfrArcAlertsCallResult> SavePreferencesAsync(CfrArcAlertsPreferencesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var settings = options.Value;
            if (!settings.IsConfigured)
            {
                throw new InvalidOperationException(DPCommonMessages.CfrLaunchNotConfigured);
            }

            var client = httpClientFactory.CreateClient(CfrLaunchConstants.HttpClientName);
            var signIn = new BearerTokenRequest
            {
                TokenUrl = settings.BaseUrl + CfrLaunchConstants.LoginPath,
                Credentials = new Dictionary<string, string> { ["clientId"] = settings.ClientId, ["clientSecret"] = settings.ClientSecret },
                ThrowOnFailure = true
            };
            string body = JsonSerializer.Serialize(input, JsonSerializerOptions.Web);
            for (int attempt = 0; ; attempt++)
            {
                signIn.ForceRefresh = attempt > 0;
                string token = await tokenCache.GetTokenAsync(client, signIn);
                using var request = new HttpRequestMessage(HttpMethod.Put, settings.BaseUrl + CfrLaunchConstants.ArcAlertsSavePreferencesPath) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await client.SendAsync(request);
                if (attempt == 0 && response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    continue;
                }

                string text = await response.Content.ReadAsStringAsync();
                try
                {
                    var envelope = JsonSerializer.Deserialize<CfrArcAlertsEnvelopeResult>(text, JsonSerializerOptions.Web);
                    return new CfrArcAlertsCallResult { Succeeded = response.IsSuccessStatusCode, Message = envelope?.StatusMessage ?? string.Empty, Data = envelope?.ResultData };
                }
                catch (JsonException)
                {
                    return new CfrArcAlertsCallResult { Succeeded = response.IsSuccessStatusCode };
                }
            }
        }

        /// <summary>
        /// Passes a person's new mobile number and / or sign-in e-mail on to Arc Alerts through CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep the person's Arc Alerts phone and e-mail in step when they change them in the Parish portal.
        /// Request Flow: ProfileService.UpdateMobileAsync() / ChangeEmailAsync() -> CfrArcAlertsClient.SaveContactAsync() -> CFR -> Arc Alerts.
        /// Validation Details: Throws InvalidOperationException when CFR is not configured or its sign-in fails.
        /// Business Logic: Signs in when there is no usable token; on 401 the token is dropped and the request is sent once more.
        /// Service Interaction: Calls IHttpBearerTokenCache.GetTokenAsync().
        /// Response Details: The call result with CFR's message.
        /// </remarks>
        /// <param name="input">The parish, the person and the new values.</param>
        /// <returns>The call result.</returns>
        public async Task<CfrArcAlertsCallResult> SaveContactAsync(CfrArcAlertsContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var settings = options.Value;
            if (!settings.IsConfigured)
            {
                throw new InvalidOperationException(DPCommonMessages.CfrLaunchNotConfigured);
            }

            var client = httpClientFactory.CreateClient(CfrLaunchConstants.HttpClientName);
            var signIn = new BearerTokenRequest
            {
                TokenUrl = settings.BaseUrl + CfrLaunchConstants.LoginPath,
                Credentials = new Dictionary<string, string> { ["clientId"] = settings.ClientId, ["clientSecret"] = settings.ClientSecret },
                ThrowOnFailure = true
            };
            string body = JsonSerializer.Serialize(input, JsonSerializerOptions.Web);
            for (int attempt = 0; ; attempt++)
            {
                signIn.ForceRefresh = attempt > 0;
                string token = await tokenCache.GetTokenAsync(client, signIn);
                using var request = new HttpRequestMessage(HttpMethod.Put, settings.BaseUrl + CfrLaunchConstants.ArcAlertsSaveContactPath) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await client.SendAsync(request);
                if (attempt == 0 && response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    continue;
                }

                string text = await response.Content.ReadAsStringAsync();
                try
                {
                    var envelope = JsonSerializer.Deserialize<CfrArcAlertsEnvelopeResult>(text, JsonSerializerOptions.Web);
                    return new CfrArcAlertsCallResult { Succeeded = response.IsSuccessStatusCode, Message = envelope?.StatusMessage ?? string.Empty, Data = envelope?.ResultData };
                }
                catch (JsonException)
                {
                    return new CfrArcAlertsCallResult { Succeeded = response.IsSuccessStatusCode };
                }
            }
        }
    }
}
