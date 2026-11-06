namespace CatholicConnect.Unified.MailService
{
    /// <summary>
    /// Registers the mail services in a service host that sends e-mail.
    /// </summary>
    public static class MailServiceExtension
    {
        /// <summary>
        /// Binds the SMTPMailConfig section and registers <see cref="ISmtpMailService"/>.
        /// Sending stays off until SMTPMailConfig:SendMailFlag is "1".
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <param name="configuration">Application configuration holding the SMTPMailConfig section.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddMailServiceSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<SmtpMailConfig>(configuration.GetSection(SmtpMailConfig.SectionName));
            services.AddScoped<ISmtpMailService, SmtpMailService>();

            return services;
        }
    }
}
