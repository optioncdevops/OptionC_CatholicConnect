namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Builds in-memory configurations for the gateway tests.
    /// </summary>
    public static class GatewayTestConfig
    {
        /// <summary>
        /// Builds a configuration from flat key/value pairs such as <c>Gateway:Services:grant:UpstreamOrigin</c>.
        /// </summary>
        /// <param name="values">The configuration keys and their values.</param>
        /// <returns>The configuration holding exactly those values.</returns>
        public static IConfiguration Build(IDictionary<string, string?> values)
        {
            ArgumentNullException.ThrowIfNull(values);

            return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        }

        /// <summary>
        /// Builds a configuration with one enabled <c>Gateway:Services</c> entry per name, each pointing at its own origin.
        /// </summary>
        /// <param name="origins">Service key and upstream origin pairs.</param>
        /// <returns>The configuration holding those services.</returns>
        public static IConfiguration ForServices(params (string Name, string Origin)[] origins)
        {
            ArgumentNullException.ThrowIfNull(origins);

            var values = new Dictionary<string, string?>();
            foreach ((string name, string origin) in origins)
            {
                values[$"Gateway:Services:{name}:UpstreamOrigin"] = origin;
            }

            return Build(values);
        }
    }
}
