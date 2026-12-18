namespace CatholicConnect.Diocese.API.Tests.Legacy
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseTransformer"/>: the legacy route, the scope parameters forced to the caller's diocese link (query
    /// string in any case and every copy, JSON body), only the allowed request headers with the legacy token, a legacy 401, 403 or 5xx replaced
    /// by the catalog 503, and only the allowed answer headers with nosniff and a sandbox for a file.
    /// </summary>
    public class LegacyDioceseTransformerTests
    {
        private static readonly LegacyDioceseLinkResult _link = new() { LegacyDioceseId = 77, LegacySiteLoginId = 900 };

        private static LegacyDioceseTransformer Transformer()
        {
            return new LegacyDioceseTransformer("/api/v1/CatholicSchool/GetDetails", "legacy-token", _link);
        }

        private static DefaultHttpContext Incoming(string query)
        {
            var context = new DefaultHttpContext();
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = "/api/v1/Legacy/CatholicSchool/GetDetails";
            context.Request.QueryString = new QueryString(query);
            context.Request.Headers.Authorization = "Bearer our-portal-token";
            context.Request.Headers.Cookie = "session=abc";
            context.Request.Headers.Origin = "http://localhost:5183";
            context.Request.Headers.Referer = "http://localhost:5183/catholic-schools";
            context.Request.Headers["X-Forwarded-For"] = "10.0.0.9";
            context.Request.Headers["X-Custom"] = "x";
            context.Request.Headers.Accept = "application/json";
            return context;
        }

        private static async Task<HttpRequestMessage> TransformAsync(DefaultHttpContext context)
        {
            var proxyRequest = new HttpRequestMessage();
            await Transformer().TransformRequestAsync(context, proxyRequest, "http://legacy.test", CancellationToken.None);
            return proxyRequest;
        }

        [Fact]
        public async Task TransformRequestAsync_PointsAtTheLegacyRouteAndAddsTheLinkedScope()
        {
            using var proxyRequest = await TransformAsync(Incoming("?schoolId=12&type=school"));

            Assert.Equal("http://legacy.test/api/v1/CatholicSchool/GetDetails?schoolId=12&type=school&dioceseId=77&siteLoginId=900", proxyRequest.RequestUri!.ToString());
        }

        [Theory]
        [InlineData("?dioceseId=999&schoolId=12")]
        [InlineData("?DIOCESEID=999&schoolId=12&dioceseid=5")]
        [InlineData("?schoolId=12&siteLoginId=1&SiteLoginID=2&dioceseId=999")]
        public async Task TransformRequestAsync_AnotherDioceseInTheQuery_IsReplacedByTheLinkedOne(string query)
        {
            using var proxyRequest = await TransformAsync(Incoming(query));

            Assert.Equal("http://legacy.test/api/v1/CatholicSchool/GetDetails?schoolId=12&dioceseId=77&siteLoginId=900", proxyRequest.RequestUri!.ToString());
        }

        [Fact]
        public async Task TransformRequestAsync_KeepsOnlyTheAllowedHeadersWithTheLegacyToken()
        {
            using var proxyRequest = await TransformAsync(Incoming("?schoolId=12"));

            Assert.Equal("Bearer", proxyRequest.Headers.Authorization!.Scheme);
            Assert.Equal("legacy-token", proxyRequest.Headers.Authorization.Parameter);
            Assert.Equal(["Accept", "Authorization"], proxyRequest.Headers.Select(header => header.Key).Order());
            Assert.Null(proxyRequest.Headers.Host);
        }

        [Theory]
        [InlineData("application/json; charset=utf-8")]
        [InlineData("text/json")]
        [InlineData("application/problem+json")]
        public async Task TransformRequestAsync_JsonBodyWithAnotherDiocese_GetsTheLinkedScope(string contentType)
        {
            var context = Incoming(string.Empty);
            context.Request.Method = HttpMethods.Post;
            context.Request.ContentType = contentType;
            byte[] sent = Encoding.UTF8.GetBytes("{\"notificationId\":4,\"DioceseId\":999,\"siteloginid\":1}");
            context.Request.Body = new MemoryStream(sent);
            context.Request.ContentLength = sent.Length;

            using var proxyRequest = await TransformAsync(context);

            string forwarded = await new StreamReader(context.Request.Body).ReadToEndAsync();
            var json = JsonNode.Parse(forwarded)!.AsObject();
            Assert.Equal(4, (int)json["notificationId"]!);
            Assert.Equal(77, (int)json["dioceseId"]!);
            Assert.Equal(900, (long)json["siteLoginId"]!);
            Assert.Equal(3, json.Count);
            Assert.Equal(Encoding.UTF8.GetByteCount(forwarded), context.Request.ContentLength);
        }

        [Fact]
        public async Task TransformRequestAsync_JsonBodyWithoutScope_IsSentUnchanged()
        {
            var context = Incoming(string.Empty);
            context.Request.Method = HttpMethods.Post;
            context.Request.ContentType = "application/json";
            const string sent = "{\"name\":\"Group\",\"schoolIds\":[1,2]}";
            context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(sent));
            context.Request.ContentLength = sent.Length;

            using var proxyRequest = await TransformAsync(context);

            Assert.Equal(sent, await new StreamReader(context.Request.Body).ReadToEndAsync());
            Assert.Equal(sent.Length, context.Request.ContentLength);
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.BadGateway)]
        public async Task TransformResponseAsync_LegacyFailure_IsReplacedByTheCatalog503(HttpStatusCode legacyStatus)
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            using var legacyAnswer = new HttpResponseMessage(legacyStatus) { Content = new StringContent("{\"details\":\"SqlException: Invalid column name\"}") };
            var transformer = Transformer();

            bool copyBody = await transformer.TransformResponseAsync(context, legacyAnswer, CancellationToken.None);

            Assert.False(copyBody);
            Assert.Equal((int)legacyStatus, transformer.ReplacedLegacyStatus);
            Assert.Equal(DioceseErrorCodes.LegacyApiUnavailable, context.Response.StatusCode);
            context.Response.Body.Position = 0;
            string body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            Assert.Contains(DioceseMessages.LegacyApiUnavailable, body, StringComparison.Ordinal);
            Assert.DoesNotContain("SqlException", body, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest, LegacyDioceseMessages.LegacyRequestRejected)]
        [InlineData(HttpStatusCode.Conflict, LegacyDioceseMessages.LegacyRequestRejected)]
        [InlineData(HttpStatusCode.NotFound, LegacyDioceseMessages.LegacyRecordNotFound)]
        public async Task TransformResponseAsync_LegacyRefusal_KeepsItsStatusWithACatalogMessage(HttpStatusCode legacyStatus, string message)
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            using var legacyAnswer = new HttpResponseMessage(legacyStatus) { Content = new StringContent("{\"statusMessage\":\"The request was invalid or cannot be served. The exact error should be explained\"}") };
            var transformer = Transformer();

            bool copyBody = await transformer.TransformResponseAsync(context, legacyAnswer, CancellationToken.None);

            Assert.False(copyBody);
            Assert.Null(transformer.ReplacedLegacyStatus);
            Assert.Equal((int)legacyStatus, transformer.RejectedLegacyStatus);
            Assert.Equal((int)legacyStatus, context.Response.StatusCode);
            context.Response.Body.Position = 0;
            string body = await new StreamReader(context.Response.Body).ReadToEndAsync();
            Assert.Contains(message, body, StringComparison.Ordinal);
            Assert.DoesNotContain("exact error", body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task TransformResponseAsync_KeepsOnlyTheAllowedLegacyHeadersAndOurOwn()
        {
            var context = new DefaultHttpContext();
            context.Response.Headers.AccessControlAllowOrigin = "http://localhost:5183";
            using var legacyAnswer = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
            legacyAnswer.Headers.Add("Set-Cookie", "legacy=1");
            legacyAnswer.Headers.Add("X-Powered-By", "ASP.NET");
            legacyAnswer.Headers.Add("Server", "Kestrel");
            legacyAnswer.Headers.Add("WWW-Authenticate", "Bearer");
            var transformer = Transformer();

            bool copyBody = await transformer.TransformResponseAsync(context, legacyAnswer, CancellationToken.None);

            Assert.True(copyBody);
            Assert.Null(transformer.ReplacedLegacyStatus);
            Assert.False(context.Response.Headers.ContainsKey("Set-Cookie"));
            Assert.False(context.Response.Headers.ContainsKey("X-Powered-By"));
            Assert.False(context.Response.Headers.ContainsKey("Server"));
            Assert.False(context.Response.Headers.ContainsKey("WWW-Authenticate"));
            Assert.Equal("http://localhost:5183", context.Response.Headers.AccessControlAllowOrigin.ToString());
            Assert.StartsWith("application/json", context.Response.ContentType, StringComparison.Ordinal);
            Assert.Equal("nosniff", context.Response.Headers.XContentTypeOptions.ToString());
            Assert.False(context.Response.Headers.ContainsKey("Content-Security-Policy"));
        }

        /// <summary>
        /// Runs a 200 JSON legacy answer through the transformer for a call with the given verb and returns whether the legacy body is copied,
        /// the body written by the transformer (empty when the legacy body is copied) and the response.
        /// </summary>
        /// <param name="method">The HTTP verb of the incoming call.</param>
        /// <param name="legacyBody">The legacy JSON answer.</param>
        /// <param name="successMessage">The override set by the write guard, or null.</param>
        /// <returns>The copy flag, the written body and the context.</returns>
        private static async Task<(bool CopyBody, JsonObject Body, DefaultHttpContext Context)> WriteAnswerAsync(string method, string legacyBody, string? successMessage)
        {
            var context = new DefaultHttpContext();
            context.Request.Method = method;
            context.Response.Body = new MemoryStream();
            using var legacyAnswer = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(legacyBody, Encoding.UTF8, "application/json") };
            var transformer = new LegacyDioceseTransformer("/api/v1/SchoolGroup/UpdateSchoolGroup", "legacy-token", _link) { SuccessMessage = successMessage };

            bool copyBody = await transformer.TransformResponseAsync(context, legacyAnswer, CancellationToken.None);

            context.Response.Body.Position = 0;
            string written = await new StreamReader(context.Response.Body).ReadToEndAsync();
            return (copyBody, written.Length == 0 ? new JsonObject() : JsonNode.Parse(written)!.AsObject(), context);
        }

        [Theory]
        [InlineData("POST", "Saved Successfully.", ErrorMessages.SavedSuccessfully)]
        [InlineData("POST", "Updated Successfully.", ErrorMessages.UpdatedSuccessfully)]
        [InlineData("DELETE", "Deleted Successfully.", ErrorMessages.DeleteSuccess)]
        [InlineData("PUT", "updated successfully.", ErrorMessages.UpdatedSuccessfully)]
        public async Task TransformResponseAsync_SuccessfulWrite_GetsTheCatalogSuccessText(string method, string legacyMessage, string expected)
        {
            var (copyBody, body, context) = await WriteAnswerAsync(method, "{\"statusCode\":200,\"statusMessage\":\"" + legacyMessage + "\",\"resultData\":{\"id\":5}}", null);

            Assert.False(copyBody);
            Assert.Equal(expected, body["statusMessage"]!.GetValue<string>());
            Assert.Equal(200, body["statusCode"]!.GetValue<int>());
            Assert.Equal(5, body["resultData"]!["id"]!.GetValue<int>());
            Assert.Equal(context.Response.Body.Length, context.Response.ContentLength);
        }

        [Fact]
        public async Task TransformResponseAsync_SuccessfulWriteWithAnOverride_GetsTheOverride()
        {
            var (_, body, _) = await WriteAnswerAsync(HttpMethods.Post, "{\"statusCode\":200,\"statusMessage\":\"Saved Successfully.\"}", ErrorMessages.UpdatedSuccessfully);

            Assert.Equal(ErrorMessages.UpdatedSuccessfully, body["statusMessage"]!.GetValue<string>());
        }

        [Fact]
        public async Task TransformResponseAsync_WriteWithAnotherMessage_KeepsTheLegacyMessageEvenWithAnOverride()
        {
            var (copyBody, body, _) = await WriteAnswerAsync(HttpMethods.Post, "{\"statusCode\":203,\"statusMessage\":\"Unable to save record.\"}", ErrorMessages.UpdatedSuccessfully);

            Assert.False(copyBody);
            Assert.Equal("Unable to save record.", body["statusMessage"]!.GetValue<string>());
        }

        [Fact]
        public async Task TransformResponseAsync_ARead_IsCopiedUnchanged()
        {
            var (copyBody, body, _) = await WriteAnswerAsync(HttpMethods.Get, "{\"statusCode\":200,\"statusMessage\":\"Saved Successfully.\"}", null);

            Assert.True(copyBody);
            Assert.Empty(body);
        }

        [Fact]
        public async Task TransformResponseAsync_AFile_GetsNosniffAndASandbox()
        {
            var context = new DefaultHttpContext();
            using var legacyAnswer = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) };
            legacyAnswer.Content.Headers.ContentType = new MediaTypeHeaderValue("text/html");
            legacyAnswer.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline") { FileName = "a.html" };

            await Transformer().TransformResponseAsync(context, legacyAnswer, CancellationToken.None);

            Assert.Equal("nosniff", context.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal("sandbox", context.Response.Headers.ContentSecurityPolicy.ToString());
            Assert.True(context.Response.Headers.ContainsKey("Content-Disposition"));
        }
    }
}
