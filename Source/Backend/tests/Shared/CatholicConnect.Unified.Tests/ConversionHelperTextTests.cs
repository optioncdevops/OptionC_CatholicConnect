namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the text-fitting conversions of <see cref="ConversionHelper"/>: cutting a text to a limit and joining two parts into one line.
    /// </summary>
    public class ConversionHelperTextTests
    {
        [Theory]
        [InlineData("abc", 5, "abc")]
        [InlineData("  abc  ", 5, "abc")]
        [InlineData("abcdef", 3, "abc")]
        [InlineData("ab cdef", 3, "ab")]
        [InlineData("abc", 3, "abc")]
        [InlineData("", 3, null)]
        [InlineData("   ", 3, null)]
        [InlineData(null, 3, null)]
        [InlineData("abc", 0, null)]
        public void LimitText_Value_IsTrimmedAndCut(string? value, int maxLength, string? expected)
        {
            Assert.Equal(expected, ConversionHelper.LimitText(value, maxLength));
        }

        [Theory]
        [InlineData("1 Main Street", "Suite 2", ", ", "1 Main Street, Suite 2")]
        [InlineData(" 1 Main Street ", " Suite 2 ", ", ", "1 Main Street, Suite 2")]
        [InlineData("1 Main Street", null, ", ", "1 Main Street")]
        [InlineData("1 Main Street", "  ", ", ", "1 Main Street")]
        [InlineData(null, "Suite 2", ", ", "Suite 2")]
        [InlineData("", "", ", ", null)]
        [InlineData(null, null, ", ", null)]
        public void JoinText_TwoParts_LeavesOutABlankPart(string? first, string? second, string separator, string? expected)
        {
            Assert.Equal(expected, ConversionHelper.JoinText(first, second, separator));
        }

        [Theory]
        [InlineData("\t\r\n Why? \n", "Why?")]
        [InlineData("a b", "a b")]
        [InlineData(" \t ", "")]
        [InlineData(" x ", " x ")]
        [InlineData(null, null)]
        public void TrimSqlWhitespace_Value_TrimsTabLineFeedCarriageReturnAndSpaceOnly(string? value, string? expected)
        {
            Assert.Equal(expected, ConversionHelper.TrimSqlWhitespace(value));
        }
    }
}
