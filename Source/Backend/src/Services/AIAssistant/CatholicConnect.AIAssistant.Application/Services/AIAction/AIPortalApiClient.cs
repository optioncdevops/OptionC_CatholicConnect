namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// Implementation of IAIPortalApiClient: the only place the assistant calls a portal API.
    /// Service Responsibility:
    /// - The address comes only from the AIPortalApi settings (a deployment value, never from a person, the database or the model) and the route only from the catalog; the final address is checked to stay on the same host.
    /// - The request carries the signed-in user's own bearer token (taken from the current request, never stored or logged), so the portal validates, checks the right, scopes by the token and audits as for a click on the screen.
    /// - A separate HTTP client: no redirect is followed, no cookie, its own timeout (AIChat:ActionTimeoutSeconds) and at most AIPortalApi.MaxResponseBytes of the answer are read. It is never the provider HTTP client.
    /// - The answer is read as the portal's ResultArgs envelope: the HTTP status, its own message (and the field errors of a 400) and the new id. A failure to get an answer is reported as not answered, never retried.
    /// </summary>
    public class AIPortalApiClient(IHttpClientFactory httpClientFactory, IAIUserTokenProvider tokenProvider, IOptions<AIPortalApiSetting> portalOptions, IOptions<AIChatSetting> options, ILogger<AIPortalApiClient> logger): IAIPortalApiClient
    {
        /// <summary>How the resultData of a read is turned into a shape: names match ignoring case, at most the depth a read needs.</summary>
        public static readonly JsonSerializerOptions ReadOptions = new() { PropertyNameCaseInsensitive = true, MaxDepth = AIActionRouter.MaxJsonDepth };

        #region GET Methods

        /// <summary>
        /// Reads data from the portal API with the user's own token and turns the resultData into the expected shape.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the server look up what the model named (the people, the roles, a record to change) in the portal itself, with the user's own rights, before a card is made.
        /// Request Flow: AIActionResolver.ResolveAsync() -> AIPortalApiClient.GetAsync() -> SendAsync() -> the Diocese API.
        /// Validation Details: The same checks as every call (the address from the settings, the fixed route, the host, the token).
        /// Business Logic: One GET, never retried. The resultData is read with names matched ignoring case; data that is not of the expected shape gives no value.
        /// Repository Interaction: None.
        /// Response Details: The answer; Value is null unless the portal answered 2xx with data of the shape.
        /// </remarks>
        /// <typeparam name="T">The shape of the resultData.</typeparam>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="route">The fixed route from the catalog.</param>
        /// <param name="query">The query values; each is encoded onto the address.</param>
        /// <returns>What the portal answered.</returns>
        public async Task<AIPortalReadResponse<T>> GetAsync<T>(string portal, string route, IReadOnlyList<KeyValuePair<string, string>> query)
            where T : class
        {
            var reply = await SendAsync(new AIPortalApiRequest { Portal = portal, Route = route, Method = AIPortalApiMethod.Get, Query = query });
            return ReadData<T>(reply);
        }

        /// <summary>
        /// Turns the resultData of an answer into the expected shape.
        /// </summary>
        /// <typeparam name="T">The shape of the resultData.</typeparam>
        /// <param name="reply">The answer of the portal.</param>
        /// <returns>The read response: Value is set only for a 2xx answer whose data fits the shape.</returns>
        public static AIPortalReadResponse<T> ReadData<T>(AIPortalApiResponse reply)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(reply);
            var read = new AIPortalReadResponse<T> { Answered = reply.Answered, HttpStatus = reply.HttpStatus };
            if (reply.Succeeded && !string.IsNullOrWhiteSpace(reply.Data))
            {
                try
                {
                    read.Value = JsonSerializer.Deserialize<T>(reply.Data, ReadOptions);
                }
                catch (JsonException)
                {
                    read.Value = null;
                }
            }

            return read;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends the approved change to the portal API and reads its ResultArgs envelope.
        /// </summary>
        /// <remarks>
        /// Purpose: Make the change through the real endpoint with the user's own rights.
        /// Request Flow: AIActionService.ApproveAIChatActionAsync() -> AIPortalApiClient.SendAsync() -> the Diocese or Parish API.
        /// Validation Details: The portal must have a usable address, the request a bearer token, and the route must be a relative path that stays on the host of the address; otherwise nothing is sent.
        /// Business Logic: One request, never retried: a POST (a create), a PUT (the composed add-members change) or a GET (a read at proposal time, with the query values encoded onto the checked address). A timeout (AIChat:ActionTimeoutSeconds), a refused connection or an unreadable answer gives Answered false; an answer with any status gives Answered true with the HTTP status, the
        /// message and, for a 400, the field messages the API wrote (clipped to the length the outcome keeps), and the new id when the answer data is one.
        /// Repository Interaction: None.
        /// Response Details: The portal's answer.
        /// </remarks>
        /// <param name="request">The portal, the fixed route of the catalog action and the JSON body.</param>
        /// <returns>What the portal answered; Answered is false when it gave no usable answer.</returns>
        public async Task<AIPortalApiResponse> SendAsync(AIPortalApiRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var baseUri = portalOptions.Value.GetBaseUri(request.Portal);
            string? token = tokenProvider.GetBearerToken();
            if (baseUri is null || string.IsNullOrWhiteSpace(token) || request.Route.Contains("://", StringComparison.Ordinal) || request.Route.StartsWith('/') || request.Route.Contains("..", StringComparison.Ordinal)
                || !Uri.TryCreate(baseUri, request.Route, out var target) || !string.Equals(target.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase) || target.Port != baseUri.Port || target.Scheme != baseUri.Scheme)
            {
                return new AIPortalApiResponse();
            }

            if (request.Query.Count > 0)
            {
                target = new UriBuilder(target) { Query = string.Join('&', request.Query.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}")) }.Uri;
            }

            try
            {
                var method = request.Method switch { AIPortalApiMethod.Get => HttpMethod.Get, AIPortalApiMethod.Put => HttpMethod.Put, AIPortalApiMethod.Post => HttpMethod.Post, _ => HttpMethod.Post };
                using var message = new HttpRequestMessage(method, target);
                if (request.Method != AIPortalApiMethod.Get)
                {
                    message.Content = new StringContent(request.Body, Encoding.UTF8, "application/json");
                }

                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(options.Value.ActionTimeoutSeconds));
                using var client = httpClientFactory.CreateClient(AIPortalApiSetting.HttpClientName);
                using var reply = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                var response = new AIPortalApiResponse { Answered = true, HttpStatus = (int)reply.StatusCode };
                if (reply.Content.Headers.ContentLength > AIPortalApiSetting.MaxResponseBytes)
                {
                    return response;
                }

                using var buffer = new MemoryStream();
                await using var stream = await reply.Content.ReadAsStreamAsync(timeout.Token);
                byte[] chunk = new byte[4096];
                int read;
                while ((read = await stream.ReadAsync(chunk, timeout.Token)) > 0)
                {
                    if (buffer.Length + read > AIPortalApiSetting.MaxResponseBytes)
                    {
                        return response;
                    }

                    await buffer.WriteAsync(chunk.AsMemory(0, read), timeout.Token);
                }

                ReadEnvelope(buffer.ToArray(), response);
                return response;
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException)
            {
                AppLogger.LogWarning(logger, null, AIActionLogMessages.PortalNoAnswer, request.Portal);
                return new AIPortalApiResponse();
            }
        }

        /// <summary>
        /// Reads the ResultArgs envelope of the portal's answer into the response: the message (with the field messages of a 400 added) and the new id. An answer that is not an envelope leaves them empty.
        /// </summary>
        /// <param name="body">The bytes of the answer.</param>
        /// <param name="response">The response to fill.</param>
        public static void ReadEnvelope(byte[] body, AIPortalApiResponse response)
        {
            ArgumentNullException.ThrowIfNull(body);
            ArgumentNullException.ThrowIfNull(response);
            if (body.Length == 0)
            {
                return;
            }

            try
            {
                using var document = JsonDocument.Parse(body, new JsonDocumentOptions { MaxDepth = AIActionRouter.MaxJsonDepth });
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return;
                }

                var texts = new List<string>();
                var data = default(JsonElement);
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.NameEquals("statusMessage") && property.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(property.Value.GetString()))
                    {
                        texts.Insert(0, property.Value.GetString()!.Trim());
                    }
                    else if (property.NameEquals("errors") && property.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var error in property.Value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object))
                        {
                            foreach (var part in error.EnumerateObject().Where(part => part.NameEquals("message") && part.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(part.Value.GetString())))
                            {
                                texts.Add(part.Value.GetString()!.Trim());
                            }
                        }
                    }
                    else if (property.NameEquals("resultData"))
                    {
                        data = property.Value;
                    }
                }

                response.Message = texts.Count == 0 ? null : ConversionHelper.ToClippedText(string.Join(' ', texts.Distinct(StringComparer.Ordinal)), AIActionLimits.ResultMessageMaxLength);
                response.NewId = data.ValueKind == JsonValueKind.Number ? data.GetRawText() : null;
                response.Data = data.ValueKind is JsonValueKind.Object or JsonValueKind.Array ? data.GetRawText() : null;
            }
            catch (JsonException)
            {
                // an answer that is not JSON has no message to show: the caller uses its standard text
            }
        }

        #endregion POST Methods
    }
}
