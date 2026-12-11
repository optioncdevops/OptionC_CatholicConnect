namespace CatholicConnect.DPCommon.Application
{
    /// <summary>
    /// Dependency injection registrations of the DPCommon library, the code shared by the Diocese, Parish and Congregation services.
    /// The library is compiled into those hosts and registered like their own repositories and services; it has no controller and runs on no port of its own.
    /// </summary>
    public static class DPCommonExtension
    {
        /// <summary>
        /// Registers the repositories and services of the DPCommon library. The Diocese, Parish and Congregation hosts call it from their own AddDIServicesSetup,
        /// after IDapperHandler is registered; add each new repository and service of the library under the matching comment group.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDPCommonSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            // Infrastructure
            services.AddScoped<IReligiousPersonRepository, ReligiousPersonRepository>();
            services.AddScoped<ICongregationPresenceRepository, CongregationPresenceRepository>();
            services.AddScoped<ICongregationRequestRepository, CongregationRequestRepository>();
            services.AddScoped<ICongregationHouseRepository, CongregationHouseRepository>();
            services.AddScoped<ICongregationParishRepository, CongregationParishRepository>();
            services.AddScoped<ICongregationDocumentRepository, CongregationDocumentRepository>();
            services.AddScoped<ICongregationMemberRepository, CongregationMemberRepository>();
            services.AddScoped<ICongregationFormationRepository, CongregationFormationRepository>();
            services.AddScoped<ICongregationAssignmentRepository, CongregationAssignmentRepository>();
            services.AddScoped<ICongregationAbsenceRepository, CongregationAbsenceRepository>();
            services.AddScoped<IInstitutionRepository, InstitutionRepository>();
            services.AddScoped<IInstitutionParishRepository, InstitutionParishRepository>();
            services.AddScoped<IInstitutionImportRepository, InstitutionImportRepository>();
            services.AddScoped<IInstitutionInvitationRepository, InstitutionInvitationRepository>();
            services.AddScoped<ICongregationParishViewRepository, CongregationParishViewRepository>();
            services.AddScoped<ICongregationApprovalRepository, CongregationApprovalRepository>();
            services.AddScoped<ICongregationReportRepository, CongregationReportRepository>();
            services.AddScoped<IInstitutionReportRepository, InstitutionReportRepository>();
            services.AddScoped<IInstitutionComplianceRepository, InstitutionComplianceRepository>();
            services.AddScoped<ILegacySyncRepository, LegacySyncRepository>();
            services.AddScoped<INewsRepository, NewsRepository>();
            services.AddScoped<IChurchEventRepository, ChurchEventRepository>();
            services.AddScoped<INewsletterRepository, NewsletterRepository>();
            services.AddScoped<ICircularRepository, CircularRepository>();
            services.AddScoped<IOwnerSeminaryRepository, OwnerSeminaryRepository>();
            services.AddScoped<IUserSignatureRepository, UserSignatureRepository>();

            // Application
            services.AddScoped<IReligiousPersonService, ReligiousPersonService>();
            services.AddScoped<ICongregationPresenceService, CongregationPresenceService>();
            services.AddScoped<ICongregationRequestService, CongregationRequestService>();
            services.AddScoped<ICongregationHouseService, CongregationHouseService>();
            services.AddScoped<ICongregationParishService, CongregationParishService>();
            services.AddScoped<ICongregationDocumentService, CongregationDocumentService>();
            services.AddScoped<ICongregationMemberService, CongregationMemberService>();
            services.AddScoped<ICongregationFormationService, CongregationFormationService>();
            services.AddScoped<ICongregationAssignmentService, CongregationAssignmentService>();
            services.AddScoped<ICongregationAbsenceService, CongregationAbsenceService>();
            services.AddScoped<IInstitutionService, InstitutionService>();
            services.AddScoped<IInstitutionParishService, InstitutionParishService>();
            services.AddScoped<IInstitutionImportService, InstitutionImportService>();
            services.AddScoped<IInstitutionInvitationService, InstitutionInvitationService>();
            services.AddScoped<ICongregationParishViewService, CongregationParishViewService>();
            services.AddScoped<ICongregationApprovalService, CongregationApprovalService>();
            services.AddScoped<IInstitutionReportService, InstitutionReportService>();
            services.AddScoped<IInstitutionComplianceService, InstitutionComplianceService>();
            services.AddScoped<ICongregationPortalGuard, CongregationPortalGuard>();
            services.AddScoped<INewsService, NewsService>();
            services.AddScoped<IChurchEventService, ChurchEventService>();
            services.AddScoped<INewsletterService, NewsletterService>();
            services.AddScoped<ICircularService, CircularService>();
            services.AddScoped<IOwnerSeminaryService, OwnerSeminaryService>();
            services.AddScoped<IUserSignatureService, UserSignatureService>();
            services.AddScoped<ILegacySyncQueueService, LegacySyncQueueService>();
            services.AddValidatorsFromAssembly(typeof(DPCommonExtension).Assembly);

            return services;
        }

        /// <summary>
        /// Registers the CFR app hub launch of the Diocese and Parish services: the HTTP client, the token cache and the launch client, and binds the CfrSync (client credentials)
        /// and CfrLaunch (address of the Diocese app) sections. The Diocese and Parish hosts call it from their own AddDIServicesSetup.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">The host configuration that holds the CfrSync and CfrLaunch sections.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDPCfrLaunchSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<CfrSyncSetting>(configuration.GetSection(CfrSyncSetting.SectionName));
            services.Configure<CfrLaunchRedirectSetting>(configuration.GetSection(CfrLaunchRedirectSetting.SectionName));
            services.AddHttpBearerTokenCacheSetup();
            services.AddHttpClient(CfrLaunchConstants.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(CfrLaunchConstants.TimeoutSeconds));
            services.AddSingleton<ICfrLaunchClient, CfrLaunchClient>();
            services.AddSingleton<ICfrArcAlertsClient, CfrArcAlertsClient>();

            return services;
        }

        /// <summary>
        /// Registers the legacy sync operations and the background queue processor (owner decision O18) in the one host that runs the worker and calls the
        /// legacy API (the Diocese API). That host also registers the shared sync client (AddLegacyDioceseSyncSetup) and the LegacyDioceseApi settings; the
        /// Parish API only queues (AddDPCommonSetup) and holds no legacy key.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDPCommonLegacySyncSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddScoped<ILegacySyncService, LegacySyncService>();
            services.AddScoped<ILegacySyncProcessor, LegacySyncProcessor>();
            return services;
        }
    }
}
