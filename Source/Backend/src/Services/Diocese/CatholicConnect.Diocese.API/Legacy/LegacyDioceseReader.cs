namespace CatholicConnect.Diocese.API.Legacy
{
    /// <summary>
    /// Reads from the legacy OptionC Diocese API on the server's own behalf, as the caller's legacy diocese and login, for the checks that need
    /// legacy data before a write is forwarded (the duplicate school group name). The browser never sees this call.
    /// </summary>
    public sealed class LegacyDioceseReader(IHttpClientFactory httpClientFactory, ILegacyDioceseTokenGenerator tokenGenerator, IOptions<LegacyDioceseApiSetting> options): ILegacyDioceseReader
    {
        /// <summary>The name of the HttpClient of the reader (ServiceExtension registers it).</summary>
        public const string HttpClientName = "LegacyDioceseReader";

        /// <summary>The scheme of the Authorization header the legacy API expects.</summary>
        private const string JwtBearerScheme = "Bearer";

        /// <summary>The legacy parameter that scopes a call to a diocese.</summary>
        private const string DioceseIdParameter = "dioceseId";

        /// <summary>The legacy parameter of the acting legacy user.</summary>
        private const string SiteLoginIdParameter = "siteLoginId";

        /// <summary>The property of the legacy envelope that holds the data.</summary>
        private const string ResultDataProperty = "resultData";

        /// <summary>The legacy JSON names are read with any letter case (the legacy API writes the envelope in camelCase and its data in PascalCase).</summary>
        private static readonly JsonNodeOptions _caseInsensitive = new() { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Reads the school groups of the caller's legacy diocese (legacy SchoolGroup/GetSchoolGroupListPage).
        /// </summary>
        /// <remarks>
        /// The call carries the diocese's legacy token and the linked dioceseId and siteLoginId, and is ended after LegacyDioceseApiSetting.SyncTimeoutSeconds.
        /// The answer is the legacy XML turned into JSON: resultData.SchoolGroups.SchoolGroup is one object or an array (ID and Name as text), and
        /// resultData is null or an empty array when the diocese has no group.
        /// </remarks>
        /// <param name="target">The allowed call whose legacy diocese and login are used.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The groups (empty when the diocese has none), or null when the legacy API answered with a failure.</returns>
        /// <exception cref="HttpRequestException">The legacy API could not be reached.</exception>
        /// <exception cref="TaskCanceledException">The legacy API did not answer in time.</exception>
        public async Task<List<LegacySchoolGroupResult>?> GetSchoolGroupsAsync(LegacyForwardResult target, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(target);
            var setting = options.Value;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(setting.SyncTimeoutSeconds));
            string query = ConversionHelper.ToQueryString([new(DioceseIdParameter, ConversionHelper.ToText(target.Link.LegacyDioceseId)), new(SiteLoginIdParameter, ConversionHelper.ToText(target.Link.LegacySiteLoginId.GetValueOrDefault()))]);
            using var request = new HttpRequestMessage(HttpMethod.Get, ConversionHelper.JoinAddress(setting.BaseUrl, string.Concat(Constant.ApiRouteConstants.LegacyApiPrefix, LegacyDioceseWriteEndpoints.SchoolGroupList, query)));
            request.Headers.Authorization = new AuthenticationHeaderValue(JwtBearerScheme, tokenGenerator.CreateToken(target.Link));
            using var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var root = JsonNode.Parse(await response.Content.ReadAsStringAsync(timeout.Token), _caseInsensitive);
            var groups = ((root as JsonObject)?[ResultDataProperty] as JsonObject)?["SchoolGroups"] as JsonObject;
            var items = groups?["SchoolGroup"];
            JsonNode?[] list = items is JsonArray array ? [.. array] : [items];
            return [.. list.OfType<JsonObject>().Select(group => new LegacySchoolGroupResult { Id = ConversionHelper.ToInt32(group["ID"]?.ToString()), Name = group["Name"]?.ToString() ?? string.Empty })];
        }
    }
}
