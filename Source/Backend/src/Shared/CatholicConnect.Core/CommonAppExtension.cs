namespace CatholicConnect.Core
{
    /// <summary>
    /// Extension methods that configure the shared HTTP request pipeline (Swagger, CORS, authentication, exception handling) of every API host.
    /// </summary>
    public static class CommonAppExtension
    {
        /// <summary>
        /// Adds the global exception handler; call it first so it wraps the rest of the pipeline.
        /// </summary>
        /// <param name="app">Application builder being configured.</param>
        /// <returns>The configured application builder.</returns>
        public static IApplicationBuilder UseCustomMiddlewareSetup(this IApplicationBuilder app)
        {
            ArgumentNullException.ThrowIfNull(app);

            app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
            return app;
        }

        /// <summary>
        /// Serves the names of this service's Swagger documents as a JSON array on <c>SwaggerModuleDoc.DocListPath</c>,
        /// so the gateway can list them without per-service configuration.
        /// </summary>
        /// <param name="app">Application builder being configured.</param>
        /// <param name="swaggerGenOptions">Swagger generator options whose registered documents are listed.</param>
        /// <returns>The configured application builder.</returns>
        public static IApplicationBuilder UseSwaggerDocList(this IApplicationBuilder app, SwaggerGenOptions swaggerGenOptions)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(swaggerGenOptions);

            string[] documentNames = [.. swaggerGenOptions.SwaggerGeneratorOptions.SwaggerDocs.Keys];

            app.Use(async (context, next) =>
            {
                if (HttpMethods.IsGet(context.Request.Method)
                    && context.Request.Path.Equals(SwaggerModuleDoc.DocListPath, StringComparison.OrdinalIgnoreCase))
                {
                    await context.Response.WriteAsJsonAsync(documentNames);
                    return;
                }

                await next(context);
            });

            return app;
        }

        /// <summary>
        /// Adds Swagger (one endpoint per registered document), CORS, authentication and authorization to the request pipeline.
        /// </summary>
        /// <remarks>
        /// HTTPS redirection is deliberately not added: the services run behind the gateway or IIS, which terminate TLS.
        /// </remarks>
        /// <param name="app">Application builder being configured.</param>
        /// <param name="swaggerTitle">Browser title shown by Swagger UI.</param>
        /// <param name="swaggerGenOptions">Swagger generator options whose registered documents become Swagger UI endpoints.</param>
        /// <returns>The configured application builder.</returns>
        public static IApplicationBuilder UseCommonAppSetup(this IApplicationBuilder app, string swaggerTitle, SwaggerGenOptions swaggerGenOptions)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(swaggerGenOptions);

            if (SwaggerExposure.IsEnabled(app.ApplicationServices.GetRequiredService<IHostEnvironment>()))
            {
                app.UseSwaggerDocList(swaggerGenOptions);
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    foreach (string documentName in swaggerGenOptions.SwaggerGeneratorOptions.SwaggerDocs.Keys)
                    {
                        options.SwaggerEndpoint($"/swagger/{documentName}/swagger.json", documentName);
                    }

                    options.DocumentTitle = swaggerTitle;
                    options.DocExpansion(DocExpansion.List);
                    options.DefaultModelExpandDepth(-1);
                    options.DisplayRequestDuration();
                    options.RoutePrefix = "swagger";
                    options.EnableDeepLinking();
                });
            }

            app.UseCors(CorsPolicy.AllowSpecificOrigins);
            app.UseAuthentication();
            app.UseMiddleware<LoggingContextMiddleware>();
            app.UseAuthorization();

            return app;
        }

        /// <summary>
        /// Maps the start page of a service at "/" (a choice between the Swagger UI and Scalar) and the
        /// Scalar API reference at "/scalar", one Scalar document per registered Swagger document. Outside Development and Staging nothing is mapped
        /// (<see cref="SwaggerExposure"/>, security review L4).
        /// </summary>
        /// <remarks>
        /// The host's launch profiles carry <c>launchUrl</c> with an empty value (the key must be present), so starting a service from Visual Studio or <c>dotnet run</c>
        /// opens this page and the developer picks Swagger or Scalar. (Left out, Visual Studio would open /swagger on its own.)
        /// </remarks>
        /// <param name="endpoints">Endpoint route builder being configured (the web application).</param>
        /// <param name="title">Name of the service shown as the page heading and the Scalar title.</param>
        /// <param name="swaggerGenOptions">Swagger generator options whose registered documents become Scalar documents.</param>
        /// <returns>The configured endpoint route builder.</returns>
        public static IEndpointRouteBuilder MapApiHomeSetup(this IEndpointRouteBuilder endpoints, string title, SwaggerGenOptions swaggerGenOptions)
        {
            ArgumentNullException.ThrowIfNull(endpoints);
            ArgumentNullException.ThrowIfNull(swaggerGenOptions);

            var environment = endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>();
            if (!SwaggerExposure.IsEnabled(environment))
            {
                return endpoints;
            }

            string[] documentNames = [.. swaggerGenOptions.SwaggerGeneratorOptions.SwaggerDocs.Keys];
            string environmentName = environment.EnvironmentName;
            string html = ApiStartPage.Html(new ApiStartPageModel(
                $"{title} service",
                "Pick how you want to explore this service's API.",
                [
                    new ApiStartPageLink(ApiStartPage.SwaggerName, ApiStartPage.SwaggerDescription, "/swagger"),
                    new ApiStartPageLink(ApiStartPage.ScalarName, ApiStartPage.ScalarDescription, "/scalar")
                ],
                string.Empty,
                string.Empty,
                [],
                $"Environment: {environmentName}"));

            endpoints.MapGet("/", () => Results.Content(html, "text/html")).ExcludeFromDescription();
            endpoints.MapScalarApiReference("/scalar", options =>
            {
                options.WithTitle(title);
                bool isFirst = true;
                foreach (string documentName in documentNames)
                {
                    options.AddDocument(documentName, title: documentName, routePattern: $"/swagger/{documentName}/swagger.json", isDefault: isFirst);
                    isFirst = false;
                }
            });

            return endpoints;
        }
    }
}
