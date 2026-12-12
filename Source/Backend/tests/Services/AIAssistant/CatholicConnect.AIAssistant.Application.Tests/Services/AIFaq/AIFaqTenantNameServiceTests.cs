namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for <see cref="AIFaqTenantNameService"/>, the in-memory list of organization names: one database read per cache period however many messages follow (also under concurrency), the check on the
    /// normalized names, a failed load that throws (the caller fails closed) and is not cached, and the setting of the period.
    /// </summary>
    public class AIFaqTenantNameServiceTests: IDisposable
    {
        private readonly FakeAIChatRepository _repository = new() { AllTenantNames = ["St. Mary's Parish", "Diocese of Springfield", "Holy Cross"] };
        private readonly MemoryCache _cache = new(new MemoryCacheOptions());

        /// <summary>
        /// Releases the memory cache of the test.
        /// </summary>
        public void Dispose()
        {
            _cache.Dispose();
            GC.SuppressFinalize(this);
        }

        private AIFaqTenantNameService Service(AIChatSetting? setting = null)
        {
            return new AIFaqTenantNameService(_repository, _cache, Options.Create(setting ?? new AIChatSetting()));
        }

        /// <summary>
        /// A text with an organization name is found, a text without one is not, and a blank text is not even looked at (no read of the names).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ContainsTenantNameAsync_FindsTheNormalizedName()
        {
            Assert.False(await Service().ContainsTenantNameAsync("   "));
            Assert.Equal(0, _repository.AllNamesReads);

            Assert.True(await Service().ContainsTenantNameAsync("Ask saint marys parish about it"));
            Assert.True(await Service().ContainsTenantNameAsync("Our diocese of springfield changed it"));
            Assert.False(await Service().ContainsTenantNameAsync("Open the Families page."));
        }

        /// <summary>
        /// The list is read from the database ONCE for many checks (a different service instance per message shares the memory cache), and read again after it expired.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ContainsTenantNameAsync_ReadsTheDatabaseOncePerCachePeriod()
        {
            for (int index = 0; index < 20; index++)
            {
                await Service().ContainsTenantNameAsync("Open the Families page.");
            }

            Assert.Equal(1, _repository.AllNamesReads);

            _cache.Remove(AIFaqTenantNameService.CacheKey);
            await Service().ContainsTenantNameAsync("Open the Families page.");

            Assert.Equal(2, _repository.AllNamesReads);
        }

        /// <summary>
        /// A burst of checks at the same moment (the list just expired) reads the database once: the load is serialized and the others use the result.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ContainsTenantNameAsync_ConcurrentChecks_ReadTheDatabaseOnce()
        {
            bool[] results = await Task.WhenAll(Enumerable.Range(0, 40).Select(index => Task.Run(() => Service().ContainsTenantNameAsync(index % 2 == 0 ? "Ask Holy Cross" : "Open the Families page."))));

            Assert.Equal(1, _repository.AllNamesReads);
            Assert.Equal(20, results.Count(found => found));
        }

        /// <summary>
        /// When the names cannot be loaded the exception reaches the caller (fail closed), nothing is cached, and the next check tries the database again and then works.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ContainsTenantNameAsync_LoadFails_ThrowsAndIsNotCached()
        {
            _repository.AllNamesThrow = true;
            await Assert.ThrowsAsync<InvalidOperationException>(() => Service().ContainsTenantNameAsync("Ask Holy Cross"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => Service().ContainsTenantNameAsync("Ask Holy Cross"));
            Assert.Equal(2, _repository.AllNamesReads);

            _repository.AllNamesThrow = false;

            Assert.True(await Service().ContainsTenantNameAsync("Ask Holy Cross"));
            Assert.Equal(3, _repository.AllNamesReads);
        }

        /// <summary>
        /// An empty list of organizations is a valid answer (and is cached): nothing is found and the database is not asked again.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ContainsTenantNameAsync_NoOrganizations_FindsNothingAndIsCached()
        {
            _repository.AllTenantNames = [];

            Assert.False(await Service().ContainsTenantNameAsync("Ask Holy Cross"));
            Assert.False(await Service().ContainsTenantNameAsync("Ask Holy Cross"));
            Assert.Equal(1, _repository.AllNamesReads);
        }

        /// <summary>
        /// The cache period is the setting AIChat:FaqTenantNamesCacheMinutes: 5 by default, a value below 1 gives 5 and a value above 1440 gives 1440.
        /// </summary>
        /// <param name="value">The configured value.</param>
        /// <param name="expected">The minutes used.</param>
        [Theory]
        [InlineData(5, 5)]
        [InlineData(1, 1)]
        [InlineData(0, 5)]
        [InlineData(-3, 5)]
        [InlineData(1440, 1440)]
        [InlineData(100000, 1440)]
        public void FaqTenantNamesCacheMinutes_IsClamped(int value, int expected)
        {
            Assert.Equal(5, new AIChatSetting().FaqTenantNamesCacheMinutes);
            Assert.Equal(expected, new AIChatSetting { FaqTenantNamesCacheMinutes = value }.FaqTenantNamesCacheMinutes);
        }
    }
}
