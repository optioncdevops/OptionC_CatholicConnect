namespace CatholicConnect.Payments
{
    /// <summary>
    /// Registration of the payment gateway of a service: binds the settings, picks the implementation from the Provider setting and checks the MattMoney settings so a
    /// half-configured API does not start.
    /// </summary>
    public static class PaymentGatewayExtension
    {
        /// <summary>
        /// Registers <see cref="IPaymentGateway"/> (Fake or MattMoney by the Provider setting), <see cref="IPaymentSignatureVerifier"/> and the settings.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="sectionName">The section of the payment gateway settings (the Parish service uses StorePayment).</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddPaymentGateway(this IServiceCollection services, IConfiguration configuration, string sectionName)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);
            services.Configure<PaymentGatewaySetting>(configuration.GetSection(sectionName));
            services.Configure<MattMoneyGatewaySetting>(configuration.GetSection(MattMoneyGatewaySetting.SectionName));
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IPaymentSignatureVerifier, PaymentSignatureVerifier>();
            var gateway = configuration.GetSection(sectionName).Get<PaymentGatewaySetting>() ?? new PaymentGatewaySetting();
            var mattMoney = configuration.GetSection(MattMoneyGatewaySetting.SectionName).Get<MattMoneyGatewaySetting>() ?? new MattMoneyGatewaySetting();
            if (string.Equals(gateway.Provider, PaymentGatewaySetting.MattMoneyProvider, StringComparison.OrdinalIgnoreCase))
            {
                bool baseValid = Uri.TryCreate(mattMoney.BaseUrl, UriKind.Absolute, out var baseUri) && (baseUri.Scheme == Uri.UriSchemeHttps || (baseUri.Scheme == Uri.UriSchemeHttp && baseUri.IsLoopback));
                bool returnValid = Uri.TryCreate(mattMoney.ReturnUrl, UriKind.Absolute, out var returnUri) && (returnUri.Scheme == Uri.UriSchemeHttps || (returnUri.Scheme == Uri.UriSchemeHttp && returnUri.IsLoopback));
                if (!baseValid || !returnValid || string.IsNullOrWhiteSpace(mattMoney.AppKey) || mattMoney.OrgKeyEncryptionKey.Length < PaymentLimits.EncryptionKeyMinLength || mattMoney.OrgKeyEncryptionKey.Length > PaymentLimits.EncryptionKeyMaxLength || gateway.CallbackSecret.Length < PaymentLimits.CallbackSecretMinLength || mattMoney.TimeoutSeconds <= 0)
                {
                    throw new InvalidOperationException(PaymentMessages.MattMoneySettingsInvalid);
                }

                string root = mattMoney.BaseUrl.EndsWith('/') ? mattMoney.BaseUrl : mattMoney.BaseUrl + "/";
                services.AddHttpClient<IPaymentGateway, MattMoneyPaymentGateway>(client =>
                {
                    client.BaseAddress = new Uri(root, UriKind.Absolute);
                    client.Timeout = TimeSpan.FromSeconds(mattMoney.TimeoutSeconds);
                });
            }
            else if (string.Equals(gateway.Provider, PaymentGatewaySetting.FakeProvider, StringComparison.OrdinalIgnoreCase))
            {
                services.AddSingleton<IPaymentGateway, FakePaymentGateway>();
            }
            else
            {
                throw new InvalidOperationException(PaymentMessages.ProviderNotSupported);
            }

            return services;
        }
    }
}
