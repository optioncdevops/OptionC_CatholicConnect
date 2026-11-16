namespace CatholicConnect.Donor.API
{
    /// <summary>
    /// Dependency injection registrations for the Donor API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services, the token issuer, the role check and the validators used by the Donor API.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">Application configuration (connection string, mail, password reset and file settings).</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDIServicesSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            // SQL Server through Dapper: QueryText.cs (SQL text), StoredProcedure.cs (procedure names) and Params.cs (parameter names) of the Infrastructure project
            services.AddScoped<IDapperHandler, DapperHandler>();

            // Infrastructure
            services.AddScoped<IDonorRepository, DonorRepository>();
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
            services.AddScoped<IRegistrationRepository, RegistrationRepository>();

            // Application
            services.AddScoped<IDonorService, DonorService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddScoped<IRegistrationService, RegistrationService>();

            // Security: the Donor service issues the donor app's tokens (JWTSetting) and checks the role on the server before every guarded action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<DonorRoleAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<DonorRoleAccessFilter>());

            // Shared library of the Event and Donor services (CatholicConnect.EDCommon): its repositories and services
            services.AddEDCommonSetup();

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Forgot / reset password: the address of the reset page of the donor app (PasswordReset:ResetUrl)
            services.Configure<PasswordResetSetting>(configuration.GetSection(PasswordResetSetting.SectionName));

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration);

            return services;
        }
    }
}
