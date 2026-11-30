namespace CatholicConnect.Donor.API
{
    /// <summary>
    /// Dependency injection registrations for the Donor API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services, the token issuer, the role check, the payment gateway with its
        /// callback signature check and the validators used by the Donor API.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">Application configuration (connection string, mail, password reset, payment gateway and file settings).</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddDIServicesSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            // SQL Server through Dapper: QueryText.cs (SQL text), StoredProcedure.cs (procedure names) and Params.cs (parameter names) of the Infrastructure project
            services.AddScoped<IDapperHandler, DapperHandler>();

            // Infrastructure
            services.AddScoped<IDonorRepository, DonorRepository>();
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
            services.AddScoped<IRegistrationRepository, RegistrationRepository>();
            services.AddScoped<ILookupRepository, LookupRepository>();
            services.AddScoped<IOrganizationRepository, OrganizationRepository>();
            services.AddScoped<IProfileRepository, ProfileRepository>();
            services.AddScoped<IGroupRepository, GroupRepository>();
            services.AddScoped<IMembershipRepository, MembershipRepository>();
            services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
            services.AddScoped<IDonorImportRepository, DonorImportRepository>();
            services.AddScoped<IEventRepository, EventRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IInHandRepository, InHandRepository>();
            services.AddScoped<IDonationRepository, DonationRepository>();
            services.AddScoped<ICommitmentRepository, CommitmentRepository>();
            services.AddScoped<IPledgeRepository, PledgeRepository>();
            services.AddScoped<IGivingRepository, GivingRepository>();
            services.AddScoped<IWishlistRepository, WishlistRepository>();
            services.AddScoped<IPaymentRepository, PaymentRepository>();
            services.AddScoped<IEventDonorRepository, EventDonorRepository>();
            services.AddScoped<IEventSettingRepository, EventSettingRepository>();
            services.AddScoped<IEventShareRepository, EventShareRepository>();
            services.AddScoped<IEventTreeRepository, EventTreeRepository>();
            services.AddScoped<IFeedbackRepository, FeedbackRepository>();
            services.AddScoped<ISurveyRepository, SurveyRepository>();
            services.AddScoped<ISurveySettingRepository, SurveySettingRepository>();
            services.AddScoped<ISurveyAnswerRepository, SurveyAnswerRepository>();
            services.AddScoped<ISurveyReportRepository, SurveyReportRepository>();
            services.AddScoped<ISurveyShareRepository, SurveyShareRepository>();
            services.AddScoped<IDonorReportRepository, DonorReportRepository>();
            services.AddScoped<IDonationReportRepository, DonationReportRepository>();
            services.AddScoped<IFailedDonationReportRepository, FailedDonationReportRepository>();
            services.AddScoped<IGroupReportRepository, GroupReportRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();

            // Application
            services.AddScoped<IDonorService, DonorService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddScoped<IRegistrationService, RegistrationService>();
            services.AddScoped<ILookupService, LookupService>();
            services.AddScoped<IOrganizationService, OrganizationService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IGroupService, GroupService>();
            services.AddScoped<IMembershipService, MembershipService>();
            services.AddScoped<ISubscriptionService, SubscriptionService>();

            // Organisation logos uploaded in the Acutis portal (AcutisLogo:BaseUrl, the ParishAcutis API; its logo action is anonymous): the Subscribe page shows
            // them first and Donor's own logo otherwise; an empty or placeholder URL turns the read off; redirects are not followed
            services.Configure<AcutisLogoSetting>(configuration.GetSection(AcutisLogoSetting.SectionName));
            services.AddHttpClient(AcutisLogoSetting.HttpClientName, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(AcutisLogoSetting.TimeoutSeconds);
                client.MaxResponseContentBufferSize = AcutisLogoSetting.MaxResponseBytes;
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            services.AddSingleton<IAcutisLogoClient, AcutisLogoClient>();
            services.AddScoped<IDonorImportService, DonorImportService>();
            services.AddScoped<IEventService, EventService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IInHandService, InHandService>();
            services.AddScoped<IDonationService, DonationService>();
            services.AddScoped<ICommitmentService, CommitmentService>();
            services.AddScoped<IPledgeService, PledgeService>();
            services.AddScoped<IGivingService, GivingService>();
            services.AddScoped<IWishlistService, WishlistService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IEventDonorService, EventDonorService>();
            services.AddScoped<IEventSettingService, EventSettingService>();
            services.AddScoped<IEventShareService, EventShareService>();
            services.AddScoped<IEventTreeService, EventTreeService>();
            services.AddScoped<IFeedbackService, FeedbackService>();
            services.AddScoped<ISurveyService, SurveyService>();
            services.AddScoped<ISurveySettingService, SurveySettingService>();
            services.AddScoped<ISurveyAnswerService, SurveyAnswerService>();
            services.AddScoped<ISurveyReportService, SurveyReportService>();
            services.AddScoped<ISurveyShareService, SurveyShareService>();
            services.AddScoped<IDonorReportService, DonorReportService>();
            services.AddScoped<IDonationReportService, DonationReportService>();
            services.AddScoped<IFailedDonationReportService, FailedDonationReportService>();
            services.AddScoped<IGroupReportService, GroupReportService>();
            services.AddScoped<IDashboardService, DashboardService>();

            // Security: the Donor service issues the donor app's tokens (JWTSetting) and checks the role on the server before every guarded action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<DonorRoleAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<DonorRoleAccessFilter>());

            // Payment gateway: MattMoney:Enabled picks MattMoneyPaymentGateway (a typed HttpClient on MattMoney:BaseUrl with MattMoney:TimeoutSeconds;
            // every MattMoney setting and the callback secret are checked here, so a half-configured API does not start), else PaymentGateway:Provider
            // must be Stub (StubPaymentGateway: tests, e2e, Development). Secrets (callback secret, AppKey, PlatformKey, OrgKeyEncryptionKey) come from
            // the user-secrets (Development) or the environment, never a committed file; the signature of the provider's callbacks is checked
            // before their body is bound
            services.Configure<PaymentGatewaySetting>(configuration.GetSection(PaymentGatewaySetting.SectionName));
            services.Configure<MattMoneySetting>(configuration.GetSection(MattMoneySetting.SectionName));
            services.Configure<RecurringChargeSetting>(configuration.GetSection(RecurringChargeSetting.SectionName));
            services.AddSingleton(TimeProvider.System);
            var gateway = configuration.GetSection(PaymentGatewaySetting.SectionName).Get<PaymentGatewaySetting>() ?? new PaymentGatewaySetting();
            var mattMoney = configuration.GetSection(MattMoneySetting.SectionName).Get<MattMoneySetting>() ?? new MattMoneySetting();
            if (mattMoney.Enabled)
            {
                bool baseValid = Uri.TryCreate(mattMoney.BaseUrl, UriKind.Absolute, out var baseUri) && (baseUri.Scheme == Uri.UriSchemeHttps || (baseUri.Scheme == Uri.UriSchemeHttp && baseUri.IsLoopback));
                bool returnValid = Uri.TryCreate(mattMoney.ReturnUrl, UriKind.Absolute, out var returnUri) && (returnUri.Scheme == Uri.UriSchemeHttps || (returnUri.Scheme == Uri.UriSchemeHttp && returnUri.IsLoopback));
                if (!baseValid || !returnValid || string.IsNullOrWhiteSpace(mattMoney.AppKey) || string.IsNullOrWhiteSpace(mattMoney.PlatformKey) || mattMoney.OrgKeyEncryptionKey.Length < MattMoneySetting.EncryptionKeyMinLength || mattMoney.OrgKeyEncryptionKey.Length > PaymentLimits.EncryptionKeyMaxLength || gateway.CallbackSecret.Length < PaymentGatewaySetting.CallbackSecretMinLength || mattMoney.TimeoutSeconds <= 0)
                {
                    throw new InvalidOperationException(DonorMessages.MattMoneySettingsInvalid);
                }

                string root = mattMoney.BaseUrl.EndsWith('/') ? mattMoney.BaseUrl : mattMoney.BaseUrl + "/";
                services.AddHttpClient<IPaymentGateway, MattMoneyPaymentGateway>(client =>
                {
                    client.BaseAddress = new Uri(root, UriKind.Absolute);
                    client.Timeout = TimeSpan.FromSeconds(mattMoney.TimeoutSeconds);
                });
            }
            else if (string.Equals(gateway.Provider, PaymentGatewaySetting.StubProvider, StringComparison.OrdinalIgnoreCase))
            {
                services.AddScoped<IPaymentGateway, StubPaymentGateway>();
            }
            else
            {
                throw new InvalidOperationException(DonorMessages.PaymentProviderNotSupported);
            }

            services.AddScoped<IPaymentProviderRepository, PaymentProviderRepository>();
            services.AddScoped<IPaymentAccountService, PaymentAccountService>();
            services.AddScoped<IRecurringChargeService, RecurringChargeService>();
            if (mattMoney.Enabled)
            {
                // The daily job of the automatic instalments (RecurringCharge) charges through MattMoney only: with the stub it is never registered
                services.AddHostedService<RecurringChargeJob>();
            }

            services.AddScoped<PaymentSignatureFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<PaymentSignatureFilter>());

            // Shared library of the Event and Donor services (CatholicConnect.EDCommon): its repositories and services
            services.AddEDCommonSetup();

            // CFR sync shared with the Event service (CfrSync:BaseUrl, ClientId, ClientSecret; the secret comes from user secrets or the environment, never a committed file)
            services.AddCfrSyncSetup(configuration);

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Forgot / reset password: the address of the reset page of the donor app (PasswordReset:ResetUrl)
            services.Configure<PasswordResetSetting>(configuration.GetSection(PasswordResetSetting.SectionName));

            // Uploaded files (ApplicationFilePath:Doc_BasePath): donor photos (DonorProfile/) and organisation logos (OrganizationLogo/, also served to donors by Subscription/GetLogo) and event images (EventImage/)
            services.AddFileHandlerSetup(configuration);

            // Import Donors workbooks (BSoft.XlsxForge through IExcelWorkbookService): the template is built and the upload read in memory, never stored
            services.AddExcelWorkbookSetup();

            return services;
        }
    }
}
