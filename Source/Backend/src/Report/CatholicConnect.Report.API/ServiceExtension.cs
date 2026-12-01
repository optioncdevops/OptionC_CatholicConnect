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

            return services;
        }

        /// <summary>
        /// Registers DevExpress Reporting: the controls, the report storage (ViewerLayoutStore: report layouts by name, data from IReportService),
        /// the reporting services (Web Document Viewer with a cached document and the async engine, so the storage reads data asynchronously),
        /// the data types the designer's ObjectDataSource wizard offers (DesignerDataTypeProvider) and the trusted data types of the
        /// layouts (TrustedDataTypeRegistry), and the report expression functions (ArcTextFunction, registered once). The same setup as the SDBWG AuditReport service.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="environment">The host environment; Development shows the full error text in the viewer.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddReportingSetup(this IServiceCollection services, IHostEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(environment);

            services.AddDevExpressControls();
            services.AddScoped<ReportStorageWebExtension, ViewerLayoutStore>();
            services.ConfigureReportingServices(configurator =>
            {
                if (environment.IsDevelopment())
                {
                    configurator.UseDevelopmentMode();
                }

                configurator.ConfigureReportDesigner(designer => designer.RegisterObjectDataSourceWizardTypeProvider<DesignerDataTypeProvider>());
                configurator.ConfigureWebDocumentViewer(viewer => viewer.UseCachedReportSourceBuilder());
                configurator.UseAsyncEngine();
            });
            TrustedDataTypeRegistry.Register();
            if (CriteriaOperator.GetCustomFunction(ArcTextFunction.FunctionName) is null)
            {
                CriteriaOperator.RegisterCustomFunction(new ArcTextFunction());
            }

            return services;
        }
    }
}
