namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// The adapter of the OpenAI chat completions wire format. One class serves two provider kinds, chosen by its first constructor argument: kind 2 (OpenAI itself, default base https://api.openai.com/v1, the
    /// answer limit is sent as max_completion_tokens) and kind 4 (every OpenAI compatible API: xAI Grok, Groq, Mistral, DeepSeek, OpenRouter, Together and the like; the base URL is the one staff entered on the
    /// provider and REQUIRED, it includes the version path such as https://api.x.ai/v1, and the answer limit is sent as max_tokens). It posts {base}/chat/completions with the key as a Bearer token; the system
    /// prompt blocks are joined in order into ONE system message, then the turns follow as user and assistant messages; the answer is choices[0].message.content and the token counts come from usage
    /// (prompt_tokens minus the cached ones is the input, the cached ones are the cache read, completion_tokens is the output with any reasoning tokens already inside it; these providers bill no cache write).
    /// Safety, the same as the Anthropic adapter (AIAdapterTransport): the final URL must pass OutboundUrlPolicy and the host pin of the kind (kind 2: api.openai.com and the hosts of AIChat:AllowedProviderHosts;
    /// kind 4 is not pinned by IAIProviderHostPolicy, so its host is judged by OutboundUrlPolicy alone: https, no credentials, a public name or address) and every address the host resolves to must be public;
    /// redirects are not followed; the answer is read through the size limit; the key travels only in the Authorization header and neither the key, the prompt, the question nor the answer is ever logged
    /// or put in an exception message. A wrong key is HTTP 401 for OpenAI, but xAI and others answer HTTP 400 or 422 with an "API key" message: that is AuthFailed too.
    /// Reasoning models (OpenRouter GLM, DeepSeek R1 and the like) may use the whole answer limit on hidden reasoning and end with content null and finish_reason "length"; that is not a wrong key, so the call is
    /// repeated ONCE with a larger limit (AIChatSetting.TruncatedAnswerRetryFactor, capped by TruncatedAnswerRetryMaxTokens) and the tokens of both attempts are added up. The content may be a string or a list of text parts.
    /// </summary>
    public class OpenAIChatAdapter(int kind, IHttpClientFactory httpClientFactory, IAIHostResolver hostResolver, IAIProviderHostPolicy hostPolicy, IOptions<AIChatSetting> options, ILogger<OpenAIChatAdapter> logger): IAIProviderAdapter
    {
        /// <summary>The public endpoint of OpenAI, with the version path; used for kind 2 when the provider names no base URL.</summary>
        public const string DefaultOpenAIBaseUrl = "https://api.openai.com/v1";

        /// <summary>The path appended to the base URL.</summary>
        public const string CompletionsPath = "/chat/completions";

        private const string AssistantRoleName = "assistant";
        private const string UserRoleName = "user";
        private const string SystemRoleName = "system";
        private const string BlockSeparator = "\n\n";

        /// <summary>
        /// Gets the provider kind this adapter instance serves: 2 (OpenAI) or 4 (OpenAI compatible).
        /// </summary>
        public int Kind => kind;

        /// <summary>
        /// Sends one request to an OpenAI style chat completions endpoint.
        /// </summary>
        /// <param name="request">The plain key, base URL, model, prompt blocks and turns.</param>
        /// <returns>The answer text and token counts, or the error (UrlRefused, AuthFailed, Forbidden, RateLimited, Unavailable, Timeout, BadRequest, Other); it does not throw for a provider failure.</returns>
        public async Task<AIAdapterResponse> SendAsync(AIAdapterRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = options.Value;
            var response = new AIAdapterResponse { Error = AIAdapterError.Other };

            string baseUrl = string.IsNullOrWhiteSpace(request.BaseUrl) ? (kind == AIProviderKind.OpenAI ? DefaultOpenAIBaseUrl : string.Empty) : request.BaseUrl.Trim();
            string url = ConversionHelper.JoinAddress(baseUrl, CompletionsPath);
            var refusal = await AIAdapterTransport.CheckEndpointAsync(kind, url, hostPolicy, hostResolver, logger);
            if (refusal != AIAdapterError.None)
            {
                response.Error = refusal;
                return response;
            }

            var messages = new JsonArray();
            string system = string.Join(BlockSeparator, request.SystemBlocks.Where(block => !string.IsNullOrWhiteSpace(block.Text)).Select(block => block.Text));
            if (system.Length > 0)
            {
                messages.Add(new JsonObject { ["role"] = SystemRoleName, ["content"] = system });
            }

            foreach (var turn in request.Turns)
            {
                messages.Add(new JsonObject { ["role"] = turn.Role == AIChatLimits.AssistantRole ? AssistantRoleName : UserRoleName, ["content"] = turn.Text });
            }

            int maxTokens = request.MaxOutputTokens;
            bool retried = false;
            bool cutShort;
            var http = new AIAdapterHttpResult();
            do
            {
                cutShort = false;
                var body = new JsonObject { ["model"] = request.ModelCode, ["messages"] = messages.DeepClone(), ["stream"] = false };
                body[kind == AIProviderKind.OpenAI ? "max_completion_tokens" : "max_tokens"] = maxTokens;

                using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(url));
                if (!message.Headers.TryAddWithoutValidation("Authorization", "Bearer " + request.ApiKey))
                {
                    return response;
                }

                message.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, AIAdapterTransport.JsonMediaType);

                http = await AIAdapterTransport.SendAsync(httpClientFactory, message, setting);
                response.LatencyMs += http.LatencyMs;
                if (http.Error != AIAdapterError.None)
                {
                    response.Error = http.Error;
                }
                else if (!http.IsSuccessStatus)
                {
                    response.Error = AIAdapterTransport.MapStatus(http.StatusCode);
                    if (http.StatusCode is (int)HttpStatusCode.BadRequest or (int)HttpStatusCode.UnprocessableEntity && AIAdapterTransport.IsApiKeyProblem(AIAdapterTransport.ReadErrorInfo(http.Body).Message))
                    {
                        response.Error = AIAdapterError.AuthFailed;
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
                        string finishReason = string.Empty;
                        if (root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
                        {
                            finishReason = choices[0].TryGetProperty("finish_reason", out var finish) && finish.ValueKind == JsonValueKind.String ? finish.GetString() ?? string.Empty : string.Empty;
                            if (choices[0].TryGetProperty("message", out var answer) && answer.TryGetProperty("content", out var content))
                            {
                                if (content.ValueKind == JsonValueKind.String)
                                {
                                    text.Append(content.GetString());
                                }
                                else if (content.ValueKind == JsonValueKind.Array)
                                {
                                    foreach (var part in content.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object && item.TryGetProperty("text", out var partText) && partText.ValueKind == JsonValueKind.String))
                                    {
                                        text.Append(part.GetProperty("text").GetString());
                                    }
                                }
                            }
                        }

                        // What this attempt used is counted even when it gave no text (a cut-short attempt is billed too), so a retry is added up and never hidden from the usage ledger.
                        root.TryGetProperty("usage", out var usage);
                        long promptTokens = AIAdapterTransport.ReadCount(usage, "prompt_tokens");
                        long cachedTokens = usage.ValueKind == JsonValueKind.Object && usage.TryGetProperty("prompt_tokens_details", out var details) ? AIAdapterTransport.ReadCount(details, "cached_tokens") : 0;
                        cachedTokens = Math.Min(cachedTokens, promptTokens);
                        response.InputTokens += promptTokens - cachedTokens;
                        response.CacheReadTokens += cachedTokens;
                        response.OutputTokens += AIAdapterTransport.ReadCount(usage, "completion_tokens");
                        response.CacheWriteTokens = 0;

                        if (!string.IsNullOrWhiteSpace(text.ToString()))
                        {
                            response.Text = text.ToString();
                            response.Succeeded = true;
                            response.Error = AIAdapterError.None;
                        }
                        else
                        {
                            // A reasoning model (GLM, DeepSeek R1, Qwen thinking, o-series) spends the answer limit on hidden reasoning and can end with no visible text and finish_reason "length":
                            // the key and the model are fine, the limit was too small. Ask once more with a larger limit (the factor and the ceiling are settings); any other empty answer stays a failure.
                            int larger = (int)Math.Min((long)maxTokens * setting.TruncatedAnswerRetryFactor, setting.TruncatedAnswerRetryMaxTokens);
                            cutShort = !retried && string.Equals(finishReason, "length", StringComparison.OrdinalIgnoreCase) && larger > maxTokens;
                            response.Error = AIAdapterError.Other;
                            if (cutShort)
                            {
                                retried = true;
                                maxTokens = larger;
                            }
                        }
                    }
                    catch (JsonException)
                    {
                        response.Error = AIAdapterError.Other;
                    }
                }
            }
            while (cutShort);

            if (response.Error != AIAdapterError.None)
            {
                response.Succeeded = false;
                AppLogger.LogWarning(logger, null, AIChatLogMessages.AdapterCallFailed, kind, http.StatusCode, response.Error);
                if (http.ErrorSnippet.Length > 0)
                {
                    AppLogger.LogWarning(logger, null, AIChatLogMessages.AdapterCallFailedDetail, kind, http.StatusCode, http.ErrorSnippet);
                }
            }

            return response;
        }
    }
}
