namespace CatholicConnect.Persistence.Tests.Handlers
{
    /// <summary>
    /// Tests for <see cref="DapperHandler"/> that need no database: it reads ConnectionStrings:ConnString and names it when it is missing. Queries against
    /// SQL Server are not run here.
    /// </summary>
    public sealed class DapperHandlerTests
    {
        [Fact]
        public async Task QueryAsync_ConnStringMissing_ThrowsNamingConnString()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:EDConnString"] = "Server=unused" }).Build();
            var handler = new DapperHandler(configuration);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.QueryAsync<int>("SELECT 1"));

            Assert.Contains("ConnString", exception.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("EDConnString", exception.Message, StringComparison.Ordinal);
        }
    }
}
