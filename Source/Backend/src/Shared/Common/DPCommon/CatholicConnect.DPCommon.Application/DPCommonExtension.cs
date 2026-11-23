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
            services.AddScoped<ICongregationWorkRepository, CongregationWorkRepository>();
            services.AddScoped<ICongregationParishViewRepository, CongregationParishViewRepository>();
            services.AddScoped<ICongregationApprovalRepository, CongregationApprovalRepository>();
            services.AddScoped<ICongregationReportRepository, CongregationReportRepository>();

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
            services.AddScoped<ICongregationWorkService, CongregationWorkService>();
            services.AddScoped<ICongregationParishViewService, CongregationParishViewService>();
            services.AddScoped<ICongregationApprovalService, CongregationApprovalService>();
            services.AddScoped<ICongregationPortalGuard, CongregationPortalGuard>();
            services.AddValidatorsFromAssembly(typeof(DPCommonExtension).Assembly);

            return services;
        }
    }
}
