namespace CatholicConnect.Core.LegacyDioceseApi
{
    /// <summary>
    /// Calls the CatholicConnectSync endpoints of the legacy OptionC Diocese API (owner decision O16): POST {BaseUrl}/api/v1/CatholicConnectSync/{Action}
    /// with a JSON body and a token this client signs per call with the sync-only legacy key (LegacyDioceseApi:SyncSigningKey, owner decision O18; HMAC SHA-256 over its ASCII bytes, the
    /// way the legacy API validates). The token carries only the claim CatholicConnectSync = "true", which the legacy CatholicConnectSync policy
    /// requires (normal legacy user tokens are refused there), and UserId = "0", which the legacy ClientInfoMiddleware needs to parse; it carries no
    /// DioceseID claim, so the legacy TokenScopeMiddleware adds no diocese to the call. Each call waits at most LegacyDioceseApi:SyncTimeoutSeconds.
    /// Nothing throws: an error status, a timeout, an unreachable host or an incomplete answer is logged with the action and the status only (never the
    /// body, which may carry a password) and answered with null / false. When the settings are missing, no call is made and that is logged once.
    /// </summary>
    public sealed class LegacyDioceseSyncClient(HttpClient httpClient, IOptions<LegacyDioceseApiSetting> options, ILogger<LegacyDioceseSyncClient> logger): ILegacyDioceseSyncClient
    {
        /// <summary>Claim that marks a sync token (the legacy CatholicConnectSyncAuthorization.ClaimType).</summary>
        public const string SyncClaim = "CatholicConnectSync";

        /// <summary>Value of the sync claim.</summary>
        public const string SyncClaimValue = "true";

        /// <summary>Claim of the legacy user id; "0" for a sync token (the legacy ClientInfoMiddleware refuses a token without a numeric UserId).</summary>
        public const string UserIdClaim = "UserId";

        /// <summary>Legacy controller of the sync endpoints.</summary>
        public const string SyncController = "CatholicConnectSync";

        /// <summary>Legacy action that creates a diocese and its login.</summary>
        public const string CreateDioceseAction = "CreateDiocese";

        /// <summary>Legacy action that soft-deletes a diocese.</summary>
        public const string DeleteDioceseAction = "DeleteDiocese";

        /// <summary>Legacy action that creates a parish.</summary>
        public const string CreateParishAction = "CreateParish";

        /// <summary>Legacy action that soft-deletes a parish.</summary>
        public const string DeleteParishAction = "DeleteParish";

        /// <summary>Legacy action that updates a diocese (owner decision O17).</summary>
        public const string UpdateDioceseAction = "UpdateDiocese";

        /// <summary>Legacy action that updates a parish (owner decision O17).</summary>
        public const string UpdateParishAction = "UpdateParish";

        /// <summary>Legacy action that creates, reuses or updates the own legacy login of an account (owner decision O17).</summary>
        public const string SyncUserAction = "SyncUser";

        /// <summary>Legacy action that disables the legacy login of an account (owner decision O17).</summary>
        public const string DisableUserAction = "DisableUser";

        /// <summary>Set once the "not configured" warning was written, so it is written once per process.</summary>
        private static int _notConfiguredLogged;

        /// <summary>JSON options of the bodies: camelCase names, as the legacy API binds them.</summary>
        private static readonly JsonSerializerOptions _bodyOptions = new(JsonSerializerDefaults.Web);

        /// <summary>
        /// Gets a value indicating whether LegacyDioceseApi:BaseUrl is an absolute http or https address and LegacyDioceseApi:SyncSigningKey is set
        /// (a placeholder such as "&lt;set-at-deployment&gt;" is not an address, so it counts as not configured). The first time it is false in this
        /// process, a warning (without any value) is logged; later reads log nothing.
        /// </summary>
        public bool IsConfigured
        {
            get
            {
                var setting = options.Value;
                bool configured = !string.IsNullOrEmpty(setting.SyncSigningKey)
                    && Uri.TryCreate(setting.BaseUrl, UriKind.Absolute, out var address)
                    && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps);
                if (!configured && Interlocked.Exchange(ref _notConfiguredLogged, 1) == 0)
                {
                    AppLogger.LogWarning(logger, null, LegacyDioceseSyncLogMessages.NotConfigured);
                }

                return configured;
            }
        }

