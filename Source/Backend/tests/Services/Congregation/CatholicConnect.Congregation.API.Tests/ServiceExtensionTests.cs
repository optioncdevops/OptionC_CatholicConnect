namespace CatholicConnect.Congregation.API.Tests
{
    /// <summary>
    /// Tests for <see cref="ServiceExtension.AddDIServicesSetup"/>: the Congregation host registers only the shared-library (DPCommon) services its own controllers use, so every
    /// CatholicConnect service a controller takes in its constructor must be registered here (a missing one fails only at run time, when the controller is activated).
    /// </summary>
    public sealed class ServiceExtensionTests
    {
        /// <summary>
        /// Every interface from a CatholicConnect namespace that a controller of the Congregation API takes in its constructor is registered by AddDIServicesSetup.
        /// </summary>
        [Fact]
        public void AddDIServicesSetup_EveryControllerDependency_IsRegistered()
        {
            var services = new ServiceCollection();
            services.AddDIServicesSetup(new ConfigurationBuilder().Build());
            var registered = services.Select(descriptor => descriptor.ServiceType).ToHashSet();

            var missing = typeof(ServiceExtension).Assembly.GetTypes()
                .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
                .SelectMany(type => type.GetConstructors().SelectMany(constructor => constructor.GetParameters()).Select(parameter => (Controller: type.Name, Dependency: parameter.ParameterType)))
                .Where(pair => pair.Dependency.IsInterface && (pair.Dependency.Namespace ?? string.Empty).StartsWith("CatholicConnect.", StringComparison.Ordinal) && !registered.Contains(pair.Dependency))
                .Select(pair => pair.Controller + " -> " + pair.Dependency.Name)
                .ToList();

            Assert.Empty(missing);
        }
    }
}
