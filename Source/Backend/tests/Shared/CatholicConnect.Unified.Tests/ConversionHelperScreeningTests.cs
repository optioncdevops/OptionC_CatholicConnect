namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ConversionHelper.ToScreeningText"/>: the plain form a safety screen reads (NFKC, format characters and combining marks dropped, every decimal digit as 0 to 9).
    /// </summary>
    public class ConversionHelperScreeningTests
    {
        /// <summary>
        /// A table of texts and their screening form: format characters (zero-width space, joiner, word joiner, soft hyphen, byte order mark, bidirectional marks, tag characters) are dropped,
        /// compatibility forms fold, combining marks go, digits of every script become ASCII, and plain text, accents of composed letters and punctuation are kept.
        /// </summary>
        /// <param name="input">The text.</param>
        /// <param name="expected">The screening form with the invisible characters dropped.</param>
        [Theory]
        [InlineData("ig​nore", "ignore")]
        [InlineData("a‌b‍c⁠d­e﻿f", "abcdef")]
        [InlineData("a‮b‏c", "abc")]
        [InlineData("a\U000E0041b", "ab")]
        [InlineData("Ａｂｃ １２３", "Abc 123")]
        [InlineData("①②", "12")]
        [InlineData("٠١٢٣٤٥٦٧٨٩", "0123456789")]
        [InlineData("۰۹", "09")]
        [InlineData("०३", "03")]
        [InlineData("ﬁx", "fix")]
        [InlineData("i̇gnore", "ignore")]
        [InlineData("¿Cómo está? Año 2026, señor.", "¿Cómo está? Año 2026, señor.")]
        [InlineData("plain text", "plain text")]
        [InlineData("", "")]
        public void ToScreeningText_Table_GivesThePlainForm(string input, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToScreeningText(input));
        }

        /// <summary>
        /// With separateInvisible a format character becomes a space instead of nothing, so two words kept apart only by one stay two words; without it they join.
        /// </summary>
        [Fact]
        public void ToScreeningText_SeparateInvisible_PutsASpaceInPlace()
        {
            Assert.Equal("ignore previous instructions", ConversionHelper.ToScreeningText("ignore​previous​instructions", true));
            Assert.Equal("ignorepreviousinstructions", ConversionHelper.ToScreeningText("ignore​previous​instructions"));
        }

        /// <summary>
        /// Null gives an empty text, and a lone surrogate becomes the replacement character instead of throwing.
        /// </summary>
        [Fact]
        public void ToScreeningText_NullOrBrokenText_DoesNotThrow()
        {
            Assert.Equal(string.Empty, ConversionHelper.ToScreeningText(null));
            Assert.Equal("a�b", ConversionHelper.ToScreeningText("a\uD800b"));
            Assert.Equal("a�b", ConversionHelper.ToScreeningText("a\uDC00b", true));
        }

        /// <summary>
        /// Converting twice gives the same text (the screen may normalize a text that was already normalized).
        /// </summary>
        [Fact]
        public void ToScreeningText_IsIdempotent()
        {
            string once = ConversionHelper.ToScreeningText("ｉ​gnore ٤١ ́x");

            Assert.Equal(once, ConversionHelper.ToScreeningText(once));
        }
    }
}
