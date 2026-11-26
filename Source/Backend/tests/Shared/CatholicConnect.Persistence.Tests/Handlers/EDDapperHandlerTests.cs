namespace CatholicConnect.Persistence.Tests.Handlers
{
    /// <summary>
    /// Tests for <see cref="EDDapperHandler"/> that need no database: it reads ConnectionStrings:EDConnString (not ConnString), names it when it is
    /// missing, and can stand wherever an IDapperHandler is expected.
    /// </summary>
    public sealed class EDDapperHandlerTests
    {
        private static IConfiguration Configuration(string name)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:" + name] = "Server=unused" }).Build();
        }

        [Fact]
        public async Task QueryAsync_EDConnStringMissing_ThrowsNamingEDConnString()
        {
            var handler = new EDDapperHandler(Configuration("ConnString"));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.QueryAsync<int>("SELECT 1"));

            Assert.Contains("EDConnString", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Type_AsIEDDapperHandler_IsAlsoAnIDapperHandler()
        {
            IEDDapperHandler handler = new EDDapperHandler(Configuration("EDConnString"));

            Assert.IsAssignableFrom<IDapperHandler>(handler);
        }
    }
}
