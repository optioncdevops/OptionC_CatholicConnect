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
            services.AddScoped<IBaptismRepository, BaptismRepository>();
            services.AddScoped<IEucharistRepository, EucharistRepository>();
            services.AddScoped<IConfirmationRepository, ConfirmationRepository>();
            services.AddScoped<IMatrimonyRepository, MatrimonyRepository>();
            services.AddScoped<IAnointingRepository, AnointingRepository>();
            services.AddScoped<IFuneralRepository, FuneralRepository>();
            services.AddScoped<ISacramentImportRepository, SacramentImportRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<ISacramentRequestRepository, SacramentRequestRepository>();
            services.AddScoped<IRegistrationRepository, RegistrationRepository>();
            services.AddScoped<IMinistryRepository, MinistryRepository>();
            services.AddScoped<IBaseCommunityRepository, BaseCommunityRepository>();
            services.AddScoped<IParishProgramRepository, ParishProgramRepository>();
            services.AddScoped<IActivityRepository, ActivityRepository>();
            services.AddScoped<IMeetingRepository, MeetingRepository>();
            services.AddScoped<IMyMinistryRepository, MyMinistryRepository>();
            services.AddScoped<IDailyReadingRepository, DailyReadingRepository>();
            services.AddScoped<ISongRepository, SongRepository>();
            services.AddScoped<ISacramentMemberRepository, SacramentMemberRepository>();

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
            services.AddScoped<IBaptismService, BaptismService>();
            services.AddScoped<IEucharistService, EucharistService>();
            services.AddScoped<IConfirmationService, ConfirmationService>();
            services.AddScoped<IMatrimonyService, MatrimonyService>();
            services.AddScoped<IAnointingService, AnointingService>();
            services.AddScoped<IFuneralService, FuneralService>();
            services.AddScoped<ISacramentImportService, SacramentImportService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<ISacramentRequestService, SacramentRequestService>();
            services.AddScoped<IPublicRegistrationService, PublicRegistrationService>();
            services.AddScoped<IRegistrationService, RegistrationService>();
            services.AddScoped<IMinistryService, MinistryService>();
            services.AddScoped<IBaseCommunityService, BaseCommunityService>();
            services.AddScoped<IParishProgramService, ParishProgramService>();
            services.AddScoped<IActivityService, ActivityService>();
            services.AddScoped<IMeetingService, MeetingService>();
            services.AddScoped<IMyMinistryService, MyMinistryService>();
            services.AddScoped<IDailyReadingService, DailyReadingService>();
            services.AddScoped<ISongService, SongService>();
            services.AddScoped<ISacramentMemberService, SacramentMemberService>();

            // Security: the Parish service issues the portal's tokens (JWTSetting) and checks the menu rights on the server before every action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>());

            // The anonymous endpoints (the public registration) are rate limited per client address
            services.AddPublicRateLimit();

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
