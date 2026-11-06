namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewayOpenApiRewrite"/>: the <c>servers</c> entry added to proxied swagger.json documents.
    /// </summary>
    public class GatewayOpenApiRewriteTests
    {
        private const string Document = /*lang=json,strict*/ "{\"openapi\":\"3.0.1\",\"info\":{\"title\":\"Grant\"},\"paths\":{}}";

        [Fact]
        public async Task ApplyAsync_NullContext_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => GatewayOpenApiRewrite.ApplyAsync(null!, ["/grant"]).AsTask());
        }

        [Fact]
        public async Task ApplyAsync_NullPrefixes_ThrowsArgumentNullException()
        {
            (var context, _) = Create("/grant/swagger/Grant/swagger.json", Document);

            await Assert.ThrowsAsync<ArgumentNullException>(() => GatewayOpenApiRewrite.ApplyAsync(context, null!).AsTask());
        }

        [Fact]
        public async Task ApplyAsync_SwaggerJsonOfAService_WritesTheDocumentWithServersSetToThePrefix()
        {
            (var context, var body) = Create("/grant/swagger/Grant/swagger.json", Document);

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/auth", "/grant"]);

            var rewritten = ReadBody(body);
            Assert.True(context.SuppressResponseBody);
            var server = Assert.IsType<JsonObject>(Assert.Single(rewritten["servers"]!.AsArray()));
            Assert.Equal("/grant", server["url"]!.GetValue<string>());
            Assert.Equal("3.0.1", rewritten["openapi"]!.GetValue<string>());
            Assert.Equal("Grant", rewritten["info"]!["title"]!.GetValue<string>());
            Assert.Equal(body.Length, context.HttpContext.Response.ContentLength);
        }

        [Fact]
        public async Task ApplyAsync_DocumentAlreadyHasServers_ReplacesThem()
        {
            const string withServers = /*lang=json,strict*/ "{\"openapi\":\"3.0.1\",\"servers\":[{\"url\":\"http://old\"},{\"url\":\"http://older\"}]}";
            (var context, var body) = Create("/grant/swagger/Grant/swagger.json", withServers);

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant"]);

            var servers = ReadBody(body)["servers"]!.AsArray();
            Assert.Equal("/grant", Assert.Single(servers)!["url"]!.GetValue<string>());
        }

        [Fact]
        public async Task ApplyAsync_PathAndPrefixDifferInCase_StillMatches()
        {
            (var context, var body) = Create("/GRANT/swagger/Grant/SWAGGER.JSON", Document);

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant"]);

            Assert.True(context.SuppressResponseBody);
            Assert.Equal("/grant", ReadBody(body)["servers"]![0]!["url"]!.GetValue<string>());
        }

        [Fact]
        public async Task ApplyAsync_PathIsNotSwaggerJson_LeavesTheResponseAlone()
        {
            (var context, var body) = Create("/grant/api/v1/Grant/GetGrants", Document);

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant"]);

            Assert.False(context.SuppressResponseBody);
            Assert.Equal(0, body.Length);
        }

        [Fact]
        public async Task ApplyAsync_PathMatchesNoPrefix_LeavesTheResponseAlone()
        {
            (var context, var body) = Create("/other/swagger/Other/swagger.json", Document);

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant", "/auth"]);

            Assert.False(context.SuppressResponseBody);
            Assert.Equal(0, body.Length);
        }

        [Fact]
        public async Task ApplyAsync_PrefixIsOnlyTheStartOfAnotherSegment_LeavesTheResponseAlone()
        {
            (var context, var body) = Create("/grants/swagger/Grant/swagger.json", Document);

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant"]);

            Assert.False(context.SuppressResponseBody);
            Assert.Equal(0, body.Length);
        }

        [Fact]
        public async Task ApplyAsync_UpstreamAnswerIsNotSuccessful_LeavesTheResponseAlone()
        {
            (var context, var body) = Create("/grant/swagger/Grant/swagger.json", Document, HttpStatusCode.NotFound);

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant"]);

            Assert.False(context.SuppressResponseBody);
            Assert.Equal(0, body.Length);
        }

        [Fact]
        public async Task ApplyAsync_UpstreamResponseIsCompressed_LeavesTheResponseAlone()
        {
            (var context, var body) = Create("/grant/swagger/Grant/swagger.json", Document, contentEncoding: "gzip");

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant"]);

            Assert.False(context.SuppressResponseBody);
            Assert.Equal(0, body.Length);
        }

        [Fact]
        public async Task ApplyAsync_NoProxyResponse_LeavesTheResponseAlone()
        {
            (var context, var body) = Create("/grant/swagger/Grant/swagger.json", Document, includeResponse: false);

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant"]);

            Assert.False(context.SuppressResponseBody);
            Assert.Equal(0, body.Length);
        }

        [Fact]
        public async Task ApplyAsync_BodyIsAJsonArray_LeavesTheResponseAlone()
        {
            (var context, var body) = Create("/grant/swagger/Grant/swagger.json", "[1,2,3]");

            await GatewayOpenApiRewrite.ApplyAsync(context, ["/grant"]);

            Assert.False(context.SuppressResponseBody);
            Assert.Equal(0, body.Length);
        }

        private static (ResponseTransformContext Context, MemoryStream Body) Create(string requestPath, string json, HttpStatusCode status = HttpStatusCode.OK, string? contentEncoding = null, bool includeResponse = true)
        {
            var http = new DefaultHttpContext();
            http.Request.Path = requestPath;
            var body = new MemoryStream();
            http.Response.Body = body;

            HttpResponseMessage? response = null;
            if (includeResponse)
            {
                response = new HttpResponseMessage(status)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
                if (contentEncoding is not null)
                {
                    response.Content.Headers.ContentEncoding.Add(contentEncoding);
                }
            }

            return (new ResponseTransformContext { HttpContext = http, ProxyResponse = response }, body);
        }

        private static JsonObject ReadBody(MemoryStream body)
        {
            return JsonNode.Parse(Encoding.UTF8.GetString(body.ToArray()))!.AsObject();
        }
    }
}
