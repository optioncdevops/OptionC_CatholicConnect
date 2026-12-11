namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the text-fitting conversions of <see cref="ConversionHelper"/>: cutting a text to a limit and joining two parts into one line.
    /// </summary>
    public class ConversionHelperTextTests
    {
        /// <summary>
        /// TrimToNull trims and gives null for a blank text, and never cuts a long text.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="expected">The expected result.</param>
        [Theory]
        [InlineData("abc", "abc")]
        [InlineData("  abc  ", "abc")]
        [InlineData("", null)]
        [InlineData("   ", null)]
        [InlineData(null, null)]
        public void TrimToNull_Value_IsTrimmedAndBlankGivesNull(string? value, string? expected)
        {
            Assert.Equal(expected, ConversionHelper.TrimToNull(value));
        }

        /// <summary>
        /// A long text keeps its whole length: the validator, not this conversion, refuses it.
        /// </summary>
        [Fact]
        public void TrimToNull_LongText_IsNotCut()
        {
            string longText = new('x', 5000);

            Assert.Equal(longText, ConversionHelper.TrimToNull($" {longText} "));
        }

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

        /// <summary>
        /// A text that fits (after trimming) is returned as it is, with no mark.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="maxLength">The limit.</param>
        /// <param name="expected">The expected result.</param>
        [Theory]
        [InlineData("abc", 5, "abc")]
        [InlineData("  abc  ", 3, "abc")]
        [InlineData("", 5, "")]
        [InlineData("   ", 5, "")]
        [InlineData(null, 5, "")]
        [InlineData("abc", 0, "")]
        [InlineData("abc", -1, "")]
        public void ToClippedText_TextThatFits_IsReturnedWithNoMark(string? value, int maxLength, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToClippedText(value, maxLength));
        }

        /// <summary>
        /// A longer text is cut at the last word boundary, with the ellipsis mark, and the result is never longer than the limit.
        /// </summary>
        [Fact]
        public void ToClippedText_LongText_IsCutAtAWordBoundaryWithTheMark()
        {
            string result = ConversionHelper.ToClippedText("Open the Families page and choose Add Family to enter a new household", 30);

            Assert.Equal("Open the Families page and…", result);
            Assert.True(result.Length <= 30);
        }

        /// <summary>
        /// The result never ends with white space before the mark, and never exceeds the limit for any length.
        /// </summary>
        [Fact]
        public void ToClippedText_AnyLimit_NeverExceedsItAndLeavesNoSpaceBeforeTheMark()
        {
            const string text = "one two  three   four five six seven eight nine ten";
            for (int limit = 1; limit < text.Length; limit++)
            {
                string result = ConversionHelper.ToClippedText(text, limit);

                Assert.True(result.Length <= limit, $"limit {limit}: [{result}]");
                Assert.EndsWith(ConversionHelper.ClipEllipsis, result, StringComparison.Ordinal);
                Assert.False(result.Length > 1 && char.IsWhiteSpace(result[^2]), $"limit {limit}: [{result}]");
            }
        }

        /// <summary>
        /// A text with no space is cut hard (no word boundary exists), and so is a text whose only space is very early.
        /// </summary>
        [Fact]
        public void ToClippedText_NoUsableBoundary_IsCutHard()
        {
            Assert.Equal("abcdefghi…", ConversionHelper.ToClippedText("abcdefghijklmnopqrstuvwxyz", 10));
            Assert.Equal("ab cdefg…", ConversionHelper.ToClippedText("ab cdefghijklmnopqrstuvwxyz", 9));
            Assert.Equal("ab…", ConversionHelper.ToClippedText("ab cdefghijklmnopqrstuvwxyz", 3));
        }

        /// <summary>
        /// A surrogate pair is never split: the result holds whole characters only, whatever the limit.
        /// </summary>
        [Fact]
        public void ToClippedText_SurrogatePairs_AreNeverSplit()
        {
            string text = string.Concat(Enumerable.Repeat("\U0001F600", 20));
            for (int limit = 1; limit <= 30; limit++)
            {
                string result = ConversionHelper.ToClippedText(text, limit);

                Assert.True(result.Length <= limit);
                for (int i = 0; i < result.Length; i++)
                {
                    Assert.False(char.IsHighSurrogate(result[i]) && (i + 1 >= result.Length || !char.IsLowSurrogate(result[i + 1])), $"limit {limit} splits a pair");
                    Assert.False(char.IsLowSurrogate(result[i]) && (i == 0 || !char.IsHighSurrogate(result[i - 1])), $"limit {limit} starts with a lone low surrogate");
                }
            }
        }

        /// <summary>
        /// A limit of 1 gives only the mark.
        /// </summary>
        [Fact]
        public void ToClippedText_LimitOfOne_GivesTheMarkOnly()
        {
            Assert.Equal(ConversionHelper.ClipEllipsis, ConversionHelper.ToClippedText("abc def", 1));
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

        /// <summary>
        /// ToTrimmedDistinctTexts trims each text, leaves out the blank ones and keeps the first of a repeat that differs only in letter case; no list or nothing left gives null.
        /// </summary>
        [Fact]
        public void ToTrimmedDistinctTexts_List_IsTrimmedDistinctAndNonBlank()
        {
            Assert.Equal(["gpt-4o", "gpt-4.1", "x"], ConversionHelper.ToTrimmedDistinctTexts(["  gpt-4o ", "GPT-4O", "", "   ", null, "gpt-4.1", "x", " X"])!);
            Assert.Null(ConversionHelper.ToTrimmedDistinctTexts(null));
            Assert.Null(ConversionHelper.ToTrimmedDistinctTexts([]));
            Assert.Null(ConversionHelper.ToTrimmedDistinctTexts(["", "  ", null]));
        }

        /// <summary>
        /// ToCommaList joins texts with commas in the order given, an empty list gives an empty text, and no list throws.
        /// </summary>
        [Fact]
        public void ToCommaList_Texts_JoinsThemInOrder()
        {
            Assert.Equal("gpt-4o,openai/gpt-oss-120b", ConversionHelper.ToCommaList(["gpt-4o", "openai/gpt-oss-120b"]));
            Assert.Equal("only", ConversionHelper.ToCommaList(["only"]));
            Assert.Equal(string.Empty, ConversionHelper.ToCommaList(Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => ConversionHelper.ToCommaList((IEnumerable<string>)null!));
        }

        /// <summary>
        /// TrimSqlWhitespace removes only tab, line feed, carriage return and space from both ends (what the stored procedures trim), keeps other white space and gives null for null.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="expected">The expected result.</param>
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
