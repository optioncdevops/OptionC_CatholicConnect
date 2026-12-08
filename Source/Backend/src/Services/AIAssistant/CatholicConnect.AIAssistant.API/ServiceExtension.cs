namespace CatholicConnect.AIAssistant.API
{
    /// <summary>
    /// Dependency injection registrations for the AIAssistant API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the AIAssistant API.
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
            services.AddScoped<IAIAssistantRepository, AIAssistantRepository>();
            services.AddScoped<IAICustomerRepository, AICustomerRepository>();
            services.AddScoped<IAICustomerUserRepository, AICustomerUserRepository>();
            services.AddScoped<IStaffAccessRepository, StaffAccessRepository>();

            // Application
            services.AddScoped<IAIAssistantService, AIAssistantService>();
            services.AddScoped<IAICustomerService, AICustomerService>();
            services.AddScoped<IAICustomerUserService, AICustomerUserService>();
            services.AddScoped<IStaffAccessService, StaffAccessService>();

            // Security: the management pages of the Acutis portal check the Acutis token and the staff right on the server before every action
            services.AddStaffAccessFilter();

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.AIAssistant);

            return services;
        }
    }
}
