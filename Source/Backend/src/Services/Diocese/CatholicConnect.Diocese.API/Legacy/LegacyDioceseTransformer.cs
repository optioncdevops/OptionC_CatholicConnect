namespace CatholicConnect.Diocese.API.Legacy
{
    /// <summary>
    /// Rewrites one forwarded call for the legacy OptionC Diocese API and its answer.
    /// Request: the route becomes the legacy route; the legacy scope parameters are always the ones of the caller's diocese link: every
    /// "dioceseId" and "siteLoginId" of the query string (any case, every copy) is dropped and the linked values are added, and the same
    /// properties of a JSON object body are overwritten (the legacy API reads its diocese from these parameters, not from its token, so a
    /// client value would reach another diocese); only the headers in RequestHeaders go on (no cookie, Origin, Referer, forwarded-for or
    /// portal token), with the legacy token as Authorization.
    /// Answer: a legacy 401, 403 or 5xx is not passed on (its body may hold exception text and a 401 would end the portal session): the
    /// caller gets 503 with "The School System Is Not Available. Please Try Again Later." and ReplacedLegacyStatus records the legacy status;
    /// any other legacy 4xx keeps its status but its body (legacy text, a ValidationProblemDetails) is replaced by a catalog message ("The Record Or
    /// File Was Not Found In The School System." for 404, else "The School System Could Not Accept This Request. ...") and RejectedLegacyStatus
    /// records it; any other answer is copied with only the headers in ResponseHeaders, plus nosniff, and a sandbox policy when it is not JSON.
    /// The JSON answer of a successful write (POST, PUT, DELETE) gets the shared success text in place of the legacy one ("Saved successfully.",
    /// "Updated successfully.", "Deleted successfully."), so the toast matches every other Diocese page; any other message is kept.
    /// </summary>
    /// <param name="legacyPath">The legacy route, "/api/v1/{Controller}/{Action}".</param>
    /// <param name="legacyToken">The legacy token of the caller's diocese.</param>
    /// <param name="link">The legacy identity of the caller's diocese.</param>
    public sealed class LegacyDioceseTransformer(string legacyPath, string legacyToken, LegacyDioceseLinkResult link): HttpTransformer
    {
        /// <summary>The scheme of the Authorization header the legacy API expects.</summary>
        private const string JwtBearerScheme = "Bearer";

        /// <summary>The legacy parameter that scopes a call to a diocese.</summary>
        private const string DioceseIdParameter = "dioceseId";

        /// <summary>The legacy parameter of the acting legacy user.</summary>
        private const string SiteLoginIdParameter = "siteLoginId";

        /// <summary>The media type of a JSON body.</summary>
        private const string JsonMediaType = "application/json";

        /// <summary>The older media type of a JSON body, which the legacy JSON reader also accepts.</summary>
        private const string TextJsonMediaType = "text/json";

        /// <summary>The suffix of a structured JSON media type (application/*+json), which the legacy JSON reader also accepts.</summary>
        private const string JsonSuffix = "+json";

        /// <summary>The separator between a media type and its parameters (charset).</summary>
        private const char MediaTypeParameterSeparator = ';';

        /// <summary>The property of the answer envelope that holds the message shown to the user.</summary>
        private const string StatusMessageProperty = "statusMessage";

        /// <summary>X-Content-Type-Options value: the browser must not guess another type than the one sent.</summary>
        private const string NoSniff = "nosniff";

        /// <summary>Content-Security-Policy value for an answer that is not JSON: a file opened from our origin runs no script.</summary>
        private const string Sandbox = "sandbox";

        /// <summary>The request headers sent on to the legacy API (the content headers travel with the body).</summary>
        private static readonly string[] _requestHeaders = [HeaderNames.Accept, HeaderNames.AcceptLanguage, HeaderNames.Authorization];

        /// <summary>The legacy answer headers passed back to the caller.</summary>
        private static readonly string[] _responseHeaders = [HeaderNames.ContentType, HeaderNames.ContentLength, HeaderNames.ContentDisposition, HeaderNames.ContentEncoding, HeaderNames.ContentLanguage, HeaderNames.CacheControl, HeaderNames.ETag, HeaderNames.LastModified];

        /// <summary>
        /// Gets the legacy status that was replaced by 503 (a legacy 401, 403 or 5xx), or null when the legacy answer was passed on.
        /// </summary>
        public int? ReplacedLegacyStatus { get; private set; }

        /// <summary>
        /// Gets the legacy 4xx status (other than 401 and 403) whose body was replaced by a catalog message, or null when there was none.
        /// </summary>
        public int? RejectedLegacyStatus { get; private set; }

        /// <summary>
        /// Gets the success message that replaces a recognised legacy success text (LegacyForwardResult.SuccessMessage, set by LegacyWriteGuard), or
        /// null to map the legacy text to the shared catalog text of the same outcome.
        /// </summary>
        public string? SuccessMessage { get; init; }

        /// <summary>
        /// Copies the incoming request, then points it at the legacy route, fixes the scope parameters and keeps only the allowed headers.
        /// </summary>
        /// <param name="httpContext">The incoming request.</param>
        /// <param name="proxyRequest">The request sent to the legacy API.</param>
        /// <param name="destinationPrefix">The legacy API address (LegacyDioceseApi:BaseUrl).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>A task that completes when the request is ready.</returns>
        public override async ValueTask TransformRequestAsync(HttpContext httpContext, HttpRequestMessage proxyRequest, string destinationPrefix, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            ArgumentNullException.ThrowIfNull(proxyRequest);

            // A JSON body is rewritten on HttpContext.Request before the base copies the request (YARP does not allow replacing the outgoing content).
            // Every JSON media type the legacy reader accepts is rewritten (application/json, text/json, application/*+json; security review 2026-11-19).
            string mediaType = (httpContext.Request.ContentType ?? string.Empty).Split(MediaTypeParameterSeparator)[0].Trim();
            if (mediaType.Equals(JsonMediaType, StringComparison.OrdinalIgnoreCase) || mediaType.Equals(TextJsonMediaType, StringComparison.OrdinalIgnoreCase) || mediaType.EndsWith(JsonSuffix, StringComparison.OrdinalIgnoreCase))
            {
                using var buffer = new MemoryStream();
                await httpContext.Request.Body.CopyToAsync(buffer, cancellationToken);
                byte[] body = buffer.ToArray();
                JsonNode? root;
                try
                {
                    root = body.Length == 0 ? null : JsonNode.Parse(body);
                }
                catch (JsonException)
                {
                    root = null;
                }

                if (root is JsonObject json)
                {
                    string[] scopeKeys = [.. json.Select(property => property.Key).Where(key => string.Equals(key, DioceseIdParameter, StringComparison.OrdinalIgnoreCase) || string.Equals(key, SiteLoginIdParameter, StringComparison.OrdinalIgnoreCase))];
                    if (scopeKeys.Length > 0)
                    {
                        foreach (string key in scopeKeys)
                        {
                            json.Remove(key);
                        }

                        json[DioceseIdParameter] = link.LegacyDioceseId;
                        json[SiteLoginIdParameter] = link.LegacySiteLoginId.GetValueOrDefault();
                        body = Encoding.UTF8.GetBytes(json.ToJsonString());
                    }
                }

                httpContext.Request.Body = new MemoryStream(body);
                httpContext.Request.ContentLength = body.Length;
            }

            await base.TransformRequestAsync(httpContext, proxyRequest, destinationPrefix, cancellationToken);

            string dioceseId = ConversionHelper.ToText(link.LegacyDioceseId);
            string siteLoginId = ConversionHelper.ToText(link.LegacySiteLoginId.GetValueOrDefault());
            var query = httpContext.Request.Query
                .Where(pair => !string.Equals(pair.Key, DioceseIdParameter, StringComparison.OrdinalIgnoreCase) && !string.Equals(pair.Key, SiteLoginIdParameter, StringComparison.OrdinalIgnoreCase))
                .SelectMany(pair => pair.Value.Select(value => new KeyValuePair<string, string?>(pair.Key, value)))
                .Append(new KeyValuePair<string, string?>(DioceseIdParameter, dioceseId))
                .Append(new KeyValuePair<string, string?>(SiteLoginIdParameter, siteLoginId));
            proxyRequest.RequestUri = RequestUtilities.MakeDestinationAddress(destinationPrefix, new PathString(legacyPath), QueryString.Create(query));

            foreach (string name in proxyRequest.Headers.Select(header => header.Key).Where(name => !_requestHeaders.Contains(name, StringComparer.OrdinalIgnoreCase)).ToArray())
            {
                proxyRequest.Headers.Remove(name);
            }

            proxyRequest.Headers.Authorization = new AuthenticationHeaderValue(JwtBearerScheme, legacyToken);
            proxyRequest.Headers.Host = null;
        }

        /// <summary>
        /// Passes the legacy answer back with only the allowed headers, or replaces a legacy 401, 403 or 5xx by the catalog 503 and the body of any
        /// other legacy 4xx by a catalog message with the same status.
        /// </summary>
        /// <param name="httpContext">The response to the caller.</param>
        /// <param name="proxyResponse">The legacy answer, or null when the call failed.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True to copy the legacy body; false when the answer was replaced.</returns>
        public override async ValueTask<bool> TransformResponseAsync(HttpContext httpContext, HttpResponseMessage? proxyResponse, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            int status = proxyResponse is null ? 0 : (int)proxyResponse.StatusCode;
            if (status is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden or >= StatusCodes.Status500InternalServerError)
            {
                ReplacedLegacyStatus = status;
                httpContext.Response.StatusCode = DioceseErrorCodes.LegacyApiUnavailable;
                await httpContext.Response.WriteAsJsonAsync(new ResultArgs { StatusCode = DioceseErrorCodes.LegacyApiUnavailable, StatusMessage = DioceseMessages.LegacyApiUnavailable }, cancellationToken);
                return false;
            }

            if (status is >= StatusCodes.Status400BadRequest and < StatusCodes.Status500InternalServerError)
            {
                RejectedLegacyStatus = status;
                httpContext.Response.StatusCode = status;
                await httpContext.Response.WriteAsJsonAsync(new ResultArgs { StatusCode = status, StatusMessage = status == StatusCodes.Status404NotFound ? LegacyDioceseMessages.LegacyRecordNotFound : LegacyDioceseMessages.LegacyRequestRejected }, cancellationToken);
                return false;
            }

            string[] ownHeaders = [.. httpContext.Response.Headers.Keys];
            bool copyBody = await base.TransformResponseAsync(httpContext, proxyResponse, cancellationToken);
            foreach (string name in httpContext.Response.Headers.Keys.Where(name => !ownHeaders.Contains(name, StringComparer.OrdinalIgnoreCase) && !_responseHeaders.Contains(name, StringComparer.OrdinalIgnoreCase)).ToArray())
            {
                httpContext.Response.Headers.Remove(name);
            }

            httpContext.Response.Headers.XContentTypeOptions = NoSniff;
            bool isJson = (httpContext.Response.ContentType ?? string.Empty).StartsWith(JsonMediaType, StringComparison.OrdinalIgnoreCase);
            if (!isJson)
            {
                httpContext.Response.Headers.ContentSecurityPolicy = Sandbox;
            }

            string method = httpContext.Request.Method;
            bool isWrite = HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsDelete(method);
            if (!copyBody || !isWrite || !isJson || proxyResponse is null || proxyResponse.Content.Headers.ContentEncoding.Count > 0)
            {
                return copyBody;
            }

            // A successful write: the legacy success text ("Saved Successfully.", "Updated Successfully.", "Deleted Successfully.") becomes the
            // shared catalog text, or SuccessMessage when the guard knows the legacy text names the wrong outcome; any other text stays as it came.
            byte[] answer = await proxyResponse.Content.ReadAsByteArrayAsync(cancellationToken);
            JsonObject? json;
            try
            {
                json = answer.Length == 0 ? null : JsonNode.Parse(answer) as JsonObject;
            }
            catch (JsonException)
            {
                json = null;
            }

            string? key = json?.Select(property => property.Key).FirstOrDefault(name => string.Equals(name, StatusMessageProperty, StringComparison.OrdinalIgnoreCase));
            string? legacyMessage = key is not null && json![key] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
            string? catalogMessage = string.Equals(legacyMessage, LegacyDioceseMessages.LegacySavedSuccessfully, StringComparison.OrdinalIgnoreCase) ? ErrorMessages.SavedSuccessfully
                : string.Equals(legacyMessage, LegacyDioceseMessages.LegacyUpdatedSuccessfully, StringComparison.OrdinalIgnoreCase) ? ErrorMessages.UpdatedSuccessfully
                : string.Equals(legacyMessage, LegacyDioceseMessages.LegacyDeletedSuccessfully, StringComparison.OrdinalIgnoreCase) ? ErrorMessages.DeleteSuccess
                : null;
            if (json is not null && key is not null && catalogMessage is not null)
            {
                json[key] = SuccessMessage ?? catalogMessage;
                answer = Encoding.UTF8.GetBytes(json.ToJsonString());
            }

            httpContext.Response.ContentLength = answer.Length;
            await httpContext.Response.Body.WriteAsync(answer, cancellationToken);
            return false;
        }
    }
}
