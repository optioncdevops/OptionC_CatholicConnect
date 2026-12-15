namespace CatholicConnect.AIAssistant.API
{
    /// <summary>
    /// Dependency injection registrations for the AIAssistant API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the AIAssistant API.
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
            services.AddScoped<IAIAssistantRepository, AIAssistantRepository>();
            services.AddScoped<IAICustomerRepository, AICustomerRepository>();
            services.AddScoped<IAICustomerKeyRepository, AICustomerKeyRepository>();
            services.AddScoped<IAICustomerUserRepository, AICustomerUserRepository>();
            services.AddScoped<IStaffAccessRepository, StaffAccessRepository>();
            services.AddScoped<IAIUsageRepository, AIUsageRepository>();
            services.AddScoped<IAIProviderRepository, AIProviderRepository>();
            services.AddScoped<IAIRetentionRepository, AIRetentionRepository>();
            services.AddScoped<IAIKnowledgeRepository, AIKnowledgeRepository>();
            services.AddScoped<IAIRuleRepository, AIRuleRepository>();
            services.AddScoped<IAIFaqRepository, AIFaqRepository>();
            services.AddScoped<IAIQuestionRepository, AIQuestionRepository>();
            services.AddScoped<IAISettingRepository, AISettingRepository>();
            services.AddScoped<IAISecurityRepository, AISecurityRepository>();
            services.AddScoped<IAICustomerReportRepository, AICustomerReportRepository>();
            services.AddScoped<IAIFeedbackRepository, AIFeedbackRepository>();

            // Application
            services.AddScoped<IAIAssistantService, AIAssistantService>();
            services.AddScoped<IAICustomerService, AICustomerService>();
            services.AddScoped<IAICustomerKeyService, AICustomerKeyService>();
            services.AddScoped<IAICustomerUserService, AICustomerUserService>();
            services.AddScoped<IStaffAccessService, StaffAccessService>();
            services.AddScoped<IAIUsageService, AIUsageService>();
            services.AddScoped<IAIProviderService, AIProviderService>();
            services.AddScoped<IAIRetentionService, AIRetentionService>();
            services.AddScoped<IAIKnowledgeService, AIKnowledgeService>();
            services.AddScoped<IAIRuleService, AIRuleService>();
            services.AddScoped<IAIFaqService, AIFaqService>();
            services.AddScoped<IAIQuestionService, AIQuestionService>();
            services.AddScoped<IAISettingService, AISettingService>();
            services.AddScoped<IAISecurityService, AISecurityService>();
            services.AddScoped<IAICustomerReportService, AICustomerReportService>();
            services.AddScoped<IAIFeedbackService, AIFeedbackService>();

            // AI Settings (script 073): the AIChat and AIRetention values the service uses are appsettings (or the code defaults) with the values stored in AIAssistant.SettingOverride applied. The
            // singleton store stands behind IOptions of both classes, so every consumer keeps reading options.Value; the refresh hosted service loads it at start (it is registered before the retention
            // job, which reads its values when it starts) and every 30 seconds. The Configure calls below stay: they feed the options factories the store builds its snapshots from.
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IAISettingStore, AISettingStore>();
            services.AddSingleton<IOptions<AIChatSetting>, AIChatSettingOptions>();
            services.AddSingleton<IOptions<AIRetentionSetting>, AIRetentionSettingOptions>();
            services.AddHostedService<AISettingRefreshHostedService>();

            // Daily retention job (AIRetention): chat text older than the retention days and old history rows; off in Development, no secret in the section
            services.Configure<AIRetentionSetting>(configuration.GetSection(AIRetentionSetting.SectionName));
            services.AddHostedService<AIRetentionHostedService>();

            // Automatic FAQ job (AIChat:FaqAutoLearn*): makes Active FAQ entries from the questions asked often enough, with no signed-in user and no staff step. It reads its settings live from the store
            // (on by default, every 30 minutes) and does nothing while the question statistics or the FAQ answers are off. The services it needs (the question and FAQ repositories, the screen) are below.
            services.AddScoped<IAIFaqAutoLearnService, AIFaqAutoLearnService>();
            services.AddHostedService<AIFaqAutoLearnHostedService>();

            // Master key of the client API keys (AIAssistantSecurity): the value comes from user secrets or the environment, never from a committed file; the host starts without it
            services.Configure<AIAssistantSecuritySetting>(configuration.GetSection(AIAssistantSecuritySetting.SectionName));
            services.AddSingleton<IAIKeyEncryptionService, AIKeyEncryptionService>();

            // Portal chat and provider calls (AIChat): settings with defaults, the platform key values (user secrets or the environment only), the provider HttpClient that never follows a redirect
            // and connects only to public addresses, and one adapter per provider kind (Anthropic, OpenAI, Gemini and OpenAI compatible)
            services.Configure<AIChatSetting>(configuration.GetSection(AIChatSetting.SectionName));
            services.Configure<AIPlatformKeySetting>(configuration.GetSection(AIPlatformKeySetting.SectionName));
            services.AddHttpClient(AIChatSetting.HttpClientName, client => client.DefaultRequestHeaders.UserAgent.ParseAdd(AIChatSetting.UserAgent)).ConfigurePrimaryHttpMessageHandler(AIOutboundConnection.CreateHandler);
            services.AddSingleton<IAIPlatformKeyProvider, AIPlatformKeyProvider>();
            services.AddSingleton<IAIHostResolver, DnsHostResolver>();
            services.AddSingleton<IAIProviderHostPolicy, AIProviderHostPolicy>();
            services.AddSingleton<IAIProviderAdapter, AnthropicAdapter>();
            services.AddSingleton<IAIProviderAdapter>(provider => ActivatorUtilities.CreateInstance<OpenAIChatAdapter>(provider, AIProviderKind.OpenAI));
            services.AddSingleton<IAIProviderAdapter>(provider => ActivatorUtilities.CreateInstance<OpenAIChatAdapter>(provider, AIProviderKind.OpenAICompatible));
            services.AddSingleton<IAIProviderAdapter, GeminiAdapter>();
            services.AddSingleton<IAIProviderAdapterResolver, AIProviderAdapterResolver>();
            services.AddScoped<IAIChatRepository, AIChatRepository>();
            services.AddScoped<IAIDataToolRepository, AIDataToolRepository>();
            services.AddScoped<IAIModelCallRepository, AIModelCallRepository>();
            services.AddScoped<IAIModelCallService, AIModelCallService>();
            // Token savings: the FAQ answer store (a question that matches an Active entry is answered with no model call) and the question statistics; the chat side never fails the chat
            // The organization names are kept in memory for AIChat:FaqTenantNamesCacheMinutes (IMemoryCache): one read per period, not one per message
            services.AddMemoryCache();
            services.AddScoped<IAIFaqTenantNameService, AIFaqTenantNameService>();
            services.AddScoped<IAIFaqScreeningService, AIFaqScreeningService>();
            services.AddScoped<IAIFaqChatService, AIFaqChatService>();
            services.AddScoped<IAIDataToolService, AIDataToolService>();
            services.AddScoped<IAIDataAnswerService, AIDataAnswerService>();

            // AI actions (phase 4, writes, off by default: AIChat:ActionsEnabled): the proposals are stored in AIAssistant.PendingAction; an APPROVED change goes to the real Diocese or Parish API with the user's OWN bearer token (taken
            // from the current request, never stored). The addresses are deployment values (AIPortalApi section, empty = the portal has no actions); the HttpClient is its own: no redirect, no cookie, its own timeout, never the provider client.
            services.Configure<AIPortalApiSetting>(configuration.GetSection(AIPortalApiSetting.SectionName));
            services.AddHttpContextAccessor();
            services.AddHttpClient(AIPortalApiSetting.HttpClientName, client =>
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.DefaultRequestHeaders.UserAgent.ParseAdd(AIChatSetting.UserAgent);
            }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = false, ConnectTimeout = TimeSpan.FromSeconds(10) });
            services.AddScoped<IAIUserTokenProvider, AIUserTokenProvider>();
            services.AddScoped<IAIPortalApiClient, AIPortalApiClient>();
            services.AddScoped<IAIActionRepository, AIActionRepository>();
            services.AddScoped<IAIActionService, AIActionService>();
            services.AddScoped<IAINavigationService, AINavigationService>();
            services.AddScoped<IAIActionResolver, AIActionResolver>();
            services.AddScoped<IAIChatService, AIChatService>();
            services.AddScoped<IAIKeyTestService, AIKeyTestService>();

            // Security: the management pages of the Acutis portal check the Acutis token and the staff right on the server before every action
            services.AddStaffAccessFilter();

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Uploaded files (ApplicationFilePath:Doc_BasePath)
            services.AddFileHandlerSetup(configuration, FilePortalFolder.AIAssistant);

            return services;
        }
    }
}
