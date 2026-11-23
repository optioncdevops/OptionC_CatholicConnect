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
            services.AddScoped<IMissionParishRepository, MissionParishRepository>();
            services.AddScoped<IDioceseSettingRepository, DioceseSettingRepository>();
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
            services.AddScoped<ICongregationAuthenticationRepository, CongregationAuthenticationRepository>();
            services.AddScoped<ICongregationPortalRepository, CongregationPortalRepository>();
            services.AddScoped<IPortalUserRepository, PortalUserRepository>();
            services.AddScoped<ICongregationReportRepository, CongregationReportRepository>();
            services.AddScoped<IPortalHouseRepository, PortalHouseRepository>();
            services.AddScoped<IPortalMemberRepository, PortalMemberRepository>();
            services.AddScoped<IPortalFormationRepository, PortalFormationRepository>();
            services.AddScoped<IPortalAssignmentRepository, PortalAssignmentRepository>();
            services.AddScoped<IPortalAbsenceRepository, PortalAbsenceRepository>();
            services.AddScoped<IPortalWorkRepository, PortalWorkRepository>();
            services.AddScoped<IPortalParishRepository, PortalParishRepository>();

            // Application
            services.AddScoped<IAuthenticationService, AuthenticationService>();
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
            services.AddScoped<IMissionParishService, MissionParishService>();
            services.AddScoped<IDioceseSettingService, DioceseSettingService>();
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
            services.AddScoped<ICongregationAuthenticationService, CongregationAuthenticationService>();
            services.AddScoped<IPortalDashboardService, PortalDashboardService>();
            services.AddScoped<IPortalPresenceService, PortalPresenceService>();
            services.AddScoped<IPortalHouseService, PortalHouseService>();
            services.AddScoped<IPortalUserService, PortalUserService>();
            services.AddScoped<IPortalReportService, PortalReportService>();
            services.AddScoped<ICongregationReportService, CongregationReportService>();
            services.AddScoped<IPortalMemberService, PortalMemberService>();
            services.AddScoped<IPortalFormationService, PortalFormationService>();
            services.AddScoped<IPortalAssignmentService, PortalAssignmentService>();
            services.AddScoped<IPortalAbsenceService, PortalAbsenceService>();
            services.AddScoped<IPortalWorkService, PortalWorkService>();
            services.AddScoped<IPortalParishService, PortalParishService>();

            // Security: the Diocese service issues the portal's tokens (JWTSetting) and checks the menu rights on the server before every action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.AddExcelWorkbookSetup();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>());

            // Congregation portal (Religious Congregations RC6): the Congregation tokens and the fresh account check before every portal action (CongregationAccessAttribute)
            services.AddScoped<ICongregationTokenGenerator, CongregationTokenGenerator>();
            services.AddScoped<CongregationAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<CongregationAccessFilter>(CongregationAccessFilter.FilterOrder));

            // Shared library of the Diocese and Parish services (CatholicConnect.DPCommon): its repositories and services
            services.AddDPCommonSetup();

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Forgot / reset password: the address of the reset page (PasswordReset:ResetUrl)
            services.Configure<PasswordResetSetting>(configuration.GetSection(PasswordResetSetting.SectionName));

            // Congregation portal links (forgot password, invite, reset by a Provincial): the reset page of the congregation app (CongregationPasswordReset:ResetUrl), a named instance
            services.Configure<PasswordResetSetting>(CongregationPasswordResetSetting.Name, configuration.GetSection(CongregationPasswordResetSetting.Name));

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration);

            return services;
        }
    }
}
