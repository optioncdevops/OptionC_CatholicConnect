namespace CatholicConnect.Unified.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="ServicesExtension"/>: the registrations of the file service, the keyed Diocese/Parish portal file service ({Doc_BasePath}\DPCommon) and the remote token cache.
    /// </summary>
    public class ServicesExtensionTests
    {
        [Fact]
        public void AddFileHandlerSetup_Services_RegistersTheFileServiceAsScoped()
        {
            var services = new ServiceCollection();
            var configuration = CreateConfiguration(string.Empty);

            _ = services.AddFileHandlerSetup(configuration, FilePortalFolder.Event);

            var descriptor = Assert.Single(services, candidate => candidate.ServiceType == typeof(IFileHandlerService));
            Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
            Assert.Equal(typeof(FileHandlerService), descriptor.ImplementationType);
        }

        [Fact]
        public void AddFileHandlerSetup_Configuration_BindsTheCommonFolderAndSetsThePortalFolderInCode()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = "D:\\CatholicConnectData\\", ["ApplicationFilePath:PortalFolder"] = "Other" })
                .Build();
            _ = services.AddFileHandlerSetup(configuration, FilePortalFolder.Donor);
            using var provider = services.BuildServiceProvider();

            var setting = provider.GetRequiredService<IOptions<ApplicationFilePathSetting>>().Value;

            Assert.Equal("D:\\CatholicConnectData\\", setting.DocBasePath);
            Assert.Equal(FilePortalFolder.Donor, setting.PortalFolder);
        }

        [Fact]
        public void AddFileHandlerSetup_SectionMissing_LeavesDocBasePathEmpty()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();
            _ = services.AddFileHandlerSetup(configuration, FilePortalFolder.Event);
            using var provider = services.BuildServiceProvider();

            Assert.Equal(string.Empty, provider.GetRequiredService<IOptions<ApplicationFilePathSetting>>().Value.DocBasePath);
        }

        [Fact]
        public void AddFileHandlerSetup_Provider_ResolvesAFileServiceThatThrowsWithoutTheCommonFolder()
        {
            var services = new ServiceCollection();
            var configuration = CreateConfiguration(string.Empty);
            _ = services.AddFileHandlerSetup(configuration, FilePortalFolder.Event);
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IFileHandlerService>();

            Assert.IsType<FileHandlerService>(service);
            Assert.Throws<InvalidOperationException>(() => service.DeleteFile("a.txt"));
        }

        [Fact]
        public async Task AddFileHandlerSetup_FileService_SavesUnderThePortalFolderOfTheCommonFolder()
        {
            string common = Path.Combine(Path.GetTempPath(), "cc-portal-files-" + Guid.NewGuid().ToString("N"));
            _ = Directory.CreateDirectory(common);
            try
            {
                var services = new ServiceCollection();
                _ = services.AddFileHandlerSetup(CreateConfiguration(common), FilePortalFolder.ParishAcutis);
                using var provider = services.BuildServiceProvider();
                using var scope = provider.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IFileHandlerService>();
                byte[] content = [1, 2, 3];
                using var stream = new MemoryStream(content);

                _ = await service.SaveFileAsAsync(new FormFile(stream, 0, content.Length, "file", "a.png"), "Users/Photos", "a.png");

                Assert.True(File.Exists(Path.Combine(common, FilePortalFolder.ParishAcutis, "Users", "Photos", "a.png")));
                Assert.False(File.Exists(Path.Combine(common, "Users", "Photos", "a.png")));
            }
            finally
            {
                Directory.Delete(common, true);
            }
        }

        [Fact]
        public void AddFileHandlerSetup_Call_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();
            var configuration = CreateConfiguration(string.Empty);

            Assert.Same(services, services.AddFileHandlerSetup(configuration, FilePortalFolder.Event));
        }

        [Fact]
        public void AddFileHandlerSetup_NullOrBlankArguments_Throw()
        {
            var configuration = CreateConfiguration(string.Empty);

            Assert.Throws<ArgumentNullException>(() => ServicesExtension.AddFileHandlerSetup(null!, configuration, FilePortalFolder.Event));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddFileHandlerSetup(null!, FilePortalFolder.Event));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddFileHandlerSetup(configuration, null!));
            Assert.Throws<ArgumentException>(() => new ServiceCollection().AddFileHandlerSetup(configuration, " "));
        }

        [Fact]
        public void FilePortalFolder_Names_MatchTheFoldersOfTheServices()
        {
            Assert.Equal("ParishAcutis", FilePortalFolder.ParishAcutis);
            Assert.Equal("EventAcutis", FilePortalFolder.EventAcutis);
            Assert.Equal("DPCommon", FilePortalFolder.DPCommon);
            Assert.Equal("Event", FilePortalFolder.Event);
            Assert.Equal("Donor", FilePortalFolder.Donor);
            Assert.Equal("Congregation", FilePortalFolder.Congregation);
            Assert.Equal("DPCommonFiles", FilePortalFolder.DPCommonFileHandlerKey);
        }

        [Fact]
        public void AddDPCommonFileHandlerSetup_Services_RegistersOnlyAKeyedScopedFileService()
        {
            var services = new ServiceCollection();

            _ = services.AddDPCommonFileHandlerSetup();

            var descriptor = Assert.Single(services, candidate => candidate.ServiceType == typeof(IFileHandlerService));
            Assert.True(descriptor.IsKeyedService);
            Assert.Equal(FilePortalFolder.DPCommonFileHandlerKey, descriptor.ServiceKey);
            Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        }

        [Fact]
        public void AddDPCommonFileHandlerSetup_CommonFolderMissing_TheKeyedFileServiceThrowsOnFirstUse()
        {
            var services = new ServiceCollection();
            _ = services.AddFileHandlerSetup(new ConfigurationBuilder().Build(), FilePortalFolder.ParishAcutis);
            _ = services.AddDPCommonFileHandlerSetup();
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var service = scope.ServiceProvider.GetRequiredKeyedService<IFileHandlerService>(FilePortalFolder.DPCommonFileHandlerKey);

            Assert.IsType<FileHandlerService>(service);
            Assert.Throws<InvalidOperationException>(() => service.DeleteFile("a.txt"));
        }

        [Fact]
        public async Task AddDPCommonFileHandlerSetup_KeyedFileService_SavesAndReadsUnderTheDPCommonFolderWhileTheOwnPortalIsUnaffected()
        {
            string common = Path.Combine(Path.GetTempPath(), "cc-shared-files-" + Guid.NewGuid().ToString("N"));
            _ = Directory.CreateDirectory(common);
            try
            {
                var services = new ServiceCollection();
                _ = services.AddFileHandlerSetup(CreateConfiguration(common), FilePortalFolder.ParishAcutis);
                _ = services.AddDPCommonFileHandlerSetup();
                using var provider = services.BuildServiceProvider();
                using var scope = provider.CreateScope();
                var shared = scope.ServiceProvider.GetRequiredKeyedService<IFileHandlerService>(FilePortalFolder.DPCommonFileHandlerKey);
                var own = scope.ServiceProvider.GetRequiredService<IFileHandlerService>();
                byte[] content = [0x89, 0x50, 0x4E, 0x47];
                using var stream = new MemoryStream(content);

                string name = await shared.SaveFileAsAsync(new FormFile(stream, 0, content.Length, "image", "logo.png"), "Parishes/Logos", "logo.png");

                Assert.Equal("logo.png", name);
                Assert.True(File.Exists(Path.Combine(common, FilePortalFolder.DPCommon, "Parishes", "Logos", "logo.png")));
                Assert.False(File.Exists(Path.Combine(common, FilePortalFolder.ParishAcutis, "Parishes", "Logos", "logo.png")));
                Assert.Equal(content, await shared.GetFileAsync("Parishes/Logos", "logo.png"));
                Assert.Null(await own.GetFileAsync("Parishes/Logos", "logo.png"));
                Assert.NotSame(shared, own);
            }
            finally
            {
                Directory.Delete(common, true);
            }
        }

        [Fact]
        public void AddDPCommonFileHandlerSetup_Call_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();

            Assert.Same(services, services.AddDPCommonFileHandlerSetup());
        }

        [Fact]
        public void AddDPCommonFileHandlerSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ServicesExtension.AddDPCommonFileHandlerSetup(null!));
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

        /// <summary>Builds a configuration that holds only the common document folder.</summary>
        /// <param name="docBasePath">The ApplicationFilePath:Doc_BasePath value.</param>
        /// <returns>The configuration.</returns>
        private static IConfigurationRoot CreateConfiguration(string docBasePath)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = docBasePath })
                .Build();
        }
    }
}
