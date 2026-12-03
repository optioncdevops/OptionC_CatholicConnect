namespace CatholicConnect.EDCommon.Application.Tests
{
    /// <summary>
    /// Tests for <see cref="EDCommonExtension"/>: the registration entry point the Event and Donor hosts call.
    /// </summary>
    public class EDCommonExtensionTests
    {
        [Fact]
        public void AddEDCommonSetup_Services_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();

            var result = services.AddEDCommonSetup();

            Assert.Same(services, result);
        }

        [Fact]
        public void AddEDCommonSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => EDCommonExtension.AddEDCommonSetup(null!));
        }

        [Fact]
        public void AddCfrSyncSetup_Services_RegistersTheCfrSyncParts()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();

            var result = services.AddCfrSyncSetup(configuration);

            Assert.Same(services, result);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICfrSyncRepository) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICfrPushService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICfrSyncService) && descriptor.Lifetime == ServiceLifetime.Scoped);
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICfrSyncClient) && descriptor.Lifetime == ServiceLifetime.Singleton);
        }

        [Fact]
        public void AddCfrSyncSetup_Configuration_BindsTheCfrSyncSection()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["CfrSync:BaseUrl"] = "https://cfr.example.org/", ["CfrSync:Event:ClientId"] = "event-client", ["CfrSync:Event:ClientSecret"] = "event-secret", ["CfrSync:Donor:ClientId"] = "donor-client", ["CfrSync:Donor:ClientSecret"] = "donor-secret" }).Build();
            using var provider = new ServiceCollection().AddCfrSyncSetup(configuration).BuildServiceProvider();

            var setting = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<EDCfrSyncSetting>>().Value;

            Assert.Equal("https://cfr.example.org", setting.BaseUrl);
            Assert.Equal(("event-client", "donor-client"), (setting.Event.ClientId, setting.Donor.ClientId));
            Assert.True(setting.IsConfigured);
        }

        [Fact]
        public void AddCfrSyncSetup_NullArguments_ThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => EDCommonExtension.AddCfrSyncSetup(null!, new ConfigurationBuilder().Build()));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddCfrSyncSetup(null!));
        }
    }
}
