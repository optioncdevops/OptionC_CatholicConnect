namespace CatholicConnect.Unified.Tests.MailService
{
    /// <summary>
    /// Tests for <see cref="MailServiceExtension"/>: the registration of the SMTP mail service and its settings.
    /// </summary>
    public class MailServiceExtensionTests
    {
        [Fact]
        public void AddMailServiceSetup_Services_RegistersTheMailServiceAsScoped()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();

            _ = services.AddMailServiceSetup(configuration);

            var descriptor = Assert.Single(services, candidate => candidate.ServiceType == typeof(ISmtpMailService));
            Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
            Assert.Equal(typeof(SmtpMailService), descriptor.ImplementationType);
        }

        [Fact]
        public void AddMailServiceSetup_Configuration_BindsTheSmtpSection()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["SMTPMailConfig:SendMailFlag"] = "1",
                    ["SMTPMailConfig:SMTPServer"] = "smtp.example.org",
                    ["SMTPMailConfig:SMTPPort"] = "2525",
                    ["SMTPMailConfig:MUserName"] = "sender@example.org",
                    ["SMTPMailConfig:IsSSLEnabled"] = "0"
                })
                .Build();
            _ = services.AddMailServiceSetup(configuration);
            using var provider = services.BuildServiceProvider();

            var config = provider.GetRequiredService<IOptions<SmtpMailConfig>>().Value;

            Assert.True(config.IsSendEnabled);
            Assert.Equal("smtp.example.org", config.SMTPServer);
            Assert.Equal(2525, config.PortNumber);
            Assert.Equal("sender@example.org", config.MUserName);
            Assert.False(config.UseSsl);
        }

        [Fact]
        public void AddMailServiceSetup_SectionMissing_KeepsSendingOff()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();
            _ = services.AddMailServiceSetup(configuration);
            using var provider = services.BuildServiceProvider();

            Assert.False(provider.GetRequiredService<IOptions<SmtpMailConfig>>().Value.IsSendEnabled);
        }

        [Fact]
        public void AddMailServiceSetup_Provider_ResolvesTheSmtpImplementation()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();
            _ = services.AddLogging();
            _ = services.AddMailServiceSetup(configuration);
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            Assert.IsType<SmtpMailService>(scope.ServiceProvider.GetRequiredService<ISmtpMailService>());
        }

        [Fact]
        public void AddMailServiceSetup_Call_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();

            Assert.Same(services, services.AddMailServiceSetup(configuration));
        }

        [Fact]
        public void AddMailServiceSetup_NullArguments_ThrowArgumentNullException()
        {
            var configuration = new ConfigurationBuilder().Build();

            Assert.Throws<ArgumentNullException>(() => MailServiceExtension.AddMailServiceSetup(null!, configuration));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddMailServiceSetup(null!));
        }
    }
}
