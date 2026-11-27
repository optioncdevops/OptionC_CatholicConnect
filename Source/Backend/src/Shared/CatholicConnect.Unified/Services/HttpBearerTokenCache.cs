namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// In-memory implementation of <see cref="IHttpBearerTokenCache"/>; register it as a singleton.
    /// The sign-in response is expected to be JSON that carries "token", "access_token" or "accessToken" (also inside a
    /// "data", "result" or "resultData" wrapper) and optionally "expires_at" or "expiresAt". Credentials and tokens are
    /// never written to the log.
    /// </summary>
    /// <param name="logger">Logger for failed sign-ins.</param>
    public class HttpBearerTokenCache(ILogger<HttpBearerTokenCache> logger) : IHttpBearerTokenCache
    {
        private readonly ConcurrentDictionary<string, CachedToken> _tokens = new();
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

        /// <summary>
        /// Gets a bearer token for the remote service: the cached one when it is still valid, otherwise a new one.
        /// </summary>
        /// <remarks>
        /// The cache key is the token URL plus a SHA-256 hash of the credentials, so each remote service and account has its
        /// own token and no credential is kept in clear text. A cached token is reused until the refresh margin before its
        /// expiry (or until ForceRefresh is set). Only one sign-in runs at a time per key; callers that waited re-check the
        /// cache before signing in again. When the request has no credentials (or a blank one) the sign-in is skipped and
        /// the fallback token is returned.
        /// </remarks>
        /// <param name="client">HTTP client used for the sign-in request.</param>
        /// <param name="request">Where and how to sign in, and what to do on failure.</param>
        /// <param name="cancellationToken">Cancels the sign-in.</param>
        /// <returns>The token, or the request's fallback token when no sign-in is possible or it fails without throwing.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="request"/> is null.</exception>
        /// <exception cref="ArgumentException">The token URL of the request is not an absolute URL.</exception>
        /// <exception cref="InvalidOperationException">The sign-in failed and <see cref="BearerTokenRequest.ThrowOnFailure"/> is true.</exception>
        public async Task<string> GetTokenAsync(HttpClient client, BearerTokenRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            ArgumentNullException.ThrowIfNull(request);

            if (request.Credentials.Count == 0 || request.Credentials.Values.Any(string.IsNullOrWhiteSpace))
            {
                return request.FallbackToken;
            }

            if (!Uri.TryCreate(request.TokenUrl, UriKind.Absolute, out _))
            {
                throw new ArgumentException(ExceptionMessages.TokenUrlNotAbsolute, nameof(request));
            }

            string credentials = System.Text.Json.JsonSerializer.Serialize(request.Credentials);
            string cacheKey = request.TokenUrl + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(credentials)));

            if (TryGetCached(cacheKey, request, out string? cachedToken))
            {
                return cachedToken;
            }

            // One sign-in at a time per remote service and account; other accounts and services are not held up.
            var gate = _locks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(cancellationToken);
            try
            {
                // Another caller may have refreshed the token while this one was waiting.
                if (TryGetCached(cacheKey, request, out cachedToken))
                {
                    return cachedToken;
                }

                return await SignInAsync(client, request, credentials, cacheKey, cancellationToken);
            }
            finally
            {
                _ = gate.Release();
            }
        }

        private static string? ReadString(JsonElement element, params string[] names)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (!names.Any(name => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var value = property.Value;
                if (value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }

                return value.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False ? value.GetRawText() : null;
            }

            return null;
        }

        private static JsonElement Unwrap(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object)
            {
                return root;
            }

            foreach (string name in new[] { "data", "result", "resultData" })
            {
                if (root.TryGetProperty(name, out var nested) && nested.ValueKind == JsonValueKind.Object)
                {
                    return nested;
                }
            }

            return root;
        }

        private static string? ReadToken(string body, out string? expiryText)
        {
            expiryText = null;
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(body);
                var root = Unwrap(document.RootElement);
                expiryText = ReadString(root, "expires_at", "expiresAt");
                return ReadString(root, "token", "access_token", "accessToken");
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
        }

        private static string Fail(BearerTokenRequest request, HttpStatusCode statusCode)
        {
            if (request.ThrowOnFailure)
            {
                throw new InvalidOperationException(ErrorMessages.HttpTokenLoginFailed.Replace("{0}", ((int)statusCode).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
            }

            return request.FallbackToken;
        }

        private bool TryGetCached(string cacheKey, BearerTokenRequest request, [NotNullWhen(true)] out string? token)
        {
            if (!request.ForceRefresh
                && _tokens.TryGetValue(cacheKey, out var cached)
                && cached.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(request.RefreshMarginMinutes))
            {
                token = cached.Token;
                return true;
            }

            token = null;
            return false;
        }

        private async Task<string> SignInAsync(HttpClient client, BearerTokenRequest request, string credentials, string cacheKey, CancellationToken cancellationToken)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, request.TokenUrl)
            {
                Content = new StringContent(credentials, Encoding.UTF8, "application/json")
            };
            using var response = await client.SendAsync(message, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                AppLogger.LogWarning(logger, null, HttpClientLogMessages.TokenRequestFailed, (int)response.StatusCode);
                return Fail(request, response.StatusCode);
            }

            string? token = ReadToken(body, out string? expiryText);
            if (string.IsNullOrWhiteSpace(token))
            {
                AppLogger.LogWarning(logger, null, HttpClientLogMessages.TokenMissingInResponse, (int)response.StatusCode);
                return Fail(request, response.StatusCode);
            }

            var expiresAt = DateTimeOffset.TryParse(expiryText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
                ? parsed
                : DateTimeOffset.UtcNow.AddHours(request.DefaultLifetimeHours);
            _tokens[cacheKey] = new CachedToken(token, expiresAt);
            return token;
        }

        private sealed record CachedToken(string Token, DateTimeOffset ExpiresAt);
    }
}
