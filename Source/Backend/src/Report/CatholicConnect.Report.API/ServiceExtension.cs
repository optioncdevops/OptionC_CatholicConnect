namespace CatholicConnect.Report.API
{
    /// <summary>
    /// Dependency injection registrations for the Report API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, the read-only reader of the Diocese/Parish portal folder ({ApplicationFilePath:Doc_BasePath}\DPCommon), services and validators used by the Report API.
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

            // The Diocese/Parish portal folder under the common document folder ({ApplicationFilePath:Doc_BasePath}\DPCommon), read-only: the parish logo and the parish priest's signature of the certificates
            services.Configure<ApplicationFilePathSetting>(configuration.GetSection(ApplicationFilePathSetting.SectionName));
            services.AddSingleton<ISharedFileReader, SharedFileReader>();

            // Application
            services.AddScoped<ICertificateImageService, CertificateImageService>();
            services.AddScoped<IReportService, ReportService>();

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            return services;
        }

        /// <summary>
        /// Registers DevExpress Reporting: the controls, the report storage (ViewerLayoutStore: the built-in layouts by name, a parish's own certificate templates
        /// from the database for the viewer and the certificate designer, data from IReportService), the denial of report scripts and of every resource
        /// read from an address or a file, the check of a previewed design (CertificatePreviewCustomizationService),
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

            // Report scripts never run: a parish certificate design comes from the browser (CertificateLayoutDraftValidator also refuses a design with scripts).
            ScriptPermissionManager.GlobalInstance = new ScriptPermissionManager(ExecutionMode.Deny);

            // No report loads a picture, PDF content, style sheet, subreport or data from an address, a local file or a share: the built-in layouts embed their artwork,
            // and a parish design arrives from the browser (CertificateLayoutDraftValidator also refuses such a design). The rules can be set once per process.
            AccessSettings.ReportingSpecificResources.TrySetRules(UrlAccessRule.Deny(), DirectoryAccessRule.Deny());
            AccessSettings.DataResources.TrySetRules(UrlAccessRule.Deny(), DirectoryAccessRule.Deny());

            // The designer's Preview renders the unsaved design: it is checked like a saved one first.
            services.AddSingleton<PreviewReportCustomizationService, CertificatePreviewCustomizationService>();
            if (CriteriaOperator.GetCustomFunction(ArcTextFunction.FunctionName) is null)
            {
                CriteriaOperator.RegisterCustomFunction(new ArcTextFunction());
            }

            return services;
        }
    }
}
