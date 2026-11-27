var builder = AppEnvironment.CreateBuilder(args);

// Serilog: console + daily file (serilogs/), plus the audit database tables when AuditLogDB is reachable
builder.Host.AddSerilogConfiguration(builder.Environment.ContentRootPath, builder.Configuration.GetConnectionString(DBConnectionName.AuditLogDB), LogName.Report);

builder.Services.AddCommonServicesSetup();
builder.Services.AddFluentValidationSetup();
builder.Services.AddDIServicesSetup(builder.Configuration);
builder.Services.AddReportingSetup(builder.Environment);
builder.Services.AddSwaggerGenSetup(SwaggerModuleDoc.Report, typeof(Program).Assembly);
builder.Services.AddAuthenticationSetup(builder.Configuration);
// Report Portal (/reports): the report list and viewer pages, their Acutis sign-in and its rate limit (ReportPortal:Enabled)
builder.Services.AddReportPortalSetup(builder.Configuration);
builder.Services.AddCorsSetup(builder.Configuration, builder.Environment);

var app = builder.Build();

var swaggerGenOptions = app.Services.GetRequiredService<IOptions<SwaggerGenOptions>>().Value;
// DevExpress Reporting: the client resources of the report viewer
app.UseDevExpressControls();
app.UseCustomMiddlewareSetup();
app.UseCommonAppSetup(SwaggerModuleDoc.Report, swaggerGenOptions);
app.UseRateLimiter();
app.MapControllers();
app.MapApiHomeSetup(SwaggerModuleDoc.Report, swaggerGenOptions);

app.Run();
