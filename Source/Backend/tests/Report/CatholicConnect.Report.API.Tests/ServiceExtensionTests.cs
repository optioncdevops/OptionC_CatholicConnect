namespace CatholicConnect.Report.API.Tests
{
    /// <summary>
    /// Tests for <see cref="ServiceExtension.AddReportingSetup"/>: after the setup no report may read a resource from an address, a local file or a share (reporting
    /// and data resources), report scripts are denied, and the designer's Preview is checked by CertificatePreviewCustomizationService; and for
    /// <see cref="ServiceExtension.AddDIServicesSetup"/>: the ApplicationFilePath section (the common document folder) is bound and the shared folder is read through a read-only reader.
    /// </summary>
    public class ServiceExtensionTests
    {
        [Theory]
        [InlineData("http://example.invalid/logo.png")]
        [InlineData("https://10.0.0.1/internal")]
        [InlineData("file:///C:/Windows/win.ini")]
        [InlineData(@"\\server\share\styles.repss")]
        public void AddReportingSetup_Always_DeniesResourcesFromAddressesAndFiles(string address)
        {
            Setup();

            Assert.False(DevExpress.Security.Resources.AccessSettings.ReportingSpecificResources.CheckUriAccess(new Uri(address)));
            Assert.False(DevExpress.Security.Resources.AccessSettings.DataResources.CheckUriAccess(new Uri(address)));
        }

        [Fact]
        public void AddReportingSetup_Always_DeniesReportScripts()
        {
            Setup();

            Assert.Equal(DevExpress.XtraReports.Security.ExecutionMode.Deny, DevExpress.XtraReports.Security.ScriptPermissionManager.GlobalInstance.ScriptExecutionMode);
        }

        [Fact]
        public void AddReportingSetup_Always_ChecksTheDesignerPreview()
        {
            var services = Setup();

            var registration = services.Last(service => service.ServiceType == typeof(PreviewReportCustomizationService));
            Assert.Equal(typeof(CertificatePreviewCustomizationService), registration.ImplementationType);
        }

        [Fact]
        public void AddDIServicesSetup_Always_BindsTheSharedFolderAndRegistersTheReadOnlyReader()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = @"D:\Shared\" }).Build();
            var services = new ServiceCollection();

            services.AddDIServicesSetup(configuration);

            using var provider = services.BuildServiceProvider();
            Assert.Equal(@"D:\Shared\", provider.GetRequiredService<IOptions<ApplicationFilePathSetting>>().Value.DocBasePath);
            Assert.Equal(typeof(SharedFileReader), services.Single(service => service.ServiceType == typeof(ISharedFileReader)).ImplementationType);
            Assert.Equal(typeof(CertificateImageService), services.Single(service => service.ServiceType == typeof(ICertificateImageService)).ImplementationType);
            Assert.Equal([nameof(ISharedFileReader.GetFileAsync)], typeof(ISharedFileReader).GetMethods().Select(method => method.Name));
        }

        /// <summary>Runs the reporting setup of the Development environment on a new service collection.</summary>
        /// <returns>The service collection.</returns>
        private static ServiceCollection Setup()
        {
            var services = new ServiceCollection();
            services.AddReportingSetup(new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = "Development" });
            return services;
        }
    }
}
