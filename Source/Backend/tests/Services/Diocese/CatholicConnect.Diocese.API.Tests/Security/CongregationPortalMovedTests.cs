namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Religious Congregations RC10: the Congregation portal moved to its own service (CatholicConnect.Congregation), so the Diocese API serves staff only: no portal controller,
    /// no second JWT bearer scheme, and its default scheme validates the shared staff audience.
    /// </summary>
    public class CongregationPortalMovedTests
    {
        [Fact]
        public void DioceseApi_HasNoCongregationPortalController()
        {
            var controllers = typeof(CongregationReportController).Assembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type)).Select(type => type.Name).ToList();

            Assert.NotEmpty(controllers);
            Assert.DoesNotContain(controllers, name => name.StartsWith("Portal", StringComparison.Ordinal) || name == "CongregationAuthenticationController");
        }

        [Fact]
        public async Task DioceseApi_RegistersOnlyTheDefaultScheme()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWTSetting:SecurityKey"] = "unit-test-signing-key-of-at-least-32-characters",
                ["JWTSetting:Issuer"] = "CatholicConnect",
                ["JWTSetting:Audience"] = "CatholicConnect.Clients"
            }).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAuthenticationSetup(configuration);
            var schemes = await services.BuildServiceProvider().GetRequiredService<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>().GetAllSchemesAsync();

            Assert.Equal([JwtBearerDefaults.AuthenticationScheme], schemes.Select(scheme => scheme.Name));
        }
    }
}
