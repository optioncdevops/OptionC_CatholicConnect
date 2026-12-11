namespace CatholicConnect.Institution.API
{
    /// <summary>
    /// Dependency injection registrations for the Institution API host (the Institution portal, Institutions phase IN2).
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services, the token generator, the feature access filter, the CFR launch client of the shared DPCommon library,
        /// the mail and file services and the validators used by the Institution API.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">Application configuration (connection string, mail, Institution portal links, CFR client and file settings).</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDIServicesSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            // SQL Server through Dapper: QueryText.cs (SQL text), StoredProcedure.cs (procedure names) and Params.cs (parameter names) of the Infrastructure project
            services.AddScoped<IDapperHandler, DapperHandler>();

            // Infrastructure
            services.AddScoped<IInstitutionRepository, InstitutionRepository>();
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<IMenuRepository, MenuRepository>();
            services.AddScoped<IProfileRepository, ProfileRepository>();
            services.AddScoped<IJobRoleRepository, JobRoleRepository>();
            services.AddScoped<IInstitutionDocumentRepository, InstitutionDocumentRepository>();
            services.AddScoped<IStaffRepository, StaffRepository>();
            services.AddScoped<IStaffAccessRepository, StaffAccessRepository>();
            services.AddScoped<IStaffImportRepository, StaffImportRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<ISafeEnvironmentRepository, SafeEnvironmentRepository>();
            services.AddScoped<IStaffCredentialRepository, StaffCredentialRepository>();
            services.AddScoped<IStaffRecognitionRepository, StaffRecognitionRepository>();
            services.AddScoped<IStaffExitRepository, StaffExitRepository>();
            services.AddScoped<IComplianceRenewalRepository, ComplianceRenewalRepository>();
            services.AddScoped<IComplianceReminderRepository, ComplianceReminderRepository>();

            // Application
            services.AddScoped<IInstitutionService, InstitutionService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<ICfrLaunchService, CfrLaunchService>();
            services.AddScoped<IMenuService, MenuService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IJobRoleService, JobRoleService>();
            services.AddScoped<IInstitutionDocumentService, InstitutionDocumentService>();
            services.AddScoped<IStaffService, StaffService>();
            services.AddScoped<IStaffAccessService, StaffAccessService>();
            services.AddScoped<IStaffImportService, StaffImportService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<ISafeEnvironmentService, SafeEnvironmentService>();
            services.AddScoped<IStaffCredentialService, StaffCredentialService>();
            services.AddScoped<IStaffRecognitionService, StaffRecognitionService>();
            services.AddScoped<IStaffExitService, StaffExitService>();
            services.AddScoped<IComplianceRenewalService, ComplianceRenewalService>();
            services.AddScoped<IComplianceReminderService, ComplianceReminderService>();

            // The daily compliance reminder e-mails (ComplianceReminder: off by default; the job returns at once when disabled)
            services.Configure<ComplianceReminderSetting>(configuration.GetSection(ComplianceReminderSetting.SectionName));
            services.AddSingleton(TimeProvider.System);
            services.AddHostedService<ComplianceReminderJob>();

            // The invitation of a staff person whose Can Sign In is switched on or who is imported with Can Sign In (shared DPCommon service: Institution.usp_Invitation_Manage action 1)
            services.AddScoped<IInstitutionInvitationRepository, InstitutionInvitationRepository>();
            services.AddScoped<IInstitutionInvitationService, InstitutionInvitationService>();

            // The Import Staff workbook (template and upload)
            services.AddExcelWorkbookSetup();

            // Security: the Institution service issues the portal's tokens (JWTSetting, its own audience) and checks the account and the menu right before every guarded action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>(FeatureAccessFilter.FilterOrder));

            // The anonymous credential endpoints (sign-in, CFR launch, forgot and set password) are rate limited per client address
            services.AddInstitutionRateLimit();

            // CFR app hub launch (shared DPCommon client): the sign-in from /sso/authorization (client credentials in CfrSync; empty until CFR has the Institution product, IN13)
            services.AddDPCfrLaunchSetup(configuration);

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Institution portal links: the Set Password page of the forgot-password mail (InstitutionPortal:SetPasswordUrl, SignInUrl)
            services.Configure<InstitutionPortalSetting>(configuration.GetSection(InstitutionPortalSetting.SectionName));

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.Institution);

            return services;
        }
    }
}
