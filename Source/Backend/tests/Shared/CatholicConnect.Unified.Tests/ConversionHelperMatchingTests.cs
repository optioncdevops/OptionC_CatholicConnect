namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ConversionHelper.ToMatchingText"/>, the comparable form two texts are matched on: case, accents, the ñ rule, punctuation, the inverted marks of Spanish, white space, digits of other
    /// scripts, zero-width characters, compatibility forms and apostrophes.
    /// </summary>
    public class ConversionHelperMatchingTests
    {
        /// <summary>
        /// A question is lower case, its punctuation and question marks are gone, and the words are separated by single spaces.
        /// </summary>
        /// <param name="text">The text typed.</param>
        /// <param name="expected">The normalized text.</param>
        [Theory]
        [InlineData("How do I ADD a Family?", "how do i add a family")]
        [InlineData("  how   do   I add\ta\nfamily  ", "how do i add a family")]
        [InlineData("How do I add a family???", "how do i add a family")]
        [InlineData("how, do. I; add: a! family?", "how do i add a family")]
        [InlineData("(how) [do] {I} \"add\" - a / family", "how do i add a family")]
        [InlineData("how do I add a family 2", "how do i add a family 2")]
        [InlineData("", "")]
        [InlineData("   ", "")]
        [InlineData("¿?!¡...", "")]
        public void ToMatchingText_CaseSpacesAndPunctuation(string text, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToMatchingText(text));
        }

        /// <summary>
        /// A null text gives an empty text.
        /// </summary>
        [Fact]
        public void ToMatchingText_Null_IsEmpty()
        {
            Assert.Equal(string.Empty, ConversionHelper.ToMatchingText(null));
        }

        /// <summary>
        /// The inverted marks of Spanish and the accents do not matter: the same question typed with or without them has the same normalized text.
        /// </summary>
        /// <param name="text">The text typed.</param>
        [Theory]
        [InlineData("¿Cómo agrego una familia?")]
        [InlineData("como agrego una familia")]
        [InlineData("COMO AGREGO UNA FAMILIA")]
        [InlineData("¡¿Cómo  agrego una familia?!")]
        [InlineData("Cómo agrego una familia")]
        public void ToMatchingText_SpanishAccentsAndInvertedMarks_AreIgnored(string text)
        {
            Assert.Equal("como agrego una familia", ConversionHelper.ToMatchingText(text));
        }

        /// <summary>
        /// Every accent is dropped (acute, grave, diaeresis, circumflex, cedilla) but the tilde of the letter n is kept: "ñ" makes a different word, so "año" and "ano" are not the same question.
        /// </summary>
        /// <param name="text">The text typed.</param>
        /// <param name="expected">The normalized text.</param>
        [Theory]
        [InlineData("Ñandú", "ñandu")]
        [InlineData("año", "año")]
        [InlineData("AÑO", "año")]
        [InlineData("año", "año")]
        [InlineData("ano", "ano")]
        [InlineData("feligrés", "feligres")]
        [InlineData("über café crème", "uber cafe creme")]
        [InlineData("João açúcar", "joao acucar")]
        public void ToMatchingText_DropsAccentsButKeepsTheEnye(string text, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToMatchingText(text));
        }
        /// <summary>
        /// Digits of other scripts and fullwidth digits become 0 to 9, and compatibility forms (the "fi" ligature, fullwidth letters) become plain letters.
        /// </summary>
        /// <param name="text">The text typed.</param>
        /// <param name="expected">The normalized text.</param>
        [Theory]
        [InlineData("page １２３", "page 123")]
        [InlineData("page ٣", "page 3")]
        [InlineData("page १२", "page 12")]
        [InlineData("ﬁle a ｆamily", "file a family")]
        [InlineData("Ｈｏｗ do I", "how do i")]
        public void ToMatchingText_DigitsAndCompatibilityForms_BecomePlain(string text, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToMatchingText(text));
        }

        /// <summary>
        /// Zero-width and other invisible characters inside a word are dropped, so a word split by one is the same word.
        /// </summary>
        /// <param name="text">The text typed.</param>
        [Theory]
        [InlineData("ho​w do I add a family")]
        [InlineData("how do I a‌dd a fam‍ily")]
        [InlineData("﻿how do I add a family⁠")]
        [InlineData("how do I add a fa­mily")]
        public void ToMatchingText_ZeroWidthCharacters_AreDropped(string text)
        {
            Assert.Equal("how do i add a family", ConversionHelper.ToMatchingText(text));
        }

        /// <summary>
        /// An apostrophe is dropped without a space ("don't" is one word, as typed with a straight or a curly mark), a hyphen or a slash separates words.
        /// </summary>
        /// <param name="text">The text typed.</param>
        /// <param name="expected">The normalized text.</param>
        [Theory]
        [InlineData("don't", "dont")]
        [InlineData("don’t", "dont")]
        [InlineData("e-mail", "e mail")]
        [InlineData("add/edit", "add edit")]
        [InlineData("parish's", "parishs")]
        public void ToMatchingText_ApostropheJoinsAndOtherMarksSeparate(string text, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToMatchingText(text));
        }

        /// <summary>
        /// The named code points are the ones the routine reads: the combining tilde and the two typographic apostrophes.
        /// </summary>
        [Fact]
        public void CodePointConstants_AreTheDocumentedCharacters()
        {
            Assert.Equal(0x0303, ConversionHelper.CombiningTildeCodePoint);
            Assert.Equal(0x2018, ConversionHelper.LeftSingleQuoteCodePoint);
            Assert.Equal(0x2019, ConversionHelper.RightSingleQuoteCodePoint);
        }

        /// <summary>
        /// A left typographic quote is dropped like an apostrophe, and an enye typed as an n with a combining tilde reads as the enye.
        /// </summary>
        [Fact]
        public void ToMatchingText_LeftQuoteAndDecomposedEnye_AreHandled()
        {
            Assert.Equal("dont", ConversionHelper.ToMatchingText("don" + char.ConvertFromUtf32(ConversionHelper.LeftSingleQuoteCodePoint) + "t"));
            Assert.Equal("año", ConversionHelper.ToMatchingText("año".Normalize(NormalizationForm.FormC)));
        }
    }
}
