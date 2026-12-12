namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// The safe HTTP part every provider adapter shares, written once (backend rule 0.17: shared logic is a public static helper, not a private method of each adapter). It owns the outbound rules of design
    /// section 5: the address check (OutboundUrlPolicy on the final URL, the host pin of the kind, and every address the host resolves to must be public), the call through the named no-redirect HttpClient with
    /// the request timeout, the size-limited read of the answer (a chunked answer with no length cannot fill the memory), the mapping of an HTTP status to an AIAdapterError and the reading of a provider's error text
    /// to tell a wrong key from another bad request. It never logs, returns or throws the key, a header, the prompt or the answer: the provider kind, the HTTP status and the error kind are logged, and for a refused call a short, cleaned piece of the provider's own error text (<see cref="Redact"/>) goes to the server log only, never to the client.
    /// </summary>
    public static class AIAdapterTransport
    {
        private const int ReadChunkBytes = 8192;
        private const int ErrorSnippetBytes = 2048;
        private const int ErrorSnippetChars = 300;
        private const string KeyLikePattern = "[A-Za-z0-9_-]{24,}";
        private static readonly string[] _apiKeyPhrases = ["incorrect api key", "invalid api key", "api key"];

        /// <summary>The media type of every request body.</summary>
        public const string JsonMediaType = "application/json";

        /// <summary>
        /// Checks the final URL of a call before anything is sent: it must pass OutboundUrlPolicy (https, no credentials or query, a public name or address) and the host pin of the provider kind, and every address the
        /// host name resolves to must be public (a literal public IP address needs no lookup). The key is not involved, so nothing secret can reach a log from here.
        /// </summary>
        /// <param name="kind">The provider kind (AIAssistant.Provider.Kind).</param>
        /// <param name="url">The final URL of the call.</param>
        /// <param name="hostPolicy">The host pin of the provider kinds.</param>
        /// <param name="hostResolver">The resolver that answers every address of a host name.</param>
        /// <param name="logger">The logger of the calling adapter.</param>
        /// <returns>None when the call may go on; UrlRefused when the address or its pin is refused; Unavailable when the host does not resolve.</returns>
        public static async Task<AIAdapterError> CheckEndpointAsync(int kind, string url, IAIProviderHostPolicy hostPolicy, IAIHostResolver hostResolver, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(hostPolicy);
            ArgumentNullException.ThrowIfNull(hostResolver);
            ArgumentNullException.ThrowIfNull(logger);
            if (OutboundUrlPolicy.Evaluate(url, false) != OutboundUrlProblem.None || !hostPolicy.IsAllowed(kind, url))
            {
                AppLogger.LogWarning(logger, null, AIChatLogMessages.AddressRefused, kind);
                return AIAdapterError.UrlRefused;
            }

            string host = new Uri(url).DnsSafeHost;
            var addresses = IPAddress.TryParse(host, out var literal) ? Array.AsReadOnly<IPAddress>([literal]) : await hostResolver.ResolveAsync(host);
            if (addresses.Count == 0)
            {
                return AIAdapterError.Unavailable;
            }

            if (addresses.Any(address => !OutboundUrlPolicy.IsPublicAddress(address)))
            {
                AppLogger.LogWarning(logger, null, AIChatLogMessages.AddressRefused, kind);
                return AIAdapterError.UrlRefused;
            }

            return AIAdapterError.None;
        }

        /// <summary>
        /// Sends one request through the named provider HttpClient (no redirects, public addresses only) with the request timeout, and reads the body through the size limit when the adapter needs it: the body of a 2xx
        /// answer and of a 400 or 422 answer (the two statuses that may carry a wrong-key message). Any other status is returned without reading its body.
        /// </summary>
        /// <param name="httpClientFactory">The factory of the named provider HttpClient.</param>
        /// <param name="message">The request; the caller disposes it.</param>
        /// <param name="setting">The settings: request timeout and response size limit.</param>
        /// <returns>The status, the body when read, and a transport error (None, Timeout or Unavailable); it never throws for a network failure.</returns>
        public static async Task<AIAdapterHttpResult> SendAsync(IHttpClientFactory httpClientFactory, HttpRequestMessage message, AIChatSetting setting)
        {
            ArgumentNullException.ThrowIfNull(httpClientFactory);
            ArgumentNullException.ThrowIfNull(message);
            ArgumentNullException.ThrowIfNull(setting);
            var result = new AIAdapterHttpResult();
            var stopwatch = Stopwatch.StartNew();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(setting.RequestTimeoutSeconds));
            try
            {
                using var client = httpClientFactory.CreateClient(AIChatSetting.HttpClientName);
                using var reply = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                result.StatusCode = (int)reply.StatusCode;
                bool wantBody = result.IsSuccessStatus || result.StatusCode is (int)HttpStatusCode.BadRequest or (int)HttpStatusCode.UnprocessableEntity;
                if (wantBody && reply.Content.Headers.ContentLength > setting.MaxResponseBytes)
                {
                    result.BodyTooLarge = true;
                }
                else if (wantBody)
                {
                    await using var stream = await reply.Content.ReadAsStreamAsync(timeout.Token);
                    using var buffer = new MemoryStream();
                    byte[] chunk = new byte[ReadChunkBytes];
                    int read;
                    while ((read = await stream.ReadAsync(chunk, timeout.Token)) > 0)
                    {
                        if (buffer.Length + read > setting.MaxResponseBytes)
                        {
                            result.BodyTooLarge = true;
                            break;
                        }

                        await buffer.WriteAsync(chunk.AsMemory(0, read), timeout.Token);
                    }

                    result.Body = result.BodyTooLarge ? null : buffer.ToArray();
                    if (!result.IsSuccessStatus && result.Body is not null)
                    {
                        result.ErrorSnippet = Redact(Encoding.UTF8.GetString(result.Body, 0, Math.Min(result.Body.Length, ErrorSnippetBytes)));
                    }
                }
                else if (!result.IsSuccessStatus)
                {
                    await using var errorStream = await reply.Content.ReadAsStreamAsync(timeout.Token);
                    byte[] head = new byte[ErrorSnippetBytes];
                    int count = await errorStream.ReadAsync(head, timeout.Token);
                    result.ErrorSnippet = Redact(Encoding.UTF8.GetString(head, 0, count));
                }
            }
            catch (OperationCanceledException)
            {
                result.Error = AIAdapterError.Timeout;
            }
            catch (HttpRequestException)
            {
                result.Error = AIAdapterError.Unavailable;
            }

            result.LatencyMs = (int)stopwatch.ElapsedMilliseconds;
            return result;
        }

        /// <summary>
        /// Makes a piece of a provider's error text fit for the server log: whitespace is collapsed, every run of 24 or more letters, digits, dashes and underscores (what a key, a token or an id looks like) becomes
        /// <c>***</c>, and the text is cut to a few hundred characters. The result is logged on the server only; it is never returned to a client.
        /// </summary>
        /// <param name="text">The raw text, or null.</param>
        /// <returns>The cleaned text; empty when there was none.</returns>
        public static string Redact(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string flat = Regex.Replace(text, @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();
            string cleaned = Regex.Replace(flat, KeyLikePattern, "***", RegexOptions.None, TimeSpan.FromSeconds(1));
            return cleaned.Length > ErrorSnippetChars ? cleaned[..ErrorSnippetChars] : cleaned;
        }

        /// <summary>
        /// Maps the HTTP status of a refused call to the adapter error the whole service understands: 401 AuthFailed (the one status that proves a key invalid), 403 Forbidden (the key is not proven invalid),
        /// 429 RateLimited, 5xx Unavailable, any other 4xx BadRequest, anything else Other.
        /// </summary>
        /// <param name="statusCode">The HTTP status code.</param>
        /// <returns>The adapter error.</returns>
        public static AIAdapterError MapStatus(int statusCode)
        {
            return statusCode switch
            {
                (int)HttpStatusCode.Unauthorized => AIAdapterError.AuthFailed,
                (int)HttpStatusCode.Forbidden => AIAdapterError.Forbidden,
                (int)HttpStatusCode.TooManyRequests => AIAdapterError.RateLimited,
                >= (int)HttpStatusCode.InternalServerError => AIAdapterError.Unavailable,
                >= (int)HttpStatusCode.BadRequest and < (int)HttpStatusCode.InternalServerError => AIAdapterError.BadRequest,
                _ => AIAdapterError.Other
            };
        }

        /// <summary>
        /// Reads the error text and the error status word out of the JSON body of a refused call. Understood shapes: {"error":{"message":"...","status":"..."}} (OpenAI, Gemini) and {"error":"..."} (xAI), with a
        /// top-level "message" as a last resort. A body that is not JSON, or has none of these, gives an empty result.
        /// </summary>
        /// <param name="body">The body, or null when none was read.</param>
        /// <returns>The message and status; both empty when the body says nothing. The text is only compared, never logged or shown.</returns>
        public static AIAdapterErrorInfo ReadErrorInfo(byte[]? body)
        {
            var info = new AIAdapterErrorInfo();
            if (body is null || body.Length == 0)
            {
                return info;
            }

            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return info;
                }

                if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
                {
                    info.Message = error.GetString() ?? string.Empty;
                }
                else if (root.TryGetProperty("error", out error) && error.ValueKind == JsonValueKind.Object)
                {
                    info.Message = error.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String ? message.GetString() ?? string.Empty : string.Empty;
                    info.Status = error.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.String ? status.GetString() ?? string.Empty : string.Empty;
                }
                else if (root.TryGetProperty("message", out var topMessage) && topMessage.ValueKind == JsonValueKind.String)
                {
                    info.Message = topMessage.GetString() ?? string.Empty;
                }
            }
            catch (JsonException)
            {
                return new AIAdapterErrorInfo();
            }

            return info;
        }

        /// <summary>
        /// Says whether a provider's error text means "the key is wrong": it names the API key ("incorrect API key", "invalid API key" or "API key not valid"), compared without regard to case.
        /// </summary>
        /// <param name="message">The error text of the provider, or empty.</param>
        /// <returns>True when the text names the API key.</returns>
        public static bool IsApiKeyProblem(string? message)
        {
            return !string.IsNullOrEmpty(message) && _apiKeyPhrases.Any(phrase => message.Contains(phrase, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Reads one token counter of a JSON usage object: a counter that is missing or not a whole number counts as 0.
        /// </summary>
        /// <param name="element">The JSON object that holds the counters, or any other value.</param>
        /// <param name="name">The name of the counter.</param>
        /// <returns>The counter, or 0.</returns>
        public static long ReadCount(JsonElement element, string name)
        {
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long count) ? count : 0;
        }
    }
}