        /// <summary>
        /// Calls CatholicConnectSync/CreateDiocese and reads resultData.legacyDioceseId, resultData.legacyUserId (the legacy answer's name for the login's
        /// SiteLoginID) and resultData.legacyUserRowId (the Diocese.Users row, 0 when absent) from the answer.
        /// </summary>
        /// <param name="request">The diocese and its administrator with the login's password.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The legacy ids when the diocese and site login ids are above zero, otherwise null.</returns>
        public async Task<LegacyDioceseLink?> CreateDioceseAsync(LegacyDioceseCreateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var answer = await SendAsync(CreateDioceseAction, request, cancellationToken);
            if (answer is not { StatusCode: < 300 })
            {
                return null;
            }

            int dioceseId = ReadInt(answer.Value.Data, "legacyDioceseId");
            int siteLoginId = ReadInt(answer.Value.Data, "legacyUserId");
            if (dioceseId <= 0 || siteLoginId <= 0)
            {
                AppLogger.LogWarning(logger, null, LegacyDioceseSyncLogMessages.AnswerIncomplete, CreateDioceseAction, answer.Value.StatusCode);
                return null;
            }

            return new LegacyDioceseLink { LegacyDioceseId = dioceseId, LegacySiteLoginId = siteLoginId, LegacyUserId = Math.Max(0, ReadInt(answer.Value.Data, "legacyUserRowId")) };
        }

