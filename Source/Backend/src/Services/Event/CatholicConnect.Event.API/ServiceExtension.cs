namespace CatholicConnect.Event.API
{
    /// <summary>
    /// Dependency injection registrations for the Event API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the Event API.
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
            services.AddScoped<ITokenRevocationRepository, TokenRevocationRepository>();
            services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
            services.AddScoped<IEventRepository, EventRepository>();
            services.AddScoped<IEventFileRepository, EventFileRepository>();
            services.AddScoped<IEventSettingRepository, EventSettingRepository>();
            services.AddScoped<IRoleRightRepository, RoleRightRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IOrganizationProfileRepository, OrganizationProfileRepository>();
            services.AddScoped<ISpeakerRepository, SpeakerRepository>();
            services.AddScoped<ISponsorRepository, SponsorRepository>();
            services.AddScoped<IPhotoGalleryRepository, PhotoGalleryRepository>();
            services.AddScoped<ISupportDataRepository, SupportDataRepository>();
            services.AddScoped<ITicketRepository, TicketRepository>();
            services.AddScoped<IDiscountRepository, DiscountRepository>();
            services.AddScoped<IRegistrationRepository, RegistrationRepository>();
            services.AddScoped<IInvitationRepository, InvitationRepository>();
            services.AddScoped<IPublicEventRepository, PublicEventRepository>();
            services.AddScoped<IParticipantRepository, ParticipantRepository>();
            services.AddScoped<IParticipantNotificationRepository, ParticipantNotificationRepository>();
            services.AddScoped<IBookingRepository, BookingRepository>();
            services.AddScoped<IAttendeeRepository, AttendeeRepository>();
            services.AddScoped<IBadgeRepository, BadgeRepository>();
            services.AddScoped<IBudgetRepository, BudgetRepository>();
            services.AddScoped<IChecklistRepository, ChecklistRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IContactRepository, ContactRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IParticipantDirectoryRepository, ParticipantDirectoryRepository>();
            services.AddScoped<ILiveStreamRepository, LiveStreamRepository>();
            services.AddScoped<IDonationRepository, DonationRepository>();
            services.AddScoped<IInKindItemRepository, InKindItemRepository>();
            services.AddScoped<ISurveyRepository, SurveyRepository>();
            services.AddScoped<IEventSurveyRepository, EventSurveyRepository>();

            // Application
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<ISignOutService, SignOutService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddSingleton<BackgroundMailOutbox>();
            services.AddSingleton<IBackgroundMailOutbox>(provider => provider.GetRequiredService<BackgroundMailOutbox>());
            services.AddHostedService<MailQueueWorker>();
            services.AddScoped<IEventService, EventService>();
            services.AddScoped<IEventFileService, EventFileService>();
            services.AddScoped<IEventSettingService, EventSettingService>();
            services.AddScoped<IRoleRightService, RoleRightService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IOrganizationProfileService, OrganizationProfileService>();
            services.AddScoped<ISpeakerService, SpeakerService>();
            services.AddScoped<ISponsorService, SponsorService>();
            services.AddScoped<IPhotoGalleryService, PhotoGalleryService>();
            services.AddScoped<ISupportDataService, SupportDataService>();
            services.AddScoped<ITicketService, TicketService>();
            services.AddScoped<IDiscountService, DiscountService>();
            services.AddScoped<IRegistrationService, RegistrationService>();
            services.AddScoped<IInvitationService, InvitationService>();
            services.AddScoped<IPublicEventService, PublicEventService>();
            // The public links carry a short keyed token of the event (HMAC with a key derived from the JWT signing key: no new secret in the code or the settings).
            services.AddSingleton<IPublicLinkProtector, PublicLinkProtector>();
            services.AddScoped<IParticipantAccountService, ParticipantAccountService>();
            services.AddScoped<IParticipantNotificationService, ParticipantNotificationService>();
            services.AddScoped<IBookingService, BookingService>();
            services.AddScoped<IAttendeeImportService, AttendeeImportService>();
            services.AddScoped<IAttendeeService, AttendeeService>();
            services.AddScoped<ICheckInService, CheckInService>();
            services.AddScoped<IBadgeHtmlBuilder, BadgeHtmlBuilder>();
            services.AddScoped<IBadgeService, BadgeService>();
            services.AddScoped<IBudgetService, BudgetService>();
            services.AddScoped<IChecklistService, ChecklistService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IContactService, ContactService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IParticipantDirectoryService, ParticipantDirectoryService>();
            services.AddScoped<ILiveStreamService, LiveStreamService>();
            services.AddScoped<IDonationService, DonationService>();
            services.AddScoped<IInKindItemService, InKindItemService>();
            services.AddScoped<ISurveyService, SurveyService>();
            services.AddScoped<IEvaluationService, EvaluationService>();
            services.AddScoped<IParticipantSurveyService, ParticipantSurveyService>();

            // Payment provider of the bookings: MattMoney partner token API as in the Donor service (MattMoney:BaseUrl and OrgKeyEncryptionKey; empty = no provider, a paid booking stays Pending Payment)
            services.Configure<MattMoneySetting>(configuration.GetSection(MattMoneySetting.SectionName));
            // Built-in image captcha of the participant sign-up (no external service, no key): one in-memory store of salted hashes
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<ICaptchaService, CaptchaService>();
            // MattMoney:UseStub swaps in the development stub (charges nothing, confirms the payment; it works only in the Development environment)
            if (configuration.GetSection(MattMoneySetting.SectionName).Get<MattMoneySetting>()?.UseStub == true)
            {
                services.AddScoped<IPaymentGateway, StubPaymentGateway>();
            }
            else
            {
                services.AddScoped<IPaymentProviderRepository, PaymentProviderRepository>();
                services.AddHttpClient<IPaymentGateway, MattMoneyPaymentGateway>((provider, client) =>
                {
                    var setting = provider.GetRequiredService<IOptions<MattMoneySetting>>().Value;
                    client.BaseAddress = Uri.TryCreate(setting.BaseUrl, UriKind.Absolute, out var baseAddress) ? baseAddress : null;
                    client.Timeout = TimeSpan.FromSeconds(setting.TimeoutSeconds);
                });
            }

            // Security: the Event service issues the portal's tokens (JWTSetting) and checks the menu rights on the server before every action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<IParticipantTokenGenerator, ParticipantTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>(FeatureAccessFilter.FilterOrder));

            // Shared library of the Event and Donor services (CatholicConnect.EDCommon): its repositories and services
            services.AddEDCommonSetup();

            // CFR sync shared with the Donor service (CfrSync:BaseUrl, ClientId, ClientSecret; the secret comes from user secrets or the environment, never a committed file); Event only sends the users it saves
            services.AddCfrSyncSetup(configuration);

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Forgot / reset password: the reset link is built from the Origin of the request, trusted only when it is on the Cors:AllowOrigin list (QA D45 / D46)
            services.Configure<CorsSetting>(configuration.GetSection(Constant.ConfigSection.Cors));
            services.AddScoped<IRequestOrigin, RequestOrigin>();

            // Public address of the event portal for the share links and the invitation mails (EventPortal:PublicBaseUrl)
            services.Configure<EventPortalSetting>(configuration.GetSection(EventPortalSetting.SectionName));

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.Event);

            // Owner decision (D42): when ApplicationFilePath:Doc_BasePath is not set, the Event API stores its files in its own wwwroot (not the gateway's). The folder is not served as static files (the host has no UseStaticFiles); the files go out through the API only.
            services.AddOptions<ApplicationFilePathSetting>().PostConfigure<IWebHostEnvironment>((setting, environment) =>
            {
                if (string.IsNullOrWhiteSpace(setting.DocBasePath))
                {
                    setting.DocBasePath = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
                }
            });

            // Excel workbooks (BSoft.XlsxForge, decision D11): the attendee import template and the import upload
            services.AddExcelWorkbookSetup();

            return services;
        }
    }
}
