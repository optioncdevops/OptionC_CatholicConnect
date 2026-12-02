namespace CatholicConnect.ParishAcutis.Application.Services.Organization
{
    /// <summary>
    /// Calls MattMoney's health check (api/FuzeHealthCheck) with an Organization Key, through the named HttpClient of MattMoneySetting (timeout MattMoney:TimeoutSeconds).
    /// Service Responsibility:
    /// - Answers whether MattMoney accepted the key; the key and the body are never logged. A transport failure or timeout is thrown for the service to answer 503.
    /// </summary>
    public sealed class MattMoneyKeyClient(IHttpClientFactory httpClientFactory, IOptions<MattMoneySetting> options, ILogger<MattMoneyKeyClient> logger): IMattMoneyKeyClient
    {
        #region POST Methods

        /// <summary>
        /// Checks an Organization Key with MattMoney without moving money.
        /// </summary>
        /// <remarks>
        /// Purpose: A new key is stored only when MattMoney accepts it.
        /// Request Flow: OrganizationPaymentService.SaveOrganizationPaymentAsync() -> MattMoneyKeyClient.CheckOrganizationKeyAsync() -> POST {MattMoney:BaseUrl}api/FuzeHealthCheck.
        /// Validation Details: The service checked MattMoneySetting.IsConfigured first.
        /// Business Logic: Sends { "OrgKey": key } as JSON; an HTTP error status is logged (status only) and answers false; a 2xx body whose statusCode is 0 answers true.
        /// Service Interaction: None.
        /// Response Details: Whether MattMoney accepted the key. HttpRequestException or TaskCanceledException is thrown when MattMoney cannot be reached in time.
        /// </remarks>
        /// <param name="orgKey">The Organization Key.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>Whether MattMoney accepted the key.</returns>
        public async Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(orgKey);
            var client = httpClientFactory.CreateClient(MattMoneySetting.HttpClientName);
            string body = CommonMethods.SerializeObject(new MattMoneyOrganizationKeyDTO { OrgKey = orgKey.Trim() });
            using var content = new StringContent(body, Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(new Uri(options.Value.BaseUrl + MattMoneySetting.HealthCheckPath), content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.MattMoneyKeyCheckFailed, (int)response.StatusCode);
                return false;
            }

            _ = CommonMethods.TryDeserializeObject<MattMoneyHealthResult>(await response.Content.ReadAsStringAsync(cancellationToken), out var answer);
            return answer is not null && answer.StatusCode == MattMoneySetting.ResultCodeApproved;
        }

        #endregion POST Methods
    }
}
