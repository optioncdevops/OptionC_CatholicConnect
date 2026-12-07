var builder = AppEnvironment.CreateBuilder(args);

// Serilog: console + daily file (serilogs/), plus the audit database tables when AuditLogDB is reachable
builder.Host.AddSerilogConfiguration(builder.Environment.ContentRootPath, builder.Configuration.GetConnectionString(DBConnectionName.AuditLogDB), LogName.Event);

builder.Services.AddCommonServicesSetup();
builder.Services.AddFluentValidationSetup();
builder.Services.AddDIServicesSetup(builder.Configuration);
builder.Services.AddSwaggerGenSetup(SwaggerModuleDoc.Event, typeof(Program).Assembly);
builder.Services.AddAuthenticationSetup(builder.Configuration);
builder.Services.AddParticipantAuthentication(builder.Configuration);
builder.Services.AddTokenRevocation();
builder.Services.AddCorsSetup(builder.Configuration, builder.Environment);
builder.Services.AddPublicRateLimit(builder.Configuration);

var app = builder.Build();

var swaggerGenOptions = app.Services.GetRequiredService<IOptions<SwaggerGenOptions>>().Value;
app.UseCustomMiddlewareSetup();
app.UseCommonAppSetup(SwaggerModuleDoc.Event, swaggerGenOptions);
app.UseRateLimiter();
app.MapControllers();
app.MapApiHomeSetup(SwaggerModuleDoc.Event, swaggerGenOptions);

app.Run();
