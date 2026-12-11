namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// Tests for the registrations of the data answers in the host: the repository, the tool service and the answer loop are scoped (they read the signed-in user's token), registered once, and resolved to the right
    /// classes, and the chat service is registered after them.
    /// </summary>
    public class AIDataToolRegistrationTests
    {
        private static ServiceCollection Services()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = Path.GetTempPath() }).Build();
            var services = new ServiceCollection();
            services.AddLogging().AddDIServicesSetup(configuration);
            return services;
        }

        /// <summary>The three data answer types are registered once each, scoped, with their implementations.</summary>
        [Fact]
        public void DataAnswerServices_AreRegisteredScopedWithTheirImplementations()
        {
            var services = Services();

            Assert.All(
                new (Type Service, Type Implementation)[]
                {
                    (typeof(IAIDataToolRepository), typeof(AIDataToolRepository)),
                    (typeof(IAIDataToolService), typeof(AIDataToolService)),
                    (typeof(IAIDataAnswerService), typeof(AIDataAnswerService))
                },
                pair =>
                {
                    var descriptor = Assert.Single(services, item => item.ServiceType == pair.Service);
                    Assert.Equal(pair.Implementation, descriptor.ImplementationType);
                    Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
                });
        }

        /// <summary>The chat service is still registered once, scoped.</summary>
        [Fact]
        public void ChatService_IsStillRegisteredOnce()
        {
            var descriptor = Assert.Single(Services(), item => item.ServiceType == typeof(IAIChatService));

            Assert.Equal(typeof(AIChatService), descriptor.ImplementationType);
            Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        }

        /// <summary>The chat service constructor takes the two data answer services, so the container can build it.</summary>
        [Fact]
        public void ChatService_TakesTheDataAnswerServices()
        {
            var parameters = typeof(AIChatService).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType).ToList();

            Assert.Contains(typeof(IAIDataToolService), parameters);
            Assert.Contains(typeof(IAIDataAnswerService), parameters);
        }
    }
}
