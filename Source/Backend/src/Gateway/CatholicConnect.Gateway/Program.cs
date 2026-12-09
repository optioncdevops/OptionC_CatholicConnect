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

// Limits the request body size to prevent denial of service through huge uploads; the upload paths a service lists
// (Gateway:Services:{name}:UploadRoutes) get their own limit in the proxy pipeline below.
builder.Services.Configure<KestrelServerOptions>(options => options.Limits.MaxRequestBodySize = GatewayUploadLimits.DefaultMaxRequestBodySize);

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicy.AllowSpecificOrigins);

// Service documents are discovered from each service at runtime (GET /swagger/docs.json), not configured here.
app.UseGatewaySwaggerUi();
app.MapScalarApiReference("/scalar", GatewayScalarUi.ConfigureAsync);

// The default proxy pipeline (session affinity, load balancing, passive health checks) with the upload limit step first.
app.MapReverseProxy(pipeline =>
{
    pipeline.Use(GatewayUploadLimits.ApplyAsync);
    pipeline.UseSessionAffinity();
    pipeline.UseLoadBalancing();
    pipeline.UsePassiveHealthChecks();
});

app.MapGet("/", () => Results.Content(GatewayStartPage.Html(app.Configuration), "text/html")).ExcludeFromDescription();

app.Run();
