namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIRetention
{
    /// <summary>
    /// Tests for <see cref="AIRetentionSetting"/>: the safe defaults (off, 03:00 UTC), the hour clamp, binding from a configuration section without a secret, and the delay until the next run.
    /// </summary>
    public class AIRetentionSettingTests
    {
        private static readonly DateTimeOffset _noon = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

        /// <summary>
        /// A new setting is off, runs at 03:00 UTC and uses the batch defaults of the procedure.
        /// </summary>
        [Fact]
        public void Defaults_AreOffAtThreeAmWithTheProcedureBatchSizes()
        {
            var setting = new AIRetentionSetting();

            Assert.False(setting.Enabled);
            Assert.Equal(3, setting.RunHourUtc);
            Assert.Equal(AIRetentionDefaults.BatchSize, setting.BatchSize);
            Assert.Equal(AIRetentionDefaults.MaxBatches, setting.MaxBatches);
        }

        /// <summary>
        /// An hour outside 0 to 23 falls back to the default hour instead of failing.
        /// </summary>
        /// <param name="hour">The configured hour.</param>
        /// <param name="expected">The hour used.</param>
        [Theory]
        [InlineData(0, 0)]
        [InlineData(23, 23)]
        [InlineData(-1, 3)]
        [InlineData(24, 3)]
        [InlineData(99, 3)]
        public void RunHourUtc_OutOfRange_FallsBackToTheDefault(int hour, int expected)
        {
            var setting = new AIRetentionSetting { RunHourUtc = hour };

            Assert.Equal(expected, setting.RunHourUtc);
        }

        /// <summary>
        /// The section binds the four values from configuration and holds nothing else (no secret).
        /// </summary>
        [Fact]
        public void Section_BindsFromConfiguration()
        {
            var values = new Dictionary<string, string?> { ["AIRetention:Enabled"] = "true", ["AIRetention:RunHourUtc"] = "5", ["AIRetention:BatchSize"] = "250", ["AIRetention:MaxBatches"] = "9" };
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

            var setting = configuration.GetSection(AIRetentionSetting.SectionName).Get<AIRetentionSetting>()!;

            Assert.True(setting.Enabled);
            Assert.Equal(5, setting.RunHourUtc);
            Assert.Equal(250, setting.BatchSize);
            Assert.Equal(9, setting.MaxBatches);
            Assert.Equal(["BatchSize", "Enabled", "MaxBatches", "RunHourUtc"], typeof(AIRetentionSetting).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>
        /// Before the run hour the wait ends today; at or after it the wait ends tomorrow, and the wait is never zero or longer than a day.
        /// </summary>
        /// <param name="hour">The run hour.</param>
        /// <param name="expectedHours">The expected wait in hours from noon.</param>
        [Theory]
        [InlineData(14, 2)]
        [InlineData(12, 24)]
        [InlineData(3, 15)]
        [InlineData(0, 12)]
        public void DelayUntilNextRun_ReturnsTheWaitToTheNextRunHour(int hour, double expectedHours)
        {
            var delay = new AIRetentionSetting { RunHourUtc = hour }.DelayUntilNextRun(_noon);

            Assert.Equal(TimeSpan.FromHours(expectedHours), delay);
            Assert.InRange(delay, TimeSpan.FromTicks(1), TimeSpan.FromDays(1));
        }

        /// <summary>
        /// The wait is measured in UTC, whatever offset the clock value carries.
        /// </summary>
        [Fact]
        public void DelayUntilNextRun_UsesUtcWhateverTheOffset()
        {
            var local = new DateTimeOffset(2026, 5, 10, 14, 0, 0, TimeSpan.FromHours(2));

            var delay = new AIRetentionSetting { RunHourUtc = 14 }.DelayUntilNextRun(local);

            Assert.Equal(TimeSpan.FromHours(2), delay);
        }
    }
}
