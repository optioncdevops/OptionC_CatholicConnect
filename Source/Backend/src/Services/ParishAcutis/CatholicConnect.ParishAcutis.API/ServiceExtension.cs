namespace CatholicConnect.ParishAcutis.API
{
    /// <summary>
    /// Dependency injection registrations for the ParishAcutis API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the ParishAcutis API.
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

            // The Event and Donor database (ConnectionStrings:EdConnString, optionccom_ed): the organisations this service manages for Donor and Event
            services.AddScoped<IEdDapperHandler, EdDapperHandler>();

            // Infrastructure
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<ICfrSyncRepository, CfrSyncRepository>();
            services.AddScoped<ICfrSyncQueueRepository, CfrSyncQueueRepository>();
            services.AddScoped<ICfrSyncUserRepository, CfrSyncUserRepository>();
            services.AddScoped<ICongregationRepository, CongregationRepository>();
            services.AddScoped<ICongregationProvinceRepository, CongregationProvinceRepository>();
            services.AddScoped<ICongregationUserRepository, CongregationUserRepository>();
            services.AddScoped<ICongregationRequestRepository, CongregationRequestRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IDioceseRepository, DioceseRepository>();
            services.AddScoped<IInstitutionRepository, InstitutionRepository>();
            services.AddScoped<ILiturgyReadingRepository, LiturgyReadingRepository>();
            services.AddScoped<ILiturgyReadingImportRepository, LiturgyReadingImportRepository>();
            services.AddScoped<ILoginTransferRepository, LoginTransferRepository>();
            services.AddScoped<ILookupRepository, LookupRepository>();
            services.AddScoped<IOrganizationRepository, OrganizationRepository>();
            services.AddScoped<IParishRepository, ParishRepository>();
            services.AddScoped<IParishAcutisRepository, ParishAcutisRepository>();
            services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<ISeminaryRepository, SeminaryRepository>();
            services.AddScoped<ISupportDataRepository, SupportDataRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IUserRightRepository, UserRightRepository>();
            services.AddScoped<ILegacySyncRepository, LegacySyncRepository>();

            // Application
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<ICfrSyncService, CfrSyncService>();
            services.AddScoped<ICfrPushService, CfrPushService>();
            services.AddScoped<ICfrPayloadService, CfrPayloadService>();
            services.AddScoped<ICfrSyncQueueService, CfrSyncQueueService>();
            services.AddScoped<ICfrSyncQueueProcessor, CfrSyncQueueProcessor>();
            services.AddScoped<ICfrSyncUserProcessor, CfrSyncUserProcessor>();
            services.AddScoped<ICongregationService, CongregationService>();
            services.AddScoped<ICongregationProvinceService, CongregationProvinceService>();
            services.AddScoped<ICongregationUserService, CongregationUserService>();
            services.AddScoped<ICongregationRequestService, CongregationRequestService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IDioceseService, DioceseService>();
            services.AddScoped<IInstitutionService, InstitutionService>();
            services.AddScoped<ILiturgyReadingService, LiturgyReadingService>();
            services.AddScoped<ILiturgyReadingImportService, LiturgyReadingImportService>();
            services.AddScoped<ILoginTransferService, LoginTransferService>();
            services.AddScoped<ILookupService, LookupService>();
            services.AddScoped<IOrganizationService, OrganizationService>();
            services.AddScoped<IParishService, ParishService>();
            services.AddScoped<IParishAcutisService, ParishAcutisService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<ISeminaryService, SeminaryService>();
            services.AddScoped<ISupportDataService, SupportDataService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IUserRightService, UserRightService>();
            services.AddScoped<ILegacySyncService, LegacySyncService>();

            // Security: the ParishAcutis service issues the Acutis portal's tokens (JWTSetting) and checks the menu rights on the server before every action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddFeatureAccessFilter();
            services.AddAuthenticationRateLimit();

            // A multipart form sends an empty field as null; without this the framework answers "The X field is required." before the validator, so the user would not see the catalog text.
            services.Configure<MvcOptions>(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Forgot / reset password: the address of the reset page (PasswordReset:ResetUrl); sign in as: the auto-login pages of the portals (LoginTransfer)
            services.Configure<PasswordResetSetting>(configuration.GetSection(PasswordResetSetting.SectionName));
            services.Configure<LoginTransferSetting>(configuration.GetSection(LoginTransferSetting.SectionName));

            // CFR data sync: the CfrSync settings (BaseUrl and, per page, CfrSync:Diocese and CfrSync:Parish with ClientId and, from user secrets or the CfrSync__Diocese__ClientSecret and CfrSync__Parish__ClientSecret environment variables only, ClientSecret; both identities must belong to the same CFR product), the token cache and the HttpClient of the CFR calls; the client is a singleton so that the access token is shared by every request
            services.Configure<CfrDataSyncSetting>(configuration.GetSection(CfrDataSyncSetting.SectionName));
            services.AddHttpBearerTokenCacheSetup();
            services.AddHttpClient(CfrSyncConstants.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(CfrSyncLimits.TimeoutSeconds));
            services.AddSingleton<ICfrDataSyncClient, CfrDataSyncClient>();

            // The background worker of the CFR sync queue (script 601): a save of a parish or of one of its users only writes a queue row; this worker pushes the parish, its missions and the users of both to CFR and retries failures
            services.AddHostedService<CfrSyncQueueWorker>();
            services.AddHostedService<CfrSyncUserWorker>();

            // CFR sync of the Donor and Event organisations (the CFR Sync tab of Edit Organization, moved from Donor, owner decision 2026-11-26): the EDCommon CFR sync of the
            // Event and Donor services with their two CFR products (owner 2026-12-03: EventDonorCfrSync:BaseUrl, EventDonorCfrSync:Event and EventDonorCfrSync:Donor, each a ClientId
            // and, from user secrets or the EventDonorCfrSync__Event__ClientSecret / EventDonorCfrSync__Donor__ClientSecret environment variables only, a ClientSecret; every push
            // goes to both products) against the Donor and Event database: its repository gets IEdDapperHandler, never this service's IDapperHandler
            services.Configure<EdCfrSyncSetting>(configuration.GetSection(EventDonorCfrSync.SectionName));
            services.AddHttpClient(EdCfrSyncConstants.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(EdCfrSyncConstants.TimeoutSeconds));
            services.AddSingleton<EdICfrSyncClient, EdCfrSyncClient>();
            services.AddScoped<EdICfrSyncRepository>(provider => new EdCfrSyncRepository(provider.GetRequiredService<IEdDapperHandler>(), provider.GetRequiredService<UserContextData>()));
            services.AddScoped<EdICfrPushService, EdCfrPushService>();
            services.AddScoped<EdICfrSyncService, EdCfrSyncService>();

            // Payment Settings tab of Edit Organization (owner decision 2026-12-01, moved from Donor): MattMoney:BaseUrl (a new Organization Key is checked there) and
            // MattMoney:OrgKeyEncryptionKey (the Donor API's passphrase; user secrets or the MattMoney__OrgKeyEncryptionKey environment variable only); a missing value refuses
            // only the save, never the start-up. The repository gets IEdDapperHandler (dbo.usp_OrganizationPayment_Manage of optionccom_ed)
            services.Configure<MattMoneySetting>(configuration.GetSection(MattMoneySetting.SectionName));
            services.AddHttpClient(MattMoneySetting.HttpClientName, (provider, client) => client.Timeout = TimeSpan.FromSeconds(provider.GetRequiredService<IOptions<MattMoneySetting>>().Value.TimeoutSeconds));
            services.AddScoped<IMattMoneyKeyClient, MattMoneyKeyClient>();
            services.AddScoped<IOrganizationPaymentRepository, OrganizationPaymentRepository>();
            services.AddScoped<IOrganizationPaymentService, OrganizationPaymentService>();

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.ParishAcutis);

            // The diocese and parish logos, kept in the Diocese/Parish portal folder ({Doc_BasePath}\DPCommon; one logo per organisation, owner decision 2026-12-02)
            services.AddDPCommonFileHandlerSetup();

            // Excel templates and uploads (BSoft.XlsxForge, in memory: no file is stored)
            services.AddExcelWorkbookSetup();

            // Legacy OptionC Diocese API (owner decisions O16 to O18): a new diocese is created there inline with the typed password, every other copy is queued
            // for the worker of the Diocese API (LegacyDioceseApi; only the sync-only key SyncSigningKey, from user-secrets or the environment; empty = no call)
            services.AddLegacyDioceseSyncSetup(configuration);

            return services;
        }
    }
}
