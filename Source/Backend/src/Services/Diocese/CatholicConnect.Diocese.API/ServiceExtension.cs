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
            services.AddScoped<IInstituteRepository, InstituteRepository>();
            services.AddScoped<IProgramRepository, ProgramRepository>();
            services.AddScoped<IActivityRepository, ActivityRepository>();
            services.AddScoped<IMeetingRepository, MeetingRepository>();
            services.AddScoped<IMinistryGroupRepository, MinistryGroupRepository>();
            services.AddScoped<IPriestRepository, PriestRepository>();
            services.AddScoped<IStaffRepository, StaffRepository>();
            services.AddScoped<IPastorTransferRepository, PastorTransferRepository>();
            services.AddScoped<IMinistryRepository, MinistryRepository>();
            services.AddScoped<IAssociationProcessRepository, AssociationProcessRepository>();
            services.AddScoped<IParishRepository, ParishRepository>();
            services.AddScoped<IClusterRepository, ClusterRepository>();
            services.AddScoped<IDioceseSettingRepository, DioceseSettingRepository>();
            services.AddScoped<ICertificateTemplateRepository, CertificateTemplateRepository>();
            services.AddScoped<IVicariateImportRepository, VicariateImportRepository>();
            services.AddScoped<IParishImportRepository, ParishImportRepository>();
            services.AddScoped<IStaffImportRepository, StaffImportRepository>();
            services.AddScoped<IUserRightRepository, UserRightRepository>();
            services.AddScoped<ISupportDataRepository, SupportDataRepository>();
            services.AddScoped<IProfileRepository, ProfileRepository>();
            services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
            services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
            services.AddScoped<IBishopMessageRepository, BishopMessageRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IReportRepository, ReportRepository>();
            services.AddScoped<ICustomReportRepository, CustomReportRepository>();
            services.AddScoped<IParishNotificationRepository, ParishNotificationRepository>();
            services.AddScoped<ILegacyDioceseRepository, LegacyDioceseRepository>();

            // Application
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<ICfrLaunchService, CfrLaunchService>();
            services.AddScoped<IDioceseService, DioceseService>();
            services.AddScoped<IVicariateService, VicariateService>();
            services.AddScoped<IInstituteService, InstituteService>();
            services.AddScoped<IProgramService, ProgramService>();
            services.AddScoped<IActivityService, ActivityService>();
            services.AddScoped<IMeetingService, MeetingService>();
            services.AddScoped<IMinistryGroupService, MinistryGroupService>();
            services.AddScoped<IPriestService, PriestService>();
            services.AddScoped<IStaffService, StaffService>();
            services.AddScoped<IPastorTransferService, PastorTransferService>();
            services.AddScoped<IMinistryService, MinistryService>();
            services.AddScoped<IAssociationProcessService, AssociationProcessService>();
            services.AddScoped<IParishService, ParishService>();
            services.AddScoped<IClusterService, ClusterService>();
            services.AddScoped<IDioceseSettingService, DioceseSettingService>();
            services.AddScoped<ICertificateTemplateService, CertificateTemplateService>();
            services.AddScoped<IVicariateImportService, VicariateImportService>();
            services.AddScoped<IParishImportService, ParishImportService>();
            services.AddScoped<IStaffImportService, StaffImportService>();
            services.AddScoped<IUserRightService, UserRightService>();
            services.AddScoped<ISupportDataService, SupportDataService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddScoped<IAnnouncementService, AnnouncementService>();
            services.AddScoped<IBishopMessageService, BishopMessageService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IReportService, ReportService>();
            services.AddScoped<ICustomReportService, CustomReportService>();
            services.AddScoped<ICongregationReportService, CongregationReportService>();
            services.AddScoped<ILegacyDioceseService, LegacyDioceseService>();
            services.AddScoped<IParishNotificationService, ParishNotificationService>();

            // Legacy OptionC Diocese API: the guarded forwarder of the school system pages (LegacyDioceseApi; the signing key only in user-secrets)
            services.Configure<LegacyDioceseApiSetting>(configuration.GetSection(LegacyDioceseApiSetting.SectionName));
            services.AddHttpForwarder();
            services.AddScoped<ILegacyDioceseTokenGenerator, LegacyDioceseTokenGenerator>();
            services.AddScoped<ILegacyDioceseForwarder, LegacyDioceseForwarder>();
            services.AddScoped<ILegacyWriteGuard, LegacyWriteGuard>();
            services.AddScoped<ILegacyWriteCheckService, LegacyWriteCheckService>();
            services.AddScoped<ILegacyDioceseReader, LegacyDioceseReader>();
            services.AddHttpClient(LegacyDioceseReader.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, UseCookies = false });

            // Legacy sync (owner decisions O16 to O18): the shared sync client (sync-only key LegacyDioceseApi:SyncSigningKey), the DPCommon sync operations and
            // queue processor, and the background worker that copies the queued saves of every portal to the legacy system and sweeps removed accounts' logins
            services.AddLegacyDioceseSyncSetup(configuration);
            services.AddDPCommonLegacySyncSetup();
            services.AddHostedService<LegacySyncWorker>();

            // Security: the Diocese service issues the portal's tokens (JWTSetting) and checks the menu rights on the server before every action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.AddExcelWorkbookSetup();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>());

            // Shared library of the Diocese, Parish and Congregation services (CatholicConnect.DPCommon): its repositories and services (the congregation report procedure caller among them)
            services.AddDPCommonSetup();

            // CFR app hub launch: the sign-in from /sso/authorization (client credentials in CfrSync, address of the Diocese app in CfrLaunch)
            services.AddDPCfrLaunchSetup(configuration);

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Forgot / reset password: the address of the reset page (PasswordReset:ResetUrl)
            services.Configure<PasswordResetSetting>(configuration.GetSection(PasswordResetSetting.SectionName));

            // Institution portal links of the invitation an institution's Admin gets when an institution is created (InstitutionPortal:SetPasswordUrl and SignInUrl, Institutions IN2)
            services.Configure<InstitutionPortalSetting>(configuration.GetSection(InstitutionPortalSetting.SectionName));

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.DPCommon);

            return services;
        }
    }
}
