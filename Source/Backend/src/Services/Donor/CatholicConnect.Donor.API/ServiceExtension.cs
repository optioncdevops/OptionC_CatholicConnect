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

            // Security: the Donor service issues the donor app's tokens (JWTSetting) and checks the role on the server before every guarded action
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<DonorRoleAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<DonorRoleAccessFilter>());

            // Payment gateway (PaymentGateway): Provider picks the implementation at start-up (only Stub exists until the MattMoney step); the
            // callback secret comes from the user-secrets (Development) or the environment, never a committed file; the signature of the
            // provider's callbacks is checked before their body is bound
            services.Configure<PaymentGatewaySetting>(configuration.GetSection(PaymentGatewaySetting.SectionName));
            var gateway = configuration.GetSection(PaymentGatewaySetting.SectionName).Get<PaymentGatewaySetting>() ?? new PaymentGatewaySetting();
            if (!string.Equals(gateway.Provider, PaymentGatewaySetting.StubProvider, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(DonorMessages.PaymentProviderNotSupported);
            }

            services.AddScoped<IPaymentGateway, StubPaymentGateway>();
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