        /// <summary>
        /// Calls CatholicConnectSync/UpdateDiocese with the legacy diocese id, the name, the address and the closed state.
        /// </summary>
        /// <param name="request">The legacy diocese id and the values.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        public async Task<bool> UpdateDioceseAsync(LegacyDioceseUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await SendAsync(UpdateDioceseAction, request, cancellationToken) is { StatusCode: < 300 };
        }

        /// <summary>
        /// Calls CatholicConnectSync/UpdateParish with the legacy diocese and parish ids and the values.
        /// </summary>
        /// <param name="request">The legacy ids and the values.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        public async Task<bool> UpdateParishAsync(LegacyParishUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await SendAsync(UpdateParishAction, request, cancellationToken) is { StatusCode: < 300 };
        }

        /// <summary>
        /// Calls CatholicConnectSync/SyncUser and reads resultData.legacySiteLoginId and resultData.legacyUserId (the Diocese.Users row) from the answer.
        /// A refusal (400, 404 or 409: the e-mail belongs to another legacy user, the login was disabled by the legacy side, the legacy diocese is gone) is
        /// answered with a link whose LegacySiteLoginId is 0, so the caller can tell it from an unreachable or failing legacy API (null).
        /// </summary>
        /// <param name="request">The legacy diocese, the current login (0 when none), the e-mail, the names and whether a re-enable is allowed.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The legacy login; LegacySiteLoginId 0 for a refusal; null when not configured, unreachable, failing or incomplete.</returns>
        public async Task<LegacyUserLink?> SyncUserAsync(LegacyUserSyncRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var answer = await SendAsync(SyncUserAction, request, cancellationToken);
            if (answer is null || answer.Value.StatusCode >= 500)
            {
                return null;
            }

            if (answer.Value.StatusCode >= 300)
            {
                return new LegacyUserLink();
            }

            int siteLoginId = ReadInt(answer.Value.Data, "legacySiteLoginId");
            if (siteLoginId <= 0)
            {
                AppLogger.LogWarning(logger, null, LegacyDioceseSyncLogMessages.AnswerIncomplete, SyncUserAction, answer.Value.StatusCode);
                return null;
            }

            return new LegacyUserLink { LegacySiteLoginId = siteLoginId, LegacyUserId = Math.Max(0, ReadInt(answer.Value.Data, "legacyUserId")) };
        }

        /// <summary>
        /// Calls CatholicConnectSync/DisableUser with { legacyDioceseId, legacySiteLoginId }.
        /// </summary>
        /// <param name="legacyDioceseId">The legacy diocese id of the login.</param>
        /// <param name="legacySiteLoginId">The SiteLoginID of the login.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        public async Task<bool> DisableUserAsync(int legacyDioceseId, int legacySiteLoginId, CancellationToken cancellationToken = default)
        {
            return await SendAsync(DisableUserAction, new { legacyDioceseId, legacySiteLoginId }, cancellationToken) is { StatusCode: < 300 };
        }

        /// <summary>
        /// Calls CatholicConnectSync/DeleteDiocese with { legacyDioceseId }.
        /// </summary>
        /// <param name="legacyDioceseId">The legacy diocese id.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        public async Task<bool> DeleteDioceseAsync(int legacyDioceseId, CancellationToken cancellationToken = default)
        {
            return await SendAsync(DeleteDioceseAction, new { legacyDioceseId }, cancellationToken) is { StatusCode: < 300 };
        }

        /// <summary>
        /// Calls CatholicConnectSync/CreateParish and reads resultData.legacyParishId (a negative number) from the answer.
        /// </summary>
        /// <param name="request">The parish and its legacy diocese.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The legacy parish id when it is not zero, otherwise null.</returns>
        public async Task<int?> CreateParishAsync(LegacyParishCreateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var answer = await SendAsync(CreateParishAction, request, cancellationToken);
            if (answer is not { StatusCode: < 300 })
            {
                return null;
            }

            int parishId = ReadInt(answer.Value.Data, "legacyParishId");
            if (parishId == 0)
            {
                AppLogger.LogWarning(logger, null, LegacyDioceseSyncLogMessages.AnswerIncomplete, CreateParishAction, answer.Value.StatusCode);
                return null;
            }

            return parishId;
        }

        /// <summary>
        /// Calls CatholicConnectSync/DeleteParish with { legacyDioceseId, legacyParishId }.
        /// </summary>
        /// <param name="legacyDioceseId">The legacy diocese id of the parish.</param>
        /// <param name="legacyParishId">The legacy parish id.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        public async Task<bool> DeleteParishAsync(int legacyDioceseId, int legacyParishId, CancellationToken cancellationToken = default)
        {
            return await SendAsync(DeleteParishAction, new { legacyDioceseId, legacyParishId }, cancellationToken) is { StatusCode: < 300 };
        }

        /// <summary>
        /// Signs a sync token valid for LegacyDioceseApi:TokenMinutes with the sync-only key LegacyDioceseApi:SyncSigningKey (owner decision O18; never the
        /// shared SigningKey): claims CatholicConnectSync = "true" and UserId = "0", nothing else.
        /// </summary>
        /// <param name="setting">The legacy API settings (the sync signing key must be set).</param>
        /// <returns>The signed token text.</returns>
        public static string CreateSyncToken(LegacyDioceseApiSetting setting)
        {
            ArgumentNullException.ThrowIfNull(setting);
            var descriptor = new SecurityTokenDescriptor
            {
                Expires = DateTime.UtcNow.AddMinutes(setting.TokenMinutes),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(setting.SyncSigningKey)), SecurityAlgorithms.HmacSha256),
                Claims = new Dictionary<string, object> { [SyncClaim] = SyncClaimValue, [UserIdClaim] = "0" }
            };
            return new JsonWebTokenHandler().CreateToken(descriptor);
        }

        /// <summary>
        /// Posts one sync call and answers its resultData and status: an error status is answered too (with an empty element, logged), so a caller can tell
        /// a refusal from a failure; null when not configured, unreachable, timed out or not JSON (each logged without the body).
        /// </summary>
        /// <param name="action">The legacy action.</param>
        /// <param name="body">The JSON body.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The resultData element (or an empty element) and the HTTP status, or null.</returns>
        private async Task<(JsonElement Data, int StatusCode)?> SendAsync(string action, object body, CancellationToken cancellationToken)
        {
            var setting = options.Value;
            if (!IsConfigured)
            {
                return null;
            }

            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(setting.SyncTimeoutSeconds));
                using var message = new HttpRequestMessage(HttpMethod.Post, $"{setting.BaseUrl}{ApiRouteConstants.LegacyApiPrefix}{SyncController}/{action}")
                {
                    Content = new StringContent(JsonSerializer.Serialize(body, body.GetType(), _bodyOptions), Encoding.UTF8, MediaTypeNames.Application.Json)
                };
                message.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, CreateSyncToken(setting));
                using var response = await httpClient.SendAsync(message, timeout.Token);
                int status = (int)response.StatusCode;
                if (!response.IsSuccessStatusCode)
                {
                    AppLogger.LogWarning(logger, null, LegacyDioceseSyncLogMessages.CallRefused, action, status);
                    return (default, status);
                }

                string text = await response.Content.ReadAsStringAsync(timeout.Token);
                using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text);
                JsonElement data = default;
                if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var property in document.RootElement.EnumerateObject())
                    {
                        if (string.Equals(property.Name, "resultData", StringComparison.OrdinalIgnoreCase))
                        {
                            data = property.Value.Clone();
                        }
                    }
                }

                return (data, status);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException or JsonException or InvalidOperationException)
            {
                AppLogger.LogWarning(logger, ex, LegacyDioceseSyncLogMessages.CallFailed, action);
                return null;
            }
        }

        /// <summary>
        /// Reads an integer property of a JSON object whatever the case of its name (the legacy API may answer PascalCase or camelCase).
        /// </summary>
        /// <param name="element">The object.</param>
        /// <param name="name">The property name.</param>
        /// <returns>The value, or 0 when absent or not an integer.</returns>
        private static int ReadInt(JsonElement element, string name)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return 0;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out int value))
                {
                    return value;
                }
            }

            return 0;
        }
    }
}
