var builder = AppEnvironment.CreateBuilder(args);

// Serilog: console + daily file (the gateway has no audit database)
builder.Host.AddSerilogConfiguration(builder.Environment.ContentRootPath, null, LogName.Gateway);

var services = GatewayServiceCatalog.Load(builder.Configuration);
var (routes, clusters) = GatewayServiceCatalog.BuildProxy(services);
string[] servicePrefixes = [.. services.Select(service => service.PathPrefix)];

builder.Services.AddReverseProxy()
    .LoadFromMemory(routes, clusters)
    .AddTransforms(context => context.AddResponseTransform(transformContext => GatewayOpenApiRewrite.ApplyAsync(transformContext, servicePrefixes)));

// Discovers each service's Swagger documents for the Swagger UI and Scalar pages
builder.Services.AddSingleton<GatewayDocsCatalog>();

builder.Services.Configure<ForwardedHeadersOptions>(options => options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
builder.Services.AddCorsSetup(builder.Configuration, builder.Environment);

// Limits the request body size to prevent denial of service through huge uploads.
builder.Services.Configure<KestrelServerOptions>(options => options.Limits.MaxRequestBodySize = 10 * 1024 * 1024);

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicy.AllowSpecificOrigins);

// Service documents are discovered from each service at runtime (GET /swagger/docs.json), not configured here.
bool docsEnabled = SwaggerExposure.IsEnabled(app.Environment);
if (docsEnabled)
{
    app.UseGatewaySwaggerUi();
    app.MapScalarApiReference("/scalar", GatewayScalarUi.ConfigureAsync);
}

app.MapReverseProxy();

app.MapGet("/", () => Results.Content(GatewayStartPage.Html(app.Configuration, docsEnabled), "text/html")).ExcludeFromDescription();

app.Run();
