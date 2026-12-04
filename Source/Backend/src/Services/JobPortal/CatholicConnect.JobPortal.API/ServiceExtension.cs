namespace CatholicConnect.JobPortal.API
{
    /// <summary>
    /// Dependency injection registrations for the JobPortal API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the JobPortal API.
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

            // The Donor and Event database (ConnectionStrings:EdConnString, optionccom_ed), read only: the organization users of an e-mail at sign-in
            services.AddScoped<IEdDapperHandler, EdDapperHandler>();

            // Infrastructure
            services.AddScoped<IJobPortalRepository, JobPortalRepository>();
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();

            // Application
            services.AddScoped<IJobPortalService, JobPortalService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();

            // Job Portal access tokens (JWTSetting, audience CatholicConnect.JobPortal)
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

            // CFR app hub launch: the sign-in from /sso/authorization (client credentials of the Job Portal product in CfrSync)
            services.AddDPCfrLaunchSetup(configuration);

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
