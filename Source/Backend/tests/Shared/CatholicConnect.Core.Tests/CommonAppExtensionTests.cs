namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="CommonAppExtension"/>: the exception handler registration and the Swagger document list endpoint.
    /// </summary>
    public sealed class CommonAppExtensionTests
    {
        /// <summary>Status the terminal middleware of the tests answers with, so a test can tell the pipeline reached it.</summary>
        private const int TerminalStatus = StatusCodes.Status418ImATeapot;

        /// <summary>
        /// Builds Swagger options that hold the given document names.
        /// </summary>
        private static SwaggerGenOptions BuildSwaggerOptions(params string[] documentNames)
        {
            var options = new SwaggerGenOptions();
            foreach (string name in documentNames)
            {
                options.SwaggerDoc(name, new OpenApiInfo { Title = name, Version = SwaggerDocs.Version });
            }

            return options;
        }

        /// <summary>
        /// Builds a pipeline whose terminal middleware answers 418, then sends one request through it.
        /// </summary>
        private static async Task<DefaultHttpContext> SendAsync(ApplicationBuilder app, string method, string path)
        {
            app.Run(context =>
            {
                context.Response.StatusCode = TerminalStatus;
                return Task.CompletedTask;
            });
            var pipeline = app.Build();
            var httpContext = new DefaultHttpContext { RequestServices = app.ApplicationServices };
            httpContext.Request.Method = method;
            httpContext.Request.Path = path;
            httpContext.Response.Body = new MemoryStream();

            await pipeline(httpContext);

            return httpContext;
        }

        [Fact]
        public void UseCustomMiddlewareSetup_NullApp_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => CommonAppExtension.UseCustomMiddlewareSetup(null!));
        }

        [Fact]
        public async Task UseCustomMiddlewareSetup_ExceptionInThePipeline_AnswersInternalServerError()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            var provider = services.BuildServiceProvider();
            var app = new ApplicationBuilder(provider);
            app.UseCustomMiddlewareSetup();
            app.Run(_ => throw new InvalidOperationException("failure inside the pipeline"));
            var pipeline = app.Build();
            var httpContext = new DefaultHttpContext { RequestServices = provider };
            httpContext.Response.Body = new MemoryStream();

            await pipeline(httpContext);

            Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        }

        [Fact]
        public void UseSwaggerDocList_NullApp_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => CommonAppExtension.UseSwaggerDocList(null!, new SwaggerGenOptions()));
        }

        [Fact]
        public void UseSwaggerDocList_NullOptions_ThrowsArgumentNullException()
        {
            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());

            Assert.Throws<ArgumentNullException>(() => app.UseSwaggerDocList(null!));
        }

        [Fact]
        public async Task UseSwaggerDocList_GetOnTheListPath_ReturnsTheDocumentNamesAsAJsonArray()
        {
            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            app.UseSwaggerDocList(BuildSwaggerOptions("Auth", "User"));

            var httpContext = await SendAsync(app, HttpMethods.Get, SwaggerModuleDoc.DocListPath);

            Assert.Equal(StatusCodes.Status200OK, httpContext.Response.StatusCode);
            Assert.StartsWith("application/json", httpContext.Response.ContentType, StringComparison.Ordinal);
            httpContext.Response.Body.Position = 0;
            string[]? names = await JsonSerializer.DeserializeAsync<string[]>(httpContext.Response.Body);
            Assert.NotNull(names);
            Assert.Equal(["Auth", "User"], names.Order());
        }

        [Fact]
        public async Task UseSwaggerDocList_ListPathInOtherCase_StillReturnsTheList()
        {
            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            app.UseSwaggerDocList(BuildSwaggerOptions("Grant"));

            var httpContext = await SendAsync(app, HttpMethods.Get, SwaggerModuleDoc.DocListPath.ToUpperInvariant());

            Assert.Equal(StatusCodes.Status200OK, httpContext.Response.StatusCode);
        }

        [Fact]
        public async Task UseSwaggerDocList_PostOnTheListPath_PassesToTheNextMiddleware()
        {
            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            app.UseSwaggerDocList(BuildSwaggerOptions("Grant"));

            var httpContext = await SendAsync(app, HttpMethods.Post, SwaggerModuleDoc.DocListPath);

            Assert.Equal(TerminalStatus, httpContext.Response.StatusCode);
        }

        [Fact]
        public async Task UseSwaggerDocList_OtherPath_PassesToTheNextMiddleware()
        {
            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            app.UseSwaggerDocList(BuildSwaggerOptions("Grant"));

            var httpContext = await SendAsync(app, HttpMethods.Get, "/api/v1/Grant/GetGrants");

            Assert.Equal(TerminalStatus, httpContext.Response.StatusCode);
        }

        [Fact]
        public void UseCommonAppSetup_NullApp_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => CommonAppExtension.UseCommonAppSetup(null!, "Title", new SwaggerGenOptions()));
        }

        [Fact]
        public void UseCommonAppSetup_NullOptions_ThrowsArgumentNullException()
        {
            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());

            Assert.Throws<ArgumentNullException>(() => app.UseCommonAppSetup("Title", null!));
        }

        /// <summary>
        /// Starts a real local server whose only endpoints are the ones <see cref="CommonAppExtension.MapApiHomeSetup"/> maps.
        /// </summary>
        private static async Task<WebApplication> StartHomeHostAsync(string environmentName, string title, params string[] documentNames)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environmentName });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            var app = builder.Build();
            app.MapApiHomeSetup(title, BuildSwaggerOptions(documentNames));
            await app.StartAsync();

            return app;
        }

        /// <summary>
        /// Gets the address the local test server listens on.
        /// </summary>
        private static string AddressOf(WebApplication app)
        {
            return app.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>()
                .Features.Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()!.Addresses.First();
        }

        [Fact]
        public void MapApiHomeSetup_NullEndpoints_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => CommonAppExtension.MapApiHomeSetup(null!, "Grant", new SwaggerGenOptions()));
        }

        [Fact]
        public void MapApiHomeSetup_NullOptions_ThrowsArgumentNullException()
        {
            using var app = WebApplication.CreateBuilder().Build();

            Assert.Throws<ArgumentNullException>(() => app.MapApiHomeSetup("Grant", null!));
        }

        [Fact]
        public async Task MapApiHomeSetup_GetOnTheRoot_AnswersTheStartPageWithTheTwoChoices()
        {
            await using var app = await StartHomeHostAsync("Staging", "Grant", "Grant");
            using var client = new HttpClient();

            using var response = await client.GetAsync(new Uri(AddressOf(app) + "/"));
            string html = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
            Assert.Contains("<h1>Grant service</h1>", html, StringComparison.Ordinal);
            Assert.Contains("href=\"/swagger\"", html, StringComparison.Ordinal);
            Assert.Contains("href=\"/scalar\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("/health", html, StringComparison.Ordinal);
            Assert.Contains("Environment: Staging", html, StringComparison.Ordinal);
        }

        [Fact]
        public async Task MapApiHomeSetup_GetOnScalar_AnswersTheApiReferencePage()
        {
            await using var app = await StartHomeHostAsync("Staging", "Grant", "Grant", "Other");
            using var client = new HttpClient();

            using var response = await client.GetAsync(new Uri(AddressOf(app) + "/scalar"));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        }

        [Theory]
        [InlineData("Live", "/")]
        [InlineData("Live", "/scalar")]
        [InlineData("Pilot", "/")]
        [InlineData("Pilot", "/scalar")]
        public async Task MapApiHomeSetup_InLiveAndPilot_StillServesTheStartPageAndScalar(string environmentName, string path)
        {
            await using var app = await StartHomeHostAsync(environmentName, "Grant", "Grant");
            using var client = new HttpClient();

            using var response = await client.GetAsync(new Uri(AddressOf(app) + path));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
