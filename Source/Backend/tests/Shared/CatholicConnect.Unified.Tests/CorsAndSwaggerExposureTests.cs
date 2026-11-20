using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Hosting;

namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="CorsExtension"/> (security review L4: with no origin configured any origin is allowed only in Development, a configured list or "*" is honoured everywhere)
    /// and <see cref="SwaggerExposure"/> (the documentation pages are served only in Development and Staging).
    /// </summary>
    public class CorsAndSwaggerExposureTests
    {
        private sealed class FakeEnvironment(string name): IHostEnvironment
        {
            public string EnvironmentName { get; set; } = name;

            public string ApplicationName { get; set; } = "Tests";

            public string ContentRootPath { get; set; } = string.Empty;

            public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
        }

        private static async Task<CorsPolicy> PolicyAsync(string environment, string? origins)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(origins is null ? [] : new Dictionary<string, string?> { ["Cors:AllowOrigin"] = origins }).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddCorsSetup(configuration, new FakeEnvironment(environment));
            var provider = services.BuildServiceProvider().GetRequiredService<ICorsPolicyProvider>();
            return (await provider.GetPolicyAsync(new DefaultHttpContext(), Constant.CorsPolicy.AllowSpecificOrigins))!;
        }

        [Theory]
        [InlineData("Development", true)]
        [InlineData("Staging", true)]
        [InlineData("Pilot", false)]
        [InlineData("Live", false)]
        [InlineData("Production", false)]
        public void SwaggerExposure_IsEnabledOnlyInDevelopmentAndStaging(string environment, bool expected)
        {
            Assert.Equal(expected, SwaggerExposure.IsEnabled(new FakeEnvironment(environment)));
        }

        [Fact]
        public void SwaggerExposure_NullEnvironment_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SwaggerExposure.IsEnabled(null!));
        }

        [Fact]
        public async Task Cors_NoOriginInDevelopment_AllowsAnyOrigin()
        {
            var policy = await PolicyAsync("Development", null);

            Assert.True(policy.AllowAnyOrigin);
        }

        [Theory]
        [InlineData("Live")]
        [InlineData("Pilot")]
        [InlineData("Staging")]
        public async Task Cors_NoOriginOutsideDevelopment_AllowsNoOrigin(string environment)
        {
            var policy = await PolicyAsync(environment, null);

            Assert.False(policy.AllowAnyOrigin);
            Assert.Empty(policy.Origins);
        }

        [Fact]
        public async Task Cors_ConfiguredOrigins_AreTheOnlyOnesAllowedWithCredentials()
        {
            var policy = await PolicyAsync("Live", "https://events.example.org, https://app.example.org");

            Assert.False(policy.AllowAnyOrigin);
            Assert.Equal(["https://events.example.org", "https://app.example.org"], policy.Origins);
            Assert.True(policy.SupportsCredentials);
        }

        [Fact]
        public async Task Cors_ExplicitStar_AllowsAnyOriginInEveryEnvironment()
        {
            var policy = await PolicyAsync("Live", "*");

            Assert.True(policy.AllowAnyOrigin);
            Assert.False(policy.SupportsCredentials);
        }

        [Fact]
        public void Cors_NullArguments_Throw()
        {
            var configuration = new ConfigurationBuilder().Build();
            var environment = new FakeEnvironment("Live");

            Assert.Throws<ArgumentNullException>(() => CorsExtension.AddCorsSetup(null!, configuration, environment));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddCorsSetup(null!, environment));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddCorsSetup(configuration, null!));
        }
    }
}
