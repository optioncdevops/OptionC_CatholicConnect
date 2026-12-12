namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests of ConversionHelper.ToRangeStart and ToRangeEndExclusive (ConversionHelper.DateRange.cs).
    /// </summary>
    public class ConversionHelperDateRangeTests
    {
        /// <summary>
        /// A first day with a time becomes midnight of that day.
        /// </summary>
        [Fact]
        public void ToRangeStart_DropsTheTime()
        {
            var start = ConversionHelper.ToRangeStart(new DateTime(2026, 3, 5, 14, 30, 0));

            Assert.Equal(new DateTime(2026, 3, 5), start);
        }

        /// <summary>
        /// No first day gives no start.
        /// </summary>
        [Fact]
        public void ToRangeStart_NullGivesNull()
        {
            Assert.Null(ConversionHelper.ToRangeStart(null));
        }

        /// <summary>
        /// The end is midnight after the last day, so the last day is fully inside the range.
        /// </summary>
        [Fact]
        public void ToRangeEndExclusive_IsMidnightAfterTheLastDay()
        {
            var end = ConversionHelper.ToRangeEndExclusive(new DateTime(2026, 3, 31, 23, 59, 0));

            Assert.Equal(new DateTime(2026, 4, 1), end);
        }

        /// <summary>
        /// No last day gives no end.
        /// </summary>
        [Fact]
        public void ToRangeEndExclusive_NullGivesNull()
        {
            Assert.Null(ConversionHelper.ToRangeEndExclusive(null));
        }
    }
}
