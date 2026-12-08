namespace CatholicConnect.JobPortal.API
{
    /// <summary>
    /// Dependency injection registrations for the JobPortal API host.
    /// </summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Registers the Dapper handler (SQL Server), repositories, services and validators used by the JobPortal API.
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

            // The Donor and Event database (ConnectionStrings:EdConnString, optionccom_ed), read only: the organization users of an e-mail at sign-in
            services.AddScoped<IEdDapperHandler, EdDapperHandler>();

            // Infrastructure
            services.AddScoped<IJobPortalRepository, JobPortalRepository>();
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<IJobRepository, JobRepository>();
            services.AddScoped<IEmployerRepository, EmployerRepository>();
            services.AddScoped<IFormTemplateRepository, FormTemplateRepository>();
            services.AddScoped<IProfileRepository, ProfileRepository>();
            services.AddScoped<IResumeRepository, ResumeRepository>();
            services.AddScoped<IPreferenceRepository, PreferenceRepository>();
            services.AddScoped<IJobSearchRepository, JobSearchRepository>();
            services.AddScoped<ISavedJobRepository, SavedJobRepository>();
            services.AddScoped<IApplicationRepository, ApplicationRepository>();
            services.AddScoped<IApplicantRepository, ApplicantRepository>();
            services.AddScoped<IHiringRepository, HiringRepository>();
            services.AddScoped<INoticeRepository, NoticeRepository>();
            services.AddScoped<IJobAlertRepository, JobAlertRepository>();
            services.AddScoped<IBackgroundJobRepository, BackgroundJobRepository>();
            services.AddScoped<ITalentRepository, TalentRepository>();
            services.AddScoped<IInvitationRepository, InvitationRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IReportRepository, ReportRepository>();

            // Application
            services.AddScoped<IJobPortalService, JobPortalService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IJobService, JobService>();
            services.AddScoped<IEmployerService, EmployerService>();
            services.AddScoped<IFormTemplateService, FormTemplateService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IResumeService, ResumeService>();
            services.AddScoped<IPreferenceService, PreferenceService>();
            services.AddScoped<IJobSearchService, JobSearchService>();
            services.AddScoped<ISavedJobService, SavedJobService>();
            services.AddScoped<IApplicationService, ApplicationService>();
            services.AddScoped<IApplicantService, ApplicantService>();
            services.AddScoped<INoticeService, NoticeService>();
            services.AddScoped<IJobAlertService, JobAlertService>();
            services.AddScoped<IBackgroundJobService, BackgroundJobService>();
            services.AddScoped<ITalentService, TalentService>();
            services.AddScoped<IInvitationService, InvitationService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IReportService, ReportService>();

            // The poster check of the job, employer and form template actions ([PosterAccess]), registered for every action
            services.AddScoped<PosterAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<PosterAccessFilter>());

            // The Job Seeker check of the profile, résumé and preference actions ([SeekerAccess], phase JP3), registered for every action
            services.AddScoped<SeekerAccessFilter>();
            services.Configure<MvcOptions>(options => options.Filters.AddService<SeekerAccessFilter>());

            // The 429 of the message rate (phase JP5): the shared BaseController maps that code to 400, so this filter sets the status of that answer
            services.Configure<MvcOptions>(options => options.Filters.Add<TooManyRequestsResultFilter>());

            // Job Portal access tokens (JWTSetting, audience CatholicConnect.JobPortal)
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

            // CFR app hub launch: the sign-in from /sso/authorization (client credentials of the Job Portal product in CfrSync)
            services.AddDPCfrLaunchSetup(configuration);

            // FluentValidation - validators run before controller actions
            services.AddValidatorsFromAssembly(typeof(ServiceExtension).Assembly);

            // Mail (SMTPMailConfig)
            services.AddMailServiceSetup(configuration);

            // Forgot / reset password: the address of the reset page (PasswordReset:ResetUrl)
            services.Configure<PasswordResetSetting>(configuration.GetSection(PasswordResetSetting.SectionName));

            // Uploaded files ({ApplicationFilePath:Doc_BasePath}\JobPortal)
            services.AddFileHandlerSetup(configuration, JobPortalFilePaths.PortalFolder);

            // The background worker of phase JP6 (BackgroundJob: the job alerts, the clean-up of old read notices; NoticeMail: the digest mail). Both are off in
            // every committed settings file; with BackgroundJob:Enabled false the worker returns at once
            services.Configure<BackgroundJobSetting>(configuration.GetSection(BackgroundJobSetting.SectionName));
            services.Configure<NoticeMailSetting>(configuration.GetSection(NoticeMailSetting.SectionName));
            services.AddHostedService<JobPortalWorker>();

            return services;
        }
    }
}
