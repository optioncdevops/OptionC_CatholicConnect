namespace CatholicConnect.Report.API
{
    /// <summary>
    /// Dependency injection registrations for the Report API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the two Dapper handlers (optionccom_parish and optionccom_ed), the report repository and service, the report engine (catalog,
        /// parameter binder, renderer and the report definitions) with its limits, and the validators used by the Report API.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">Application configuration (connection strings, Report limits, mail and file settings).</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDIServicesSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            // SQL Server through Dapper: ConnString (optionccom_parish: Diocese, Parish, ParishAcutis) and EDConnString (optionccom_ed: Event, Donor);
            // StoredProcedure.cs (procedure names) and Params.cs (parameter names) of the Infrastructure project
            services.AddScoped<IDapperHandler, DapperHandler>();
            services.AddScoped<IEDDapperHandler, EDDapperHandler>();

            // Infrastructure
            services.AddScoped<IReportRepository, ReportRepository>();

            // Application
            services.AddScoped<IReportService, ReportService>();

            // Report engine: the catalog of the registered definitions, the parameter binder, the gate (at most Report:MaxConcurrentRenders reports
            // read, built and exported at a time) and the DevExpress renderer; rows above Report:MaxRows are refused. A report is added by registering
            // its definition here: services.AddSingleton<IReportDefinition, {Report}Definition>();
            services.Configure<ReportSetting>(configuration.GetSection(ReportSetting.SectionName));
            services.AddSingleton<IReportCatalog, ReportCatalog>();
            services.AddSingleton<IReportParameterBinder, ReportParameterBinder>();
            services.AddSingleton<IReportGate, ReportGate>();
            services.AddSingleton<IReportRenderer, DevExpressReportRenderer>();

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Uploaded files (ApplicationFilePath:Doc_BasePath); reports are built in memory and never stored
            services.AddFileHandlerSetup(configuration);

            return services;
        }
    }
}
