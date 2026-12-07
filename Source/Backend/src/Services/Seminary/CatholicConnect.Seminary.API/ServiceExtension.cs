namespace CatholicConnect.Seminary.API
{
    /// <summary>
    /// Dependency injection registrations for the Seminary API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the Seminary API.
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
            services.AddScoped<ISeminaryRepository, SeminaryRepository>();
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<ISeminaryProfileRepository, SeminaryProfileRepository>();
            services.AddScoped<IStaffRepository, StaffRepository>();
            services.AddScoped<ISettingsRepository, SettingsRepository>();
            services.AddScoped<IApplicationRepository, ApplicationRepository>();
            services.AddScoped<ISeminarianRepository, SeminarianRepository>();
            services.AddScoped<IFormationRepository, FormationRepository>();
            services.AddScoped<IEvaluationRepository, EvaluationRepository>();
            services.AddScoped<IAcademicsRepository, AcademicsRepository>();
            services.AddScoped<IInternshipRepository, InternshipRepository>();
            services.AddScoped<IMilestoneRepository, MilestoneRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();

            // Application
            services.AddScoped<ISeminaryService, SeminaryService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<ISeminaryProfileService, SeminaryProfileService>();
            services.AddScoped<IStaffService, StaffService>();
            services.AddScoped<ISettingsService, SettingsService>();
            services.AddScoped<IApplicationService, ApplicationService>();
            services.AddScoped<ISeminarianService, SeminarianService>();
            services.AddScoped<IFormationService, FormationService>();
            services.AddScoped<IEvaluationService, EvaluationService>();
            services.AddScoped<IAcademicsService, AcademicsService>();
            services.AddScoped<IInternshipService, InternshipService>();
            services.AddScoped<IMilestoneService, MilestoneService>();
            services.AddScoped<IDashboardService, DashboardService>();

            // Security: the Seminary service issues the Seminary Portal tokens (JWTSetting, its own audience) and checks the account, the membership, the menu right and the
            // permission group before every guarded action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>(FeatureAccessFilter.FilterOrder));

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Uploaded files ({ApplicationFilePath:Doc_BasePath}\Seminary)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.Seminary);

            // Signed, short-lived links to those files (GetApplicationDocumentLink), served by app.MapFileLinks() under /files
            services.AddFileLinkSetup();

            return services;
        }
    }
}
