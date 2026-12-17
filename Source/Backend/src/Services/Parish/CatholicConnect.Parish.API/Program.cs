var builder = AppEnvironment.CreateBuilder(args);

// Serilog: console + daily file (serilogs/), plus the audit database tables when AuditLogDB is reachable
builder.Host.AddSerilogConfiguration(builder.Environment.ContentRootPath, builder.Configuration.GetConnectionString(DBConnectionName.AuditLogDB), LogName.Parish);

builder.Services.AddCommonServicesSetup();
builder.Services.AddFluentValidationSetup();
builder.Services.AddDIServicesSetup(builder.Configuration);
builder.Services.AddSwaggerGenSetup(SwaggerModuleDoc.Parish, typeof(Program).Assembly);
builder.Services.AddAuthenticationSetup(builder.Configuration);
builder.Services.AddTokenRevocation();
builder.Services.AddCorsSetup(builder.Configuration, builder.Environment);

var app = builder.Build();

var swaggerGenOptions = app.Services.GetRequiredService<IOptions<SwaggerGenOptions>>().Value;
app.UseCustomMiddlewareSetup();
app.UseCommonAppSetup(SwaggerModuleDoc.Parish, swaggerGenOptions);
app.UseRateLimiter();
app.MapControllers();
app.MapApiHomeSetup(SwaggerModuleDoc.Parish, swaggerGenOptions);

app.Run();
