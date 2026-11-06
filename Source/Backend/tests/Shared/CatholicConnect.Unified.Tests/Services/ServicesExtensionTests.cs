namespace CatholicConnect.Unified.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="ServicesExtension"/>: the registrations of the file service and the remote token cache.
    /// </summary>
    public class ServicesExtensionTests
    {
        [Fact]
        public void AddFileHandlerSetup_Services_RegistersTheFileServiceAsScoped()
        {
            var services = new ServiceCollection();
            var configuration = CreateConfiguration(string.Empty);

            _ = services.AddFileHandlerSetup(configuration);

            var descriptor = Assert.Single(services, candidate => candidate.ServiceType == typeof(IFileHandlerService));
            Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
            Assert.Equal(typeof(FileHandlerService), descriptor.ImplementationType);
        }

        [Fact]
        public void AddFileHandlerSetup_Configuration_BindsDocBasePathFromTheSection()
        {
            var services = new ServiceCollection();
            var configuration = CreateConfiguration("D:\\CatholicConnectData\\Grant\\");
            _ = services.AddFileHandlerSetup(configuration);
            using var provider = services.BuildServiceProvider();

            var setting = provider.GetRequiredService<IOptions<ApplicationFilePathSetting>>().Value;

            Assert.Equal("D:\\CatholicConnectData\\Grant\\", setting.DocBasePath);
        }

        [Fact]
        public void AddFileHandlerSetup_SectionMissing_LeavesDocBasePathEmpty()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();
            _ = services.AddFileHandlerSetup(configuration);
            using var provider = services.BuildServiceProvider();

            Assert.Equal(string.Empty, provider.GetRequiredService<IOptions<ApplicationFilePathSetting>>().Value.DocBasePath);
        }

        [Fact]
        public void AddFileHandlerSetup_Provider_ResolvesAFileServiceThatUsesTheConfiguredRoot()
        {
            var services = new ServiceCollection();
            var configuration = CreateConfiguration(string.Empty);
            _ = services.AddFileHandlerSetup(configuration);
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IFileHandlerService>();

            Assert.IsType<FileHandlerService>(service);
            Assert.Throws<InvalidOperationException>(() => service.DeleteFile("a.txt"));
        }

        [Fact]
        public void AddFileHandlerSetup_Call_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();
            var configuration = CreateConfiguration(string.Empty);

            Assert.Same(services, services.AddFileHandlerSetup(configuration));
        }

        [Fact]
        public void AddFileHandlerSetup_NullArguments_ThrowArgumentNullException()
        {
            var configuration = CreateConfiguration(string.Empty);

            Assert.Throws<ArgumentNullException>(() => ServicesExtension.AddFileHandlerSetup(null!, configuration));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddFileHandlerSetup(null!));
        }

        [Fact]
        public void AddHttpBearerTokenCacheSetup_Services_RegistersTheCacheAsSingleton()
        {
            var services = new ServiceCollection();

            _ = services.AddHttpBearerTokenCacheSetup();

            var descriptor = Assert.Single(services, candidate => candidate.ServiceType == typeof(IHttpBearerTokenCache));
            Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
            Assert.Equal(typeof(HttpBearerTokenCache), descriptor.ImplementationType);
        }

        [Fact]
        public void AddHttpBearerTokenCacheSetup_Provider_ResolvesTheSameInstanceEveryTime()
        {
            var services = new ServiceCollection();
            _ = services.AddLogging();
            _ = services.AddHttpBearerTokenCacheSetup();
            using var provider = services.BuildServiceProvider();

            Assert.Same(provider.GetRequiredService<IHttpBearerTokenCache>(), provider.GetRequiredService<IHttpBearerTokenCache>());
        }

        [Fact]
        public void AddHttpBearerTokenCacheSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ServicesExtension.AddHttpBearerTokenCacheSetup(null!));
        }

        private static IConfigurationRoot CreateConfiguration(string docBasePath)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = docBasePath })
                .Build();
        }
    }
}
