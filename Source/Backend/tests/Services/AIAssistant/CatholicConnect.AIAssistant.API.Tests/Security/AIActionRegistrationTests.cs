namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// Tests for the host side of the AI actions: the services are registered scoped, the portal API HTTP client is its own (never the provider client), the addresses are deployment values (set in Development, empty
    /// in Pilot, Staging and Live), the actions are off by default, and the token provider reads only a bearer token of the current request.
    /// </summary>
    public class AIActionRegistrationTests
    {
        private static ServiceCollection Services(Dictionary<string, string?>? extra = null)
        {
            var values = new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = Path.GetTempPath() };
            foreach (var item in extra ?? [])
            {
                values[item.Key] = item.Value;
            }

            var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
            var services = new ServiceCollection();
            services.AddLogging().AddDIServicesSetup(configuration);
            return services;
        }

        /// <summary>The action types are registered once each, scoped, with their implementations.</summary>
        [Fact]
        public void ActionServices_AreRegisteredScopedWithTheirImplementations()
        {
            var services = Services();

            Assert.All(
                new (Type Service, Type Implementation)[]
                {
                    (typeof(IAIActionRepository), typeof(AIActionRepository)),
                    (typeof(IAIActionService), typeof(AIActionService)),
                    (typeof(IAIActionResolver), typeof(AIActionResolver)),
                    (typeof(IAIPortalApiClient), typeof(AIPortalApiClient)),
                    (typeof(IAIUserTokenProvider), typeof(AIUserTokenProvider))
                },
                pair =>
                {
                    var descriptor = Assert.Single(services, item => item.ServiceType == pair.Service);
                    Assert.Equal(pair.Implementation, descriptor.ImplementationType);
                    Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
                });
        }

        /// <summary>The chat service and the answer loop take the new dependencies, so the container can build them.</summary>
        [Fact]
        public void ChatAndAnswerServices_TakeTheActionDependencies()
        {
            Assert.Contains(typeof(IAIActionService), typeof(AIChatService).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType));
            Assert.Contains(typeof(IAIActionResolver), typeof(AIDataAnswerService).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType));
            Assert.Contains(typeof(TimeProvider), typeof(AIDataAnswerService).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType));
            Assert.Contains(typeof(IAIActionService), typeof(AIChatController).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType));
        }

        /// <summary>The portal API client has its own HTTP client name, which is not the provider client's, and its HttpClient has no timeout of its own (the service applies AIChat:ActionTimeoutSeconds).</summary>
        [Fact]
        public void PortalApiHttpClient_IsItsOwnNamedClient()
        {
            Assert.NotEqual(AIChatSetting.HttpClientName, AIPortalApiSetting.HttpClientName);
            using var provider = Services().BuildServiceProvider();
            using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(AIPortalApiSetting.HttpClientName);

            Assert.Equal(Timeout.InfiniteTimeSpan, client.Timeout);
            Assert.Contains("CatholicConnect-AIAssistant", client.DefaultRequestHeaders.UserAgent.ToString());
        }

        /// <summary>The portal API client follows no redirect and keeps no cookie (checked on the handler the registration builds).</summary>
        [Fact]
        public void PortalApiHttpClient_FollowsNoRedirect()
        {
            using var provider = Services().BuildServiceProvider();
            var factory = provider.GetRequiredService<IHttpMessageHandlerFactory>();
            using var handler = factory.CreateHandler(AIPortalApiSetting.HttpClientName);
            object? inner = handler;
            while (inner is DelegatingHandler delegating)
            {
                inner = delegating.InnerHandler;
            }

            var primary = Assert.IsType<SocketsHttpHandler>(inner);
            Assert.False(primary.AllowAutoRedirect);
            Assert.False(primary.UseCookies);
        }

        /// <summary>The addresses are configuration values bound to the settings class.</summary>
        [Fact]
        public void PortalApiSetting_IsBoundFromTheAIPortalApiSection()
        {
            using var provider = Services(new Dictionary<string, string?> { ["AIPortalApi:DioceseBaseUrl"] = "https://diocese.example", ["AIPortalApi:ParishBaseUrl"] = "https://parish.example/" }).BuildServiceProvider();

            var setting = provider.GetRequiredService<IOptions<AIPortalApiSetting>>().Value;

            Assert.Equal("https://diocese.example/", setting.GetBaseUri(AIChatLimits.DiocesePortal)!.ToString());
            Assert.Equal("https://parish.example/", setting.GetBaseUri(AIChatLimits.ParishPortal)!.ToString());
        }

        /// <summary>
        /// Development points at the gateway on this machine (routes /diocese and /parish) and Pilot at the Pilot gateway host; Staging and Live leave the addresses empty (the deployment provides them) and no committed file holds anything else of the section.
        /// </summary>
        /// <param name="environment">The environment of the settings file.</param>
        /// <param name="dioceseUrl">The expected Diocese address.</param>
        /// <param name="parishUrl">The expected Parish address.</param>
        [Theory]
        [InlineData("Development", "https://localhost:5080/diocese", "https://localhost:5080/parish")]
        [InlineData("Pilot", "https://chms-diocese.newoptionc.com/diocese", "https://chms-diocese.newoptionc.com/parish")]
        [InlineData("Staging", "", "")]
        [InlineData("Live", "", "")]
        public void AppSettingsFiles_CarryTheExpectedPortalAddresses(string environment, string dioceseUrl, string parishUrl)
        {
            string backend = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", ".."));
            string path = Path.Combine(backend, "src", "Services", "AIAssistant", "CatholicConnect.AIAssistant.API", $"appsettings.{environment}.json");
            var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();

            var section = configuration.GetSection(AIPortalApiSetting.SectionName);
            Assert.Equal(dioceseUrl, section[nameof(AIPortalApiSetting.DioceseBaseUrl)]);
            Assert.Equal(parishUrl, section[nameof(AIPortalApiSetting.ParishBaseUrl)]);
            Assert.Equal(2, section.GetChildren().Count());
            Assert.DoesNotContain(configuration.GetSection(AIChatSetting.SectionName).GetChildren(), item => item.Key.StartsWith("Action", StringComparison.Ordinal));
        }

        /// <summary>The actions are off by default, with the default approval time and portal timeout.</summary>
        [Fact]
        public void ChatSetting_ActionsAreOffByDefault()
        {
            var setting = new AIChatSetting();

            Assert.False(setting.ActionsEnabled);
            Assert.Equal(15, setting.ActionApprovalMinutes);
            Assert.Equal(20, setting.ActionTimeoutSeconds);
        }

        /// <summary>A bearer token is read from the Authorization header of the current request, with the scheme in any case.</summary>
        /// <param name="header">The header value.</param>
        /// <param name="expected">The token, or null.</param>
        [Theory]
        [InlineData("Bearer abc.def.ghi", "abc.def.ghi")]
        [InlineData("bearer abc.def.ghi", "abc.def.ghi")]
        [InlineData("Basic abc", null)]
        [InlineData("Bearer", null)]
        [InlineData("Bearer a b", null)]
        [InlineData("", null)]
        public void TokenProvider_ReadsOnlyABearerToken(string header, string? expected)
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Authorization = header;

            Assert.Equal(expected, new AIUserTokenProvider(new HttpContextAccessor { HttpContext = context }).GetBearerToken());
        }

        /// <summary>With no HTTP request there is no token.</summary>
        [Fact]
        public void TokenProvider_NoRequest_GivesNull()
        {
            Assert.Null(new AIUserTokenProvider(new HttpContextAccessor()).GetBearerToken());
        }
    }
}
