namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// The adapter of the Google Gemini generateContent API (provider kind 3). It posts https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent (the base URL of the provider or key replaces
    /// the public endpoint and includes the version path) with the key in the x-goog-api-key HEADER and never in the URL, because URLs are logged. The system prompt blocks are joined in order into the
    /// systemInstruction, the turns are the contents (role user or model), the answer limit is generationConfig.maxOutputTokens, the answer is the text of candidates[0].content.parts, and the token counts come from
    /// usageMetadata (promptTokenCount minus cachedContentTokenCount is the input, the cached ones are the cache read, candidatesTokenCount plus thoughtsTokenCount is the output, because thinking tokens are
    /// billed as output). A prompt Gemini blocks (promptFeedback.blockReason) or an answer it stops (finishReason SAFETY or RECITATION) has no text: the call is an Other failure with no text, so the chat gives its
    /// normal "not available" text and never leaks a provider message. A wrong key is HTTP 400 with the status INVALID_ARGUMENT and a message about the API key: AuthFailed. The safety rules are those of the
    /// other adapters (AIAdapterTransport): OutboundUrlPolicy on the final URL, the host pin (generativelanguage.googleapis.com and AIChat:AllowedProviderHosts:Gemini), public addresses only, no redirects, the size
    /// limit and the timeout; the key, the prompt and the answer are never logged or put in an exception message.
    /// </summary>
    public class GeminiAdapter(IHttpClientFactory httpClientFactory, IAIHostResolver hostResolver, IAIProviderHostPolicy hostPolicy, IOptions<AIChatSetting> options, ILogger<GeminiAdapter> logger): IAIProviderAdapter
    {
        /// <summary>The public endpoint of Gemini, with the version path.</summary>
        public const string DefaultBaseUrl = "https://generativelanguage.googleapis.com/v1beta";

        /// <summary>The name of the header that carries the key.</summary>
        public const string ApiKeyHeader = "x-goog-api-key";

        private const string ModelRoleName = "model";
        private const string UserRoleName = "user";
        private const string BlockSeparator = "\n\n";
        private const string InvalidArgumentStatus = "INVALID_ARGUMENT";

        /// <summary>
        /// Gets the provider kind this adapter serves: 3, Gemini.
        /// </summary>
        public int Kind => AIProviderKind.Gemini;

        /// <summary>
        /// Sends one request to the Gemini generateContent API.
        /// </summary>
        /// <param name="request">The plain key, base URL, model, prompt blocks and turns.</param>
        /// <returns>The answer text and token counts, or the error (UrlRefused, AuthFailed, Forbidden, RateLimited, Unavailable, Timeout, BadRequest, Other); it does not throw for a provider failure.</returns>
        public async Task<AIAdapterResponse> SendAsync(AIAdapterRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = options.Value;
            var response = new AIAdapterResponse { Error = AIAdapterError.Other };

            string baseUrl = string.IsNullOrWhiteSpace(request.BaseUrl) ? DefaultBaseUrl : request.BaseUrl.Trim();
            string url = ConversionHelper.JoinAddress(baseUrl, "models/" + Uri.EscapeDataString(request.ModelCode) + ":generateContent");
            var refusal = await AIAdapterTransport.CheckEndpointAsync(Kind, url, hostPolicy, hostResolver, logger);
            if (refusal != AIAdapterError.None)
            {
                response.Error = refusal;
                return response;
            }

            var contents = new JsonArray();
            foreach (var turn in request.Turns)
            {
                contents.Add(new JsonObject
                {
                    ["role"] = turn.Role == AIChatLimits.AssistantRole ? ModelRoleName : UserRoleName,
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = turn.Text })
                });
            }

            var body = new JsonObject { ["contents"] = contents, ["generationConfig"] = new JsonObject { ["maxOutputTokens"] = request.MaxOutputTokens } };
            string system = string.Join(BlockSeparator, request.SystemBlocks.Where(block => !string.IsNullOrWhiteSpace(block.Text)).Select(block => block.Text));
            if (system.Length > 0)
            {
                body["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = system }) };
            }

            using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(url));
            if (!message.Headers.TryAddWithoutValidation(ApiKeyHeader, request.ApiKey))
            {
                return response;
            }

            message.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, AIAdapterTransport.JsonMediaType);

            var http = await AIAdapterTransport.SendAsync(httpClientFactory, message, setting);
            response.LatencyMs = http.LatencyMs;
            if (http.Error != AIAdapterError.None)
            {
                response.Error = http.Error;
            }
            else if (!http.IsSuccessStatus)
            {
                response.Error = AIAdapterTransport.MapStatus(http.StatusCode);
                if (http.StatusCode == (int)HttpStatusCode.BadRequest)
                {
                    var info = AIAdapterTransport.ReadErrorInfo(http.Body);
                    if (string.Equals(info.Status, InvalidArgumentStatus, StringComparison.OrdinalIgnoreCase) && info.Message.Contains("API key", StringComparison.OrdinalIgnoreCase))
                    {
                        response.Error = AIAdapterError.AuthFailed;
                    }
                }
            }
            else if (http.Body is null)
            {
                response.Error = AIAdapterError.Other;
            }
            else
            {
                try
                {
                    using var document = JsonDocument.Parse(http.Body);
                    var root = document.RootElement;
                    var text = new StringBuilder();
                    if (root.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0
                        && candidates[0].TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var part in parts.EnumerateArray())
                        {
                            if (part.TryGetProperty("text", out var partText) && partText.ValueKind == JsonValueKind.String)
                            {
                                text.Append(partText.GetString());
                            }
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(text.ToString()))
                    {
                        root.TryGetProperty("usageMetadata", out var usage);
                        long promptTokens = AIAdapterTransport.ReadCount(usage, "promptTokenCount");
                        long cachedTokens = Math.Min(AIAdapterTransport.ReadCount(usage, "cachedContentTokenCount"), promptTokens);
                        response.InputTokens = promptTokens - cachedTokens;
                        response.CacheReadTokens = cachedTokens;
                        response.OutputTokens = AIAdapterTransport.ReadCount(usage, "candidatesTokenCount") + AIAdapterTransport.ReadCount(usage, "thoughtsTokenCount");
                        response.CacheWriteTokens = 0;
                        response.Text = text.ToString();
                        response.Succeeded = true;
                        response.Error = AIAdapterError.None;
                    }
                }
                catch (JsonException)
                {
                    response.Error = AIAdapterError.Other;
                }
            }

            if (response.Error != AIAdapterError.None)
            {
                response.Succeeded = false;
                AppLogger.LogWarning(logger, null, AIChatLogMessages.AdapterCallFailed, Kind, http.StatusCode, response.Error);
                if (http.ErrorSnippet.Length > 0)
                {
                    AppLogger.LogWarning(logger, null, AIChatLogMessages.AdapterCallFailedDetail, Kind, http.StatusCode, http.ErrorSnippet);
                }
            }

            return response;
        }
    }
}
