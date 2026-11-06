namespace CatholicConnect.Gateway
{
    /// <summary>
    /// Rewrites proxied OpenAPI JSON so Try-it-out uses <c>/{service}/api/v1/...</c> instead of <c>/api/v1/...</c>.
    /// </summary>
    internal static class GatewayOpenApiRewrite
    {
        /// <summary>
        /// Sets <c>servers</c> on a swagger.json document loaded through a gateway service prefix.
        /// </summary>
        /// <param name="context">YARP response transform context.</param>
        /// <param name="servicePrefixes">Path prefixes of the registered services.</param>
        /// <returns>A task that completes when the response has been rewritten.</returns>
        internal static async ValueTask ApplyAsync(ResponseTransformContext context, IReadOnlyList<string> servicePrefixes)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(servicePrefixes);

            var response = context.ProxyResponse;
            if (response is null || !response.IsSuccessStatusCode || response.Content.Headers.ContentEncoding.Count > 0)
            {
                return;
            }

            string requestPath = context.HttpContext.Request.Path.Value ?? string.Empty;
            if (!requestPath.EndsWith("/swagger.json", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string? prefix = servicePrefixes.FirstOrDefault(candidate => requestPath.StartsWith($"{candidate}/", StringComparison.OrdinalIgnoreCase));
            if (prefix is null)
            {
                return;
            }

            string json = await response.Content.ReadAsStringAsync(context.CancellationToken);
            if (JsonNode.Parse(json) is not JsonObject document)
            {
                return;
            }

            document["servers"] = new JsonArray(new JsonObject { ["url"] = prefix });
            byte[] body = Encoding.UTF8.GetBytes(document.ToJsonString());

            context.SuppressResponseBody = true;
            context.HttpContext.Response.ContentLength = body.Length;
            await context.HttpContext.Response.Body.WriteAsync(body, context.CancellationToken);
        }
    }
}
