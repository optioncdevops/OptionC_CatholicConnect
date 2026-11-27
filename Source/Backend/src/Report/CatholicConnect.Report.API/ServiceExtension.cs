namespace CatholicConnect.Report.API
{
    /// <summary>
    /// Dependency injection registrations for the Report API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the Report API.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">Application configuration (connection string, mail and file settings).</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDIServicesSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            // SQL Server through Dapper: QueryText.cs (SQL text), StoredProcedure.cs (procedure names) and Params.cs (parameter names) of the Infrastructure project
            services.AddScoped<IDapperHandler, DapperHandler>();

            // Infrastructure
            services.AddScoped<IReportRepository, ReportRepository>();

            // Application
            services.AddScoped<IReportService, ReportService>();

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration);

            return services;
        }

        /// <summary>
        /// Registers DevExpress Reporting: the controls, the report storage (ReportStorage: report layouts by name, data from IReportService)
        /// and the reporting services (Web Document Viewer with a cached document and the async engine, so the storage reads data asynchronously).
        /// There is no report designer.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="environment">The host environment; Development shows the full error text in the viewer.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddReportingSetup(this IServiceCollection services, IHostEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(environment);

            services.AddDevExpressControls();
            services.AddScoped<ReportStorageWebExtension, ReportStorage>();
            services.ConfigureReportingServices(configurator =>
            {
                if (environment.IsDevelopment())
                {
                    configurator.UseDevelopmentMode();
                }

                configurator.ConfigureWebDocumentViewer(viewer => viewer.UseCachedReportSourceBuilder());
                configurator.UseAsyncEngine();
            });

            return services;
        }
    }
}
