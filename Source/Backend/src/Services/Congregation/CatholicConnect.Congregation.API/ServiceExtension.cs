namespace CatholicConnect.Congregation.API
{
    /// <summary>
    /// Dependency injection registrations for the Congregation API host (the Congregation portal, Religious Congregations RC10).
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services, the shared DPCommon library, the token generator, the feature access filter and the validators
        /// used by the Congregation API.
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
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IPresenceRepository, PresenceRepository>();
            services.AddScoped<IHouseRepository, HouseRepository>();
            services.AddScoped<IMemberRepository, MemberRepository>();
            services.AddScoped<IFormationRepository, FormationRepository>();
            services.AddScoped<IAssignmentRepository, AssignmentRepository>();
            services.AddScoped<IAbsenceRepository, AbsenceRepository>();
            services.AddScoped<IParishRepository, ParishRepository>();
            services.AddScoped<IUserRepository, UserRepository>();

            // Application
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IPresenceService, PresenceService>();
            services.AddScoped<IHouseService, HouseService>();
            services.AddScoped<IMemberService, MemberService>();
            services.AddScoped<IFormationService, FormationService>();
            services.AddScoped<IAssignmentService, AssignmentService>();
            services.AddScoped<IAbsenceService, AbsenceService>();
            services.AddScoped<IParishService, ParishService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IReportService, ReportService>();

            // Shared library (CatholicConnect.DPCommon): only what the Congregation API uses, the report procedure caller (ReportService), the institution register
            // (InstitutionController and InstitutionParishController, Institutions phase IN1; no import yet; the Admin invitation of a new institution, IN2), the institution report and
            // safe environment compliance (InstitutionReportController and InstitutionComplianceController, IN4 and IN5) and the shared validators of the DTOs its controllers bind;
            // the library's other repositories and services belong to the Diocese and Parish services (AddDPCommonSetup)
            services.AddScoped<ICongregationReportRepository, CongregationReportRepository>();
            services.AddScoped<IInstitutionRepository, InstitutionRepository>();
            services.AddScoped<IInstitutionParishRepository, InstitutionParishRepository>();
            services.AddScoped<IInstitutionInvitationRepository, InstitutionInvitationRepository>();
            services.AddScoped<IInstitutionReportRepository, InstitutionReportRepository>();
            services.AddScoped<IInstitutionComplianceRepository, InstitutionComplianceRepository>();
            services.AddScoped<IInstitutionService, InstitutionService>();
            services.AddScoped<IInstitutionInvitationService, InstitutionInvitationService>();
            services.AddScoped<IInstitutionParishService, InstitutionParishService>();
            services.AddScoped<IInstitutionReportService, InstitutionReportService>();
            services.AddScoped<IInstitutionComplianceService, InstitutionComplianceService>();
            // Shared library (CatholicConnect.DPCommon): only what the Congregation API uses, the report procedure caller (ReportService), the Seminaries page (OwnerSeminary) and the shared validators of the
            // DTOs its controllers bind; the library's other repositories and services belong to the Diocese and Parish services (AddDPCommonSetup)
            services.AddScoped<ICongregationReportRepository, CongregationReportRepository>();
            services.AddScoped<IOwnerSeminaryRepository, OwnerSeminaryRepository>();
            services.AddScoped<IOwnerSeminaryService, OwnerSeminaryService>();
            services.AddValidatorsFromAssembly(typeof(DPCommonExtension).Assembly);

            // Security: the Congregation service issues the portal's tokens (JWTSetting, its own audience) and checks the account and the menu right before every guarded action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>(FeatureAccessFilter.FilterOrder));

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Forgot password, invite and reset by a Provincial: the address of the reset page of the congregation app (PasswordReset:ResetUrl)
            services.Configure<PasswordResetSetting>(configuration.GetSection(PasswordResetSetting.SectionName));

            // Institution portal links of the invitation an institution's Admin gets when an institution is created (InstitutionPortal:SetPasswordUrl and SignInUrl, Institutions IN2)
            services.Configure<InstitutionPortalSetting>(configuration.GetSection(InstitutionPortalSetting.SectionName));

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.Congregation);

            return services;
        }
    }
}
