namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// The adapter of the Anthropic Messages API (provider kind 1). It posts to {base}/v1/messages with the x-api-key and anthropic-version headers; the system prompt is sent as text blocks and a
    /// block marked as a cache breakpoint carries cache_control ephemeral (the rules pack and the page pack are stable prefixes), and the answer is turned into text plus the input, output,
    /// cache-read and cache-write token counts. The model name and every price come from the database, never from here.
    /// Safety: the base URL must pass OutboundUrlPolicy (https, no credentials, a public host) AND the host pin of the kind (IAIProviderHostPolicy: api.anthropic.com and the hosts the settings add,
    /// never a host from the database alone), so a stored key is never sent to another host; a refused URL fails closed (UrlRefused, no request, no key sent). The host is resolved here and every address
    /// must pass OutboundUrlPolicy.IsPublicAddress before the call (the HttpClient of the service also checks the address it connects to, AIOutboundConnection). Redirects are not followed. The answer
    /// is read through a size-limited stream (AIChat:MaxResponseBytes), so a chunked answer with no length cannot fill the memory. The key travels only in the request header and neither the key, the
    /// prompt, the question nor the answer is ever logged or put in an exception message: only the HTTP status and the error kind are.
    /// </summary>
    public class AnthropicAdapter(IHttpClientFactory httpClientFactory, IAIHostResolver hostResolver, IAIProviderHostPolicy hostPolicy, IOptions<AIChatSetting> options, ILogger<AnthropicAdapter> logger): IAIProviderAdapter
    {
        private const string MessagesPath = "/v1/messages";
        private const string ApiKeyHeader = "x-api-key";
        private const string VersionHeader = "anthropic-version";
        private const string JsonMediaType = "application/json";
        private const string AssistantRoleName = "assistant";
        private const string UserRoleName = "user";
        private const int ReadChunkBytes = 8192;

        /// <summary>
        /// Gets the provider kind this adapter serves: 1, Anthropic.
        /// </summary>
        public int Kind => AIProviderKind.Anthropic;

        /// <summary>
        /// Sends one request to the Anthropic Messages API.
        /// </summary>
        /// <param name="request">The plain key, base URL, model, prompt blocks and turns.</param>
        /// <returns>The answer text and token counts, or the error (UrlRefused, AuthFailed, RateLimited, Unavailable, Timeout, BadRequest, Other); it does not throw for a provider failure.</returns>
        public async Task<AIAdapterResponse> SendAsync(AIAdapterRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = options.Value;
            var response = new AIAdapterResponse { Error = AIAdapterError.Other };

            string baseUrl = string.IsNullOrWhiteSpace(request.BaseUrl) ? setting.AnthropicBaseUrl : request.BaseUrl.Trim();
            if (OutboundUrlPolicy.Evaluate(baseUrl, false) != OutboundUrlProblem.None || !hostPolicy.IsAllowed(Kind, baseUrl))
            {
                AppLogger.LogWarning(logger, null, AIChatLogMessages.AddressRefused, Kind);
                response.Error = AIAdapterError.UrlRefused;
                return response;
            }

            string host = new Uri(baseUrl).DnsSafeHost;
            var addresses = IPAddress.TryParse(host, out var literal) ? Array.AsReadOnly<IPAddress>([literal]) : await hostResolver.ResolveAsync(host);
            if (addresses.Count == 0)
            {
                response.Error = AIAdapterError.Unavailable;
                return response;
            }

            if (addresses.Any(address => !OutboundUrlPolicy.IsPublicAddress(address)))
            {
                AppLogger.LogWarning(logger, null, AIChatLogMessages.AddressRefused, Kind);
                response.Error = AIAdapterError.UrlRefused;
                return response;
            }

            var system = new JsonArray();
            foreach (var block in request.SystemBlocks.Where(block => !string.IsNullOrWhiteSpace(block.Text)))
            {
                var item = new JsonObject { ["type"] = "text", ["text"] = block.Text };
                if (block.CacheBreakpoint)
                {
                    item["cache_control"] = new JsonObject { ["type"] = "ephemeral" };
                }

                system.Add(item);
            }

            var messages = new JsonArray();
            foreach (var turn in request.Turns)
            {
                messages.Add(new JsonObject { ["role"] = turn.Role == AIChatLimits.AssistantRole ? AssistantRoleName : UserRoleName, ["content"] = turn.Text });
            }

            var body = new JsonObject { ["model"] = request.ModelCode, ["max_tokens"] = request.MaxOutputTokens, ["messages"] = messages };
            if (system.Count > 0)
            {
                body["system"] = system;
            }

            using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUrl.TrimEnd('/') + MessagesPath));
            message.Headers.Add(ApiKeyHeader, request.ApiKey);
            message.Headers.Add(VersionHeader, setting.AnthropicVersion);
            message.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, JsonMediaType);

            var stopwatch = Stopwatch.StartNew();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(setting.RequestTimeoutSeconds));
            int statusCode = 0;
            try
            {
                using var client = httpClientFactory.CreateClient(AIChatSetting.HttpClientName);
                using var reply = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                statusCode = (int)reply.StatusCode;
                response.LatencyMs = (int)stopwatch.ElapsedMilliseconds;
                if (reply.IsSuccessStatusCode)
                {
                    if (reply.Content.Headers.ContentLength > setting.MaxResponseBytes)
                    {
                        response.Error = AIAdapterError.Other;
                    }
                    else
                    {
                        await using var stream = await reply.Content.ReadAsStreamAsync(timeout.Token);
                        using var buffer = new MemoryStream();
                        byte[] chunk = new byte[ReadChunkBytes];
                        bool tooLarge = false;
                        int read;
                        while ((read = await stream.ReadAsync(chunk, timeout.Token)) > 0)
                        {
                            if (buffer.Length + read > setting.MaxResponseBytes)
                            {
                                tooLarge = true;
                                break;
                            }

                            await buffer.WriteAsync(chunk.AsMemory(0, read), timeout.Token);
                        }

                        if (tooLarge)
                        {
                            response.Error = AIAdapterError.Other;
                            AppLogger.LogWarning(logger, null, AIChatLogMessages.AdapterCallFailed, Kind, statusCode, response.Error);
                            response.LatencyMs = (int)stopwatch.ElapsedMilliseconds;
                            return response;
                        }

                        using var document = JsonDocument.Parse(new ReadOnlyMemory<byte>(buffer.GetBuffer(), 0, (int)buffer.Length));
                        var root = document.RootElement;
                        var text = new StringBuilder();
                        if (root.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var part in content.EnumerateArray())
                            {
                                if (part.TryGetProperty("type", out var type) && type.GetString() == "text" && part.TryGetProperty("text", out var partText))
                                {
                                    text.Append(partText.GetString());
                                }
                            }
                        }

                        if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
                        {
                            response.InputTokens = usage.TryGetProperty("input_tokens", out var input) && input.TryGetInt64(out long inputTokens) ? inputTokens : 0;
                            response.OutputTokens = usage.TryGetProperty("output_tokens", out var output) && output.TryGetInt64(out long outputTokens) ? outputTokens : 0;
                            response.CacheReadTokens = usage.TryGetProperty("cache_read_input_tokens", out var cacheRead) && cacheRead.TryGetInt64(out long cacheReadTokens) ? cacheReadTokens : 0;
                            response.CacheWriteTokens = usage.TryGetProperty("cache_creation_input_tokens", out var cacheWrite) && cacheWrite.TryGetInt64(out long cacheWriteTokens) ? cacheWriteTokens : 0;
                        }

                        response.Text = text.ToString();
                        response.Succeeded = true;
                        response.Error = AIAdapterError.None;
                    }
                }
                else
                {
                    response.Error = statusCode switch
                    {
                        (int)HttpStatusCode.Unauthorized => AIAdapterError.AuthFailed,
                        (int)HttpStatusCode.Forbidden => AIAdapterError.Forbidden,
                        (int)HttpStatusCode.TooManyRequests => AIAdapterError.RateLimited,
                        >= (int)HttpStatusCode.InternalServerError => AIAdapterError.Unavailable,
                        >= (int)HttpStatusCode.BadRequest and < (int)HttpStatusCode.InternalServerError => AIAdapterError.BadRequest,
                        _ => AIAdapterError.Other
                    };
                }
            }
            catch (OperationCanceledException)
            {
                response.Error = AIAdapterError.Timeout;
            }
            catch (HttpRequestException)
            {
                response.Error = AIAdapterError.Unavailable;
            }
            catch (JsonException)
            {
                response.Error = AIAdapterError.Other;
            }

            if (response.Error != AIAdapterError.None)
            {
                response.Succeeded = false;
                response.LatencyMs = (int)stopwatch.ElapsedMilliseconds;
                AppLogger.LogWarning(logger, null, AIChatLogMessages.AdapterCallFailed, Kind, statusCode, response.Error);
            }

            return response;
        }
    }
}
