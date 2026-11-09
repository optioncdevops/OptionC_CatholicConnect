namespace CatholicConnect.Diocese.API
{
    /// <summary>
    /// Dependency injection registrations for the Diocese API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the Diocese API.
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
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<IDioceseRepository, DioceseRepository>();
            services.AddScoped<IVicariateRepository, VicariateRepository>();
            services.AddScoped<IParishRepository, ParishRepository>();
            services.AddScoped<IMissionParishRepository, MissionParishRepository>();

            // Application
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IDioceseService, DioceseService>();
            services.AddScoped<IVicariateService, VicariateService>();
            services.AddScoped<IParishService, ParishService>();
            services.AddScoped<IMissionParishService, MissionParishService>();

            // Security: the Diocese service issues the portal's tokens (JWTSetting) and checks the menu rights on the server before every action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>());

            // Shared library of the Diocese and Parish services (CatholicConnect.DPCommon): its repositories and services
            services.AddDPCommonSetup();

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration);

            return services;
        }
    }
}
