namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="AppLogger"/>: each helper forwards the catalog template, the placeholder values and the exception to the logger.
    /// </summary>
    public class AppLoggerTests
    {
        private static readonly LogLevel[] _allLevels = [LogLevel.Trace, LogLevel.Debug, LogLevel.Information, LogLevel.Warning, LogLevel.Error, LogLevel.Critical];

        [Fact]
        public void Log_NoPlaceholders_WritesOneEntryPerLevelWithTheTemplate()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogTrace(logger, null, "Plain message");
            AppLogger.LogDebug(logger, null, "Plain message");
            AppLogger.LogInformation(logger, null, "Plain message");
            AppLogger.LogWarning(logger, null, "Plain message");
            AppLogger.LogError(logger, null, "Plain message");
            AppLogger.LogCritical(logger, null, "Plain message");

            AssertEveryLevelWrote(logger, "Plain message");
        }

        [Fact]
        public void Log_OnePlaceholder_FillsTheValue()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogTrace(logger, null, "Grant {Id} opened", 5);
            AppLogger.LogDebug(logger, null, "Grant {Id} opened", 5);
            AppLogger.LogInformation(logger, null, "Grant {Id} opened", 5);
            AppLogger.LogWarning(logger, null, "Grant {Id} opened", 5);
            AppLogger.LogError(logger, null, "Grant {Id} opened", 5);
            AppLogger.LogCritical(logger, null, "Grant {Id} opened", 5);

            AssertEveryLevelWrote(logger, "Grant 5 opened");
        }

        [Fact]
        public void Log_TwoPlaceholders_FillsBothValues()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogTrace(logger, null, "Grant {Id} of {Province}", 5, "Rome");
            AppLogger.LogDebug(logger, null, "Grant {Id} of {Province}", 5, "Rome");
            AppLogger.LogInformation(logger, null, "Grant {Id} of {Province}", 5, "Rome");
            AppLogger.LogWarning(logger, null, "Grant {Id} of {Province}", 5, "Rome");
            AppLogger.LogError(logger, null, "Grant {Id} of {Province}", 5, "Rome");
            AppLogger.LogCritical(logger, null, "Grant {Id} of {Province}", 5, "Rome");

            AssertEveryLevelWrote(logger, "Grant 5 of Rome");
        }

        [Fact]
        public void Log_ThreePlaceholders_FillsAllValues()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogTrace(logger, null, "{A}-{B}-{C}", 1, "two", 3.5);
            AppLogger.LogDebug(logger, null, "{A}-{B}-{C}", 1, "two", 3.5);
            AppLogger.LogInformation(logger, null, "{A}-{B}-{C}", 1, "two", 3.5);
            AppLogger.LogWarning(logger, null, "{A}-{B}-{C}", 1, "two", 3.5);
            AppLogger.LogError(logger, null, "{A}-{B}-{C}", 1, "two", 3.5);
            AppLogger.LogCritical(logger, null, "{A}-{B}-{C}", 1, "two", 3.5);

            AssertEveryLevelWrote(logger, "1-two-3.5");
        }

        [Fact]
        public void Log_FourPlaceholders_FillsAllValues()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogTrace(logger, null, "{A}{B}{C}{D}", 1, 2, 3, 4);
            AppLogger.LogDebug(logger, null, "{A}{B}{C}{D}", 1, 2, 3, 4);
            AppLogger.LogInformation(logger, null, "{A}{B}{C}{D}", 1, 2, 3, 4);
            AppLogger.LogWarning(logger, null, "{A}{B}{C}{D}", 1, 2, 3, 4);
            AppLogger.LogError(logger, null, "{A}{B}{C}{D}", 1, 2, 3, 4);
            AppLogger.LogCritical(logger, null, "{A}{B}{C}{D}", 1, 2, 3, 4);

            AssertEveryLevelWrote(logger, "1234");
        }

        [Fact]
        public void Log_FivePlaceholders_FillsAllValues()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogTrace(logger, null, "{A}{B}{C}{D}{E}", 1, 2, 3, 4, 5);
            AppLogger.LogDebug(logger, null, "{A}{B}{C}{D}{E}", 1, 2, 3, 4, 5);
            AppLogger.LogInformation(logger, null, "{A}{B}{C}{D}{E}", 1, 2, 3, 4, 5);
            AppLogger.LogWarning(logger, null, "{A}{B}{C}{D}{E}", 1, 2, 3, 4, 5);
            AppLogger.LogError(logger, null, "{A}{B}{C}{D}{E}", 1, 2, 3, 4, 5);
            AppLogger.LogCritical(logger, null, "{A}{B}{C}{D}{E}", 1, 2, 3, 4, 5);

            AssertEveryLevelWrote(logger, "12345");
        }

        [Fact]
        public void Log_SixPlaceholders_FillsAllValues()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogTrace(logger, null, "{A}{B}{C}{D}{E}{F}", 1, 2, 3, 4, 5, 6);
            AppLogger.LogDebug(logger, null, "{A}{B}{C}{D}{E}{F}", 1, 2, 3, 4, 5, 6);
            AppLogger.LogInformation(logger, null, "{A}{B}{C}{D}{E}{F}", 1, 2, 3, 4, 5, 6);
            AppLogger.LogWarning(logger, null, "{A}{B}{C}{D}{E}{F}", 1, 2, 3, 4, 5, 6);
            AppLogger.LogError(logger, null, "{A}{B}{C}{D}{E}{F}", 1, 2, 3, 4, 5, 6);
            AppLogger.LogCritical(logger, null, "{A}{B}{C}{D}{E}{F}", 1, 2, 3, 4, 5, 6);

            AssertEveryLevelWrote(logger, "123456");
        }

        [Fact]
        public void Log_WithException_AttachesTheSameException()
        {
            var logger = new RecordingLogger<AppLoggerTests>();
            var failure = new InvalidOperationException("boom");

            AppLogger.LogError(logger, failure, "Failed {Step}", "save");

            var entry = Assert.Single(logger.Entries);
            Assert.Same(failure, entry.Exception);
            Assert.Equal(LogLevel.Error, entry.Level);
            Assert.Equal("Failed save", entry.Message);
        }

        [Fact]
        public void Log_NullException_AttachesNone()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogWarning(logger, null, "Careful");

            Assert.Null(Assert.Single(logger.Entries).Exception);
        }

        [Fact]
        public void Log_SameTemplateWithDifferentValueTypes_FormatsBoth()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            AppLogger.LogInformation(logger, null, "Item {Id}", 5);
            AppLogger.LogInformation(logger, null, "Item {Id}", "five");
            AppLogger.LogInformation(logger, null, "Item {Id}", 5);

            Assert.Equal(["Item 5", "Item five", "Item 5"], logger.Entries.Select(entry => entry.Message));
        }

        [Fact]
        public void Log_PlaceholderCountDiffersFromTemplate_ThrowsArgumentException()
        {
            var logger = new RecordingLogger<AppLoggerTests>();

            Assert.Throws<ArgumentException>(() => AppLogger.LogInformation(logger, null, "no placeholder here", 5));
        }

        [Fact]
        public void Log_NullLoggerWithoutPlaceholders_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => AppLogger.LogError(null!, null, "message"));
        }

        [Fact]
        public void Log_NullLoggerWithPlaceholders_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => AppLogger.LogWarning(null!, null, "{A}{B}{C}", 1, 2, 3));
        }

        private static void AssertEveryLevelWrote(RecordingLogger<AppLoggerTests> logger, string expectedMessage)
        {
            Assert.Equal(_allLevels, logger.Entries.Select(entry => entry.Level));
            Assert.All(logger.Entries, entry => Assert.Equal(expectedMessage, entry.Message));
        }
    }
}
