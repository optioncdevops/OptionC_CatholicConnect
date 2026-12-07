namespace CatholicConnect.ParishAcutis.API.Tests
{
    /// <summary>
    /// Tests for the two database handlers of the ParishAcutis host: <see cref="ServiceExtension.AddDIServicesSetup"/> registers
    /// IDapperHandler on ConnString (optionccom_parish) and IEdDapperHandler on EdConnString (optionccom_ed), and each handler opens only
    /// its own connection string, never the other one.
    /// </summary>
    public sealed class ServiceExtensionTests
    {
        private const string SomeConnection = "Server=unused;Database=unused;";

        /// <summary>
        /// Builds a configuration that holds only the given connection strings.
        /// </summary>
        private static IConfiguration BuildConfiguration(Dictionary<string, string?> connections)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(connections.ToDictionary(pair => "ConnectionStrings:" + pair.Key, pair => pair.Value)).Build();
        }

        [Fact]
        public void AddDIServicesSetup_RegistersBothHandlersScoped()
        {
            var services = new ServiceCollection();

            services.AddDIServicesSetup(BuildConfiguration([]));

            var main = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IDapperHandler));
            var ed = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IEdDapperHandler));
            Assert.Equal(typeof(DapperHandler), main.ImplementationType);
            Assert.Equal(typeof(EdDapperHandler), ed.ImplementationType);
            Assert.Equal(ServiceLifetime.Scoped, main.Lifetime);
            Assert.Equal(ServiceLifetime.Scoped, ed.Lifetime);
        }

        [Fact]
        public void AddDIServicesSetup_EventDonorCfrSync_RunsOnTheEdDatabaseWithItsOwnSection()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:" + Constant.DBConnectionName.EdConnString] = SomeConnection,
                ["EventDonorCfrSync:BaseUrl"] = "https://cfr.example.test",
                ["EventDonorCfrSync:Event:ClientId"] = "event-client",
                ["EventDonorCfrSync:Donor:ClientId"] = "donor-client",
                ["CfrSync:BaseUrl"] = "https://other.example.test"
            }).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddScoped<UserContextData>();
            services.AddDIServicesSetup(configuration);
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            Assert.IsType<CatholicConnect.EDCommon.Application.Services.CfrSync.CfrSyncService>(scope.ServiceProvider.GetRequiredService<EdICfrSyncService>());
            Assert.IsType<CatholicConnect.EDCommon.Infrastructure.Repositories.CfrSync.CfrSyncRepository>(scope.ServiceProvider.GetRequiredService<EdICfrSyncRepository>());
            var setting = provider.GetRequiredService<IOptions<EdCfrSyncSetting>>().Value;
            Assert.Equal("https://cfr.example.test", setting.BaseUrl.TrimEnd('/'));
            Assert.Equal(("event-client", "donor-client"), (setting.Event.ClientId, setting.Donor.ClientId));
        }

        [Fact]
        public void AddDIServicesSetup_RegistersTheSharedFileHandlerUnderItsKey()
        {
            var services = new ServiceCollection();

            services.AddDIServicesSetup(BuildConfiguration([]));

            var shared = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IFileHandlerService) && descriptor.IsKeyedService);
            Assert.Equal(FilePortalFolder.DPCommonFileHandlerKey, shared.ServiceKey);
            Assert.Equal(ServiceLifetime.Scoped, shared.Lifetime);
        }

        [Fact]
        public void AddDIServicesSetup_DioceseAndParishServices_ResolveWithTheSharedFileHandler()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:" + Constant.DBConnectionName.ConnString] = SomeConnection,
                ["ConnectionStrings:" + Constant.DBConnectionName.EdConnString] = SomeConnection,
                ["ApplicationFilePath:Doc_BasePath"] = "D:\\CatholicConnectData\\"
            }).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddScoped<UserContextData>();
            services.AddDIServicesSetup(configuration);
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IDioceseService>());
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IParishService>());
            Assert.IsType<FileHandlerService>(scope.ServiceProvider.GetRequiredKeyedService<IFileHandlerService>(FilePortalFolder.DPCommonFileHandlerKey));
            var setting = provider.GetRequiredService<IOptions<ApplicationFilePathSetting>>().Value;
            Assert.Equal("D:\\CatholicConnectData\\", setting.DocBasePath);
            Assert.Equal(FilePortalFolder.ParishAcutis, setting.PortalFolder);
        }

        [Fact]
        public async Task EdDapperHandler_NoEdConnString_ThrowsNamingEdConnString()
        {
            var handler = new EdDapperHandler(BuildConfiguration(new() { [Constant.DBConnectionName.ConnString] = SomeConnection }));

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.ExecuteAsync("unused", null, CommandType.Text));

            Assert.Equal("ConnectionStrings:EdConnString is not configured.", error.Message);
        }

        [Fact]
        public async Task DapperHandler_NoConnString_ThrowsNamingConnString()
        {
            var handler = new DapperHandler(BuildConfiguration(new() { [Constant.DBConnectionName.EdConnString] = SomeConnection }));

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.ExecuteAsync("unused", null, CommandType.Text));

            Assert.Equal("ConnectionStrings:ConnString is not configured.", error.Message);
        }
    }
}
