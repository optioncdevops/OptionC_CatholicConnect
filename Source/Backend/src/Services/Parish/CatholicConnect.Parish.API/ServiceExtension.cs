namespace CatholicConnect.Parish.API
{
    /// <summary>
    /// Dependency injection registrations for the Parish API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the Parish API.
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
            services.AddScoped<IParishRepository, ParishRepository>();
            services.AddScoped<IUserRightRepository, UserRightRepository>();
            services.AddScoped<ISupportDataRepository, SupportDataRepository>();
            services.AddScoped<IParishSettingRepository, ParishSettingRepository>();
            services.AddScoped<IProfileRepository, ProfileRepository>();
            services.AddScoped<IChurchProfileRepository, ChurchProfileRepository>();
            services.AddScoped<IParishProfileRepository, ParishProfileRepository>();
            services.AddScoped<IMissionParishRepository, MissionParishRepository>();
            services.AddScoped<IFamilyRepository, FamilyRepository>();
            services.AddScoped<IFamilyTransferRepository, FamilyTransferRepository>();
            services.AddScoped<IMemberRepository, MemberRepository>();
            services.AddScoped<IMemberNoteRepository, MemberNoteRepository>();
            services.AddScoped<IStaffRepository, StaffRepository>();
            services.AddScoped<IStaffNoteRepository, StaffNoteRepository>();
            services.AddScoped<IInstitutionRepository, InstitutionRepository>();
            services.AddScoped<IInstitutionMemberRepository, InstitutionMemberRepository>();
            services.AddScoped<IStaffImportRepository, StaffImportRepository>();
            services.AddScoped<IFamilyImportRepository, FamilyImportRepository>();

            // Application
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IParishService, ParishService>();
            services.AddScoped<IUserRightService, UserRightService>();
            services.AddScoped<ISupportDataService, SupportDataService>();
            services.AddScoped<IParishSettingService, ParishSettingService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IChurchProfileService, ChurchProfileService>();
            services.AddScoped<IParishProfileService, ParishProfileService>();
            services.AddScoped<IMissionParishService, MissionParishService>();
            services.AddScoped<IFamilyService, FamilyService>();
            services.AddScoped<IFamilyTransferService, FamilyTransferService>();
            services.AddScoped<IMemberService, MemberService>();
            services.AddScoped<IMemberNoteService, MemberNoteService>();
            services.AddScoped<IStaffService, StaffService>();
            services.AddScoped<IStaffNoteService, StaffNoteService>();
            services.AddScoped<IInstitutionService, InstitutionService>();
            services.AddScoped<IInstitutionMemberService, InstitutionMemberService>();
            services.AddScoped<IStaffImportService, StaffImportService>();
            services.AddScoped<IFamilyImportService, FamilyImportService>();

            // Security: the Parish service issues the portal's tokens (JWTSetting) and checks the menu rights on the server before every action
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
