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
            services.AddScoped<ICertificateTemplateRepository, CertificateTemplateRepository>();
            services.AddScoped<IProfileRepository, ProfileRepository>();
            services.AddScoped<IChurchProfileRepository, ChurchProfileRepository>();
            services.AddScoped<IParishProfileRepository, ParishProfileRepository>();
            services.AddScoped<IMissionParishRepository, MissionParishRepository>();
            services.AddScoped<IFamilyRepository, FamilyRepository>();
            services.AddScoped<IFamilyHeadRepository, FamilyHeadRepository>();
            services.AddScoped<IHouseholdRepository, HouseholdRepository>();
            services.AddScoped<ICertificateRequestRepository, CertificateRequestRepository>();
            services.AddScoped<IFamilyTransferRequestRepository, FamilyTransferRequestRepository>();
            services.AddScoped<IFamilyFormationRepository, FamilyFormationRepository>();
            services.AddScoped<IFamilyProfileRepository, FamilyProfileRepository>();
            services.AddScoped<IMemberProfileRepository, MemberProfileRepository>();
            services.AddScoped<IMemberRepository, MemberRepository>();
            services.AddScoped<IMemberNoteRepository, MemberNoteRepository>();
            services.AddScoped<IStaffRepository, StaffRepository>();
            services.AddScoped<IStaffNoteRepository, StaffNoteRepository>();
            services.AddScoped<IPersonSearchRepository, PersonSearchRepository>();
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
            services.AddScoped<ICommunicationCenterRepository, CommunicationCenterRepository>();
            services.AddScoped<ISacramentalRecordRepository, SacramentalRecordRepository>();
            services.AddScoped<ISacramentApplicationRepository, SacramentApplicationRepository>();
            services.AddScoped<IMyHouseholdRepository, MyHouseholdRepository>();
            services.AddScoped<ISacramentRequestRepository, SacramentRequestRepository>();
            services.AddScoped<IRegistrationRepository, RegistrationRepository>();
            services.AddScoped<IFamilyMemberRequestRepository, FamilyMemberRequestRepository>();
            services.AddScoped<IMinistryRepository, MinistryRepository>();
            services.AddScoped<ICommunityDirectoryRepository, CommunityDirectoryRepository>();
            services.AddScoped<IParishProgramRepository, ParishProgramRepository>();
            services.AddScoped<IActivityRepository, ActivityRepository>();
            services.AddScoped<IMeetingRepository, MeetingRepository>();
            services.AddScoped<IMyMinistryRepository, MyMinistryRepository>();
            services.AddScoped<IDailyReadingRepository, DailyReadingRepository>();
            services.AddScoped<ISongRepository, SongRepository>();
            services.AddScoped<IMassScheduleRepository, MassScheduleRepository>();
            services.AddScoped<IMassRequestRepository, MassRequestRepository>();
            services.AddScoped<IPrayerWallRepository, PrayerWallRepository>();
            services.AddScoped<IPrayerRequestRepository, PrayerRequestRepository>();
            services.AddScoped<IRosaryRepository, RosaryRepository>();
            services.AddScoped<INovenaRepository, NovenaRepository>();
            services.AddScoped<IReadingRepository, ReadingRepository>();
            services.AddScoped<IReadingPlanRepository, ReadingPlanRepository>();
            services.AddScoped<ITodayRepository, TodayRepository>();
            services.AddScoped<ICandleRepository, CandleRepository>();
            services.AddScoped<IJournalRepository, JournalRepository>();
            services.AddScoped<IResourceRepository, ResourceRepository>();
            services.AddScoped<ILivestreamRepository, LivestreamRepository>();
            services.AddScoped<IVideoRepository, VideoRepository>();
            services.AddScoped<IAdorationRepository, AdorationRepository>();
            services.AddScoped<ILivestreamEventRepository, LivestreamEventRepository>();
            services.AddScoped<IParishVideoRepository, ParishVideoRepository>();
            services.AddScoped<IAdorationHourRepository, AdorationHourRepository>();
            services.AddScoped<IParishDailyReadingRepository, ParishDailyReadingRepository>();
            services.AddScoped<IParishReadingPlanRepository, ParishReadingPlanRepository>();
            services.AddScoped<IParishNovenaRepository, ParishNovenaRepository>();
            services.AddScoped<ILiturgicalDayRepository, LiturgicalDayRepository>();
            services.AddScoped<ICatholicResourceRepository, CatholicResourceRepository>();
            services.AddScoped<IAdorationAdorerRepository, AdorationAdorerRepository>();
            services.AddScoped<INovenaMemberRepository, NovenaMemberRepository>();
            services.AddScoped<ILivestreamGoLiveRepository, LivestreamGoLiveRepository>();
            services.AddScoped<ILivestreamReminderRepository, LivestreamReminderRepository>();
            services.AddScoped<IRosaryGatheringRepository, RosaryGatheringRepository>();
            services.AddScoped<IParishRosaryGatheringRepository, ParishRosaryGatheringRepository>();
            services.AddScoped<ILiturgyCalendarRepository, LiturgyCalendarRepository>();
            services.AddScoped<IParishCalendarRepository, ParishCalendarRepository>();
            services.AddScoped<ISacramentMemberRepository, SacramentMemberRepository>();
            services.AddScoped<IWorshipSettingRepository, WorshipSettingRepository>();
            services.AddScoped<IWorshipServiceRepository, WorshipServiceRepository>();
            services.AddScoped<IWorshipServiceItemRepository, WorshipServiceItemRepository>();
            services.AddScoped<IRehearsalRepository, RehearsalRepository>();
            services.AddScoped<IWorshipTeamRepository, WorshipTeamRepository>();
            services.AddScoped<IWorshipRoleRepository, WorshipRoleRepository>();
            services.AddScoped<IPastorMessageRepository, PastorMessageRepository>();
            services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
            services.AddScoped<IConnectCardRepository, ConnectCardRepository>();
            services.AddScoped<IDocumentLibraryRepository, DocumentLibraryRepository>();
            services.AddScoped<IDocumentCenterRepository, DocumentCenterRepository>();
            services.AddScoped<IDocumentFormRepository, DocumentFormRepository>();
            services.AddSingleton<IPdfFormFiller, PdfFormFiller>();
            services.AddSingleton<IPdfWatermarker, PdfWatermarker>();
            PdfWatermarker.ConfigureFonts();
            services.AddScoped<IPostRepository, PostRepository>();
            services.AddScoped<IPostInteractionRepository, PostInteractionRepository>();
            services.AddScoped<ISurveyRepository, SurveyRepository>();
            services.AddScoped<ISurveyResponseRepository, SurveyResponseRepository>();
            services.AddScoped<IAuditReportRepository, AuditReportRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IClusterDashboardRepository, ClusterDashboardRepository>();
            services.AddScoped<IParish360Repository, Parish360Repository>();
            services.AddScoped<IReportRepository, ReportRepository>();
            services.AddScoped<IMemberReportRepository, MemberReportRepository>();
            services.AddScoped<IDirectoryReportRepository, DirectoryReportRepository>();
            services.AddScoped<IParishReportRepository, ParishReportRepository>();
            services.AddScoped<ISacramentReportRepository, SacramentReportRepository>();
            services.AddScoped<IMailingLabelRepository, MailingLabelRepository>();
            services.AddScoped<ICustomReportRepository, CustomReportRepository>();
            services.AddScoped<IStoreCategoryRepository, StoreCategoryRepository>();
            services.AddScoped<IStoreUnitRepository, StoreUnitRepository>();
            services.AddScoped<IStoreItemRepository, StoreItemRepository>();
            services.AddScoped<IStoreInventoryRepository, StoreInventoryRepository>();
            services.AddScoped<IStoreSaleRepository, StoreSaleRepository>();
            services.AddScoped<IStoreSaleSettingRepository, StoreSaleSettingRepository>();
            services.AddScoped<IStoreReturnRepository, StoreReturnRepository>();
            services.AddScoped<IStoreSalesReportRepository, StoreSalesReportRepository>();
            services.AddScoped<IStoreShopRepository, StoreShopRepository>();
            services.AddScoped<IStoreOrderRepository, StoreOrderRepository>();
            services.AddScoped<IStoreOrderSettingRepository, StoreOrderSettingRepository>();
            services.AddScoped<IStoreDeliveryRepository, StoreDeliveryRepository>();
            services.AddScoped<IStoreCatalogRepository, StoreCatalogRepository>();
            services.AddScoped<IStoreSettingRepository, StoreSettingRepository>();
            services.AddScoped<IStorePaymentRepository, StorePaymentRepository>();

            // Application
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<ICfrLaunchService, CfrLaunchService>();
            services.AddScoped<IParishService, ParishService>();
            services.AddScoped<IUserRightService, UserRightService>();
            services.AddScoped<ISupportDataService, SupportDataService>();
            services.AddScoped<IParishSettingService, ParishSettingService>();
            services.AddScoped<ICertificateTemplateService, CertificateTemplateService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IChurchProfileService, ChurchProfileService>();
            services.AddScoped<IParishProfileService, ParishProfileService>();
            services.AddScoped<IMissionParishService, MissionParishService>();
            services.AddScoped<IFamilyService, FamilyService>();
            services.AddScoped<IFamilyHeadService, FamilyHeadService>();
            services.AddScoped<IHouseholdService, HouseholdService>();
            services.AddScoped<ICertificateRequestService, CertificateRequestService>();
            services.AddScoped<IFamilyTransferRequestService, FamilyTransferRequestService>();
            services.AddScoped<IFamilyFormationService, FamilyFormationService>();
            services.AddScoped<IFamilyProfileService, FamilyProfileService>();
            services.AddScoped<IMemberProfileService, MemberProfileService>();
            services.AddScoped<IMemberService, MemberService>();
            services.AddScoped<IMemberNoteService, MemberNoteService>();
            services.AddScoped<IStaffService, StaffService>();
            services.AddScoped<IStaffNoteService, StaffNoteService>();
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
            services.AddScoped<ICommunicationCenterService, CommunicationCenterService>();
            services.AddScoped<ISacramentalRecordService, SacramentalRecordService>();
            services.AddScoped<ISacramentApplicationService, SacramentApplicationService>();
            services.AddScoped<IMyHouseholdService, MyHouseholdService>();
            services.AddScoped<ISacramentRequestService, SacramentRequestService>();
            services.AddScoped<IPublicRegistrationService, PublicRegistrationService>();
            services.AddScoped<IRegistrationService, RegistrationService>();
            services.AddScoped<IFamilyMemberRequestService, FamilyMemberRequestService>();
            services.AddScoped<IMinistryService, MinistryService>();
            services.AddScoped<ICommunityDirectoryService, CommunityDirectoryService>();
            services.AddScoped<IParishProgramService, ParishProgramService>();
            services.AddScoped<IActivityService, ActivityService>();
            services.AddScoped<IMeetingService, MeetingService>();
            services.AddScoped<IMyMinistryService, MyMinistryService>();
            services.AddScoped<IDailyReadingService, DailyReadingService>();
            services.AddScoped<ISongService, SongService>();
            services.AddScoped<IMassScheduleService, MassScheduleService>();
            services.AddScoped<IMassRequestService, MassRequestService>();
            services.AddScoped<IPrayerWallService, PrayerWallService>();
            services.AddScoped<IPrayerRequestService, PrayerRequestService>();
            services.AddScoped<IRosaryService, RosaryService>();
            services.AddScoped<INovenaService, NovenaService>();
            services.AddScoped<IReadingService, ReadingService>();
            services.AddScoped<IReadingPlanService, ReadingPlanService>();
            services.AddScoped<ITodayService, TodayService>();
            services.AddScoped<ICandleService, CandleService>();
            services.AddScoped<IJournalService, JournalService>();
            services.AddScoped<IResourceService, ResourceService>();
            services.AddScoped<ILivestreamService, LivestreamService>();
            services.AddScoped<IVideoService, VideoService>();
            services.AddScoped<IAdorationService, AdorationService>();
            services.AddScoped<ILivestreamEventService, LivestreamEventService>();
            services.AddScoped<IParishVideoService, ParishVideoService>();
            services.AddScoped<IAdorationHourService, AdorationHourService>();
            services.AddScoped<IParishDailyReadingService, ParishDailyReadingService>();
            services.AddScoped<IParishReadingPlanService, ParishReadingPlanService>();
            services.AddScoped<IParishNovenaService, ParishNovenaService>();
            services.AddScoped<ILiturgicalDayService, LiturgicalDayService>();
            services.AddScoped<ICatholicResourceService, CatholicResourceService>();
            services.AddScoped<IAdorationAdorerService, AdorationAdorerService>();
            services.AddScoped<INovenaMemberService, NovenaMemberService>();
            services.AddScoped<ILivestreamGoLiveService, LivestreamGoLiveService>();
            services.AddScoped<ILivestreamReminderService, LivestreamReminderService>();
            services.AddScoped<IRosaryGatheringService, RosaryGatheringService>();
            services.AddScoped<IParishRosaryGatheringService, ParishRosaryGatheringService>();
            services.AddScoped<ILiturgyCalendarService, LiturgyCalendarService>();
            services.AddScoped<IParishCalendarService, ParishCalendarService>();
            services.AddScoped<ISacramentMemberService, SacramentMemberService>();
            services.AddScoped<IWorshipSettingService, WorshipSettingService>();
            services.AddScoped<IWorshipServiceService, WorshipServiceService>();
            services.AddScoped<IWorshipTemplateService, WorshipTemplateService>();
            services.AddScoped<IWorshipServiceItemService, WorshipServiceItemService>();
            services.AddScoped<IRehearsalService, RehearsalService>();
            services.AddScoped<IWorshipTeamService, WorshipTeamService>();
            services.AddScoped<IWorshipRoleService, WorshipRoleService>();
            services.AddScoped<IPastorMessageService, PastorMessageService>();
            services.AddScoped<IAnnouncementService, AnnouncementService>();
            services.AddScoped<IConnectCardService, ConnectCardService>();
            services.AddScoped<IDocumentLibraryService, DocumentLibraryService>();
            services.AddScoped<IDocumentCenterService, DocumentCenterService>();
            services.AddScoped<IDocumentFormService, DocumentFormService>();
            services.AddScoped<IPostService, PostService>();
            services.AddScoped<IPostInteractionService, PostInteractionService>();
            services.AddScoped<ISurveyService, SurveyService>();
            services.AddScoped<ISurveyResponseService, SurveyResponseService>();
            services.AddScoped<IAuditReportService, AuditReportService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IClusterDashboardService, ClusterDashboardService>();
            services.AddScoped<IParish360Service, Parish360Service>();
            services.AddScoped<IMemberReportService, MemberReportService>();
            services.AddScoped<IDirectoryReportService, DirectoryReportService>();
            services.AddScoped<IParishReportService, ParishReportService>();
            services.AddScoped<ISacramentReportService, SacramentReportService>();
            services.AddScoped<IMailingLabelService, MailingLabelService>();
            services.AddScoped<ICustomReportService, CustomReportService>();
            services.AddScoped<IStoreCategoryService, StoreCategoryService>();
            services.AddScoped<IStoreUnitService, StoreUnitService>();
            services.AddScoped<IStoreItemService, StoreItemService>();
            services.AddScoped<IStoreInventoryService, StoreInventoryService>();
            services.AddScoped<IStoreSaleService, StoreSaleService>();
            services.AddScoped<IStoreSaleSettingService, StoreSaleSettingService>();
            services.AddScoped<IStoreReturnService, StoreReturnService>();
            services.AddScoped<IStoreSalesReportService, StoreSalesReportService>();
            services.AddScoped<IStoreShopService, StoreShopService>();
            services.AddScoped<IStoreOrderService, StoreOrderService>();
            services.AddScoped<IStoreOrderSettingService, StoreOrderSettingService>();
            services.AddScoped<IStoreDeliveryService, StoreDeliveryService>();
            services.AddScoped<IStoreCatalogService, StoreCatalogService>();
            services.AddScoped<IStoreSettingService, StoreSettingService>();
            services.AddScoped<IStorePaymentService, StorePaymentService>();
            services.AddScoped<IStorePaymentOfficeService, StorePaymentOfficeService>();
            services.AddScoped<IStorePaymentCallbackService, StorePaymentCallbackService>();
            services.AddScoped<IStorePaymentWebhookService, StorePaymentWebhookService>();
            services.Configure<StorePaymentWebhookSetting>(configuration.GetSection(StorePaymentWebhookSetting.SectionName));
            services.AddScoped<IStoreRefundService, StoreRefundService>();
            services.AddScoped<IStorePaymentJobService, StorePaymentJobService>();
            services.AddScoped<StorePaymentCallbackContext>();

            // The Mass reading sync: copies the readings of today and the coming days from the public USCCB page (ReadingFeed)
            services.Configure<ReadingFeedSetting>(configuration.GetSection(ReadingFeedSetting.SectionName));
            services.AddHttpClient<IUsccbReadingFeed, UsccbReadingFeed>();
            services.AddHostedService<ReadingFeedWorker>();

            // The expiry job of the Virtual Store orders: closes the orders whose hold has ended and releases their reserved stock (StoreOrderExpiry)
            services.Configure<StoreOrderExpirySetting>(configuration.GetSection(StoreOrderExpirySetting.SectionName));
            services.AddHostedService<StoreReservationExpiryWorker>();

            // The due-date reminder of the Documents Center: notifies the parishioners of a document whose due date is near (DocumentReminder)
            services.Configure<DocumentReminderSetting>(configuration.GetSection(DocumentReminderSetting.SectionName));
            services.AddHostedService<DocumentReminderWorker>();

            // The watermark of a View Only preview of the Documents Center: the viewer's name and the time of the view on every page (DocumentWatermark)
            services.Configure<DocumentWatermarkSetting>(configuration.GetSection(DocumentWatermarkSetting.SectionName));

            // The payment job (Phase D): expires the abandoned online payment attempts and sends the refunds that are due again (StorePaymentJob)
            services.Configure<StorePaymentJobSetting>(configuration.GetSection(StorePaymentJobSetting.SectionName));
            services.AddHostedService<StorePaymentJobWorker>();

            // Online card payment (Phase D): the gateway is the Fake (tests, e2e, Development) or MattMoney by StorePayment:Provider; the callback secret, the MattMoney keys and the
            // merchant key passphrase come from the user secrets (Development) or the environment, never a committed file; the signature of the provider's callbacks is checked before their body is bound
            services.AddPaymentGateway(configuration, StorePaymentLimits.PaymentSettingsSection);

            // Payment Settings of the store (a copy of Donor's): the key check of MattMoney's partner token API, MattMoney or the Fake by StorePayment:Provider (the steps that charge a card follow)
            var storeGateway = configuration.GetSection(StorePaymentLimits.PaymentSettingsSection).Get<PaymentGatewaySetting>() ?? new PaymentGatewaySetting();
            var storeMattMoney = configuration.GetSection(MattMoneyGatewaySetting.SectionName).Get<MattMoneyGatewaySetting>() ?? new MattMoneyGatewaySetting();
            if (string.Equals(storeGateway.Provider, PaymentGatewaySetting.MattMoneyProvider, StringComparison.OrdinalIgnoreCase))
            {
                services.AddHttpClient<IStorePaymentGateway, StoreMattMoneyGateway>(client =>
                {
                    client.BaseAddress = new Uri(storeMattMoney.BaseUrl.EndsWith('/') ? storeMattMoney.BaseUrl : storeMattMoney.BaseUrl + "/", UriKind.Absolute);
                    client.Timeout = TimeSpan.FromSeconds(storeMattMoney.TimeoutSeconds);
                });
            }
            else
            {
                services.AddSingleton<IStorePaymentGateway, StoreFakeGateway>();
            }
            services.AddScoped<StorePaymentSignatureFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<StorePaymentSignatureFilter>());

            // Security: the Parish service issues the portal's tokens (JWTSetting) and checks the menu rights on the server before every action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<FeatureAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<FeatureAccessFilter>());

            // The anonymous endpoints (the public registration) are rate limited per client address
            services.AddPublicRateLimit();

            // Shared library of the Diocese and Parish services (CatholicConnect.DPCommon): its repositories and services; the Excel workbook service its Institutions import needs
            services.AddDPCommonSetup();
            services.AddExcelWorkbookSetup();

            // CFR app hub launch: the sign-in from /sso/authorization (client credentials in CfrSync, address of the Diocese app in CfrLaunch)
            services.AddDPCfrLaunchSetup(configuration);

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Institution portal links of the invitation an institution's Admin gets when an institution is created (InstitutionPortal:SetPasswordUrl and SignInUrl, Institutions IN2)
            services.Configure<InstitutionPortalSetting>(configuration.GetSection(InstitutionPortalSetting.SectionName));

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.DPCommon);

            return services;
        }
    }
}
