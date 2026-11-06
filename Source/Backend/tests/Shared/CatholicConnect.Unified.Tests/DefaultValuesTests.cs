namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="DefaultValues"/>: the text flags and numbers agree with <see cref="DefaultNumber"/>.
    /// </summary>
    public class DefaultValuesTests
    {
        [Theory]
        [InlineData("NegativeOne")]
        [InlineData("Zero")]
        [InlineData("One")]
        [InlineData("Two")]
        [InlineData("Three")]
        [InlineData("Four")]
        [InlineData("Five")]
        [InlineData("Six")]
        [InlineData("Seven")]
        [InlineData("Eight")]
        [InlineData("Nine")]
        [InlineData("Ten")]
        public void Number_Name_MatchesTheDefaultNumberValueAsText(string name)
        {
            string expected = ((int)Enum.Parse<DefaultNumber>(name)).ToString(CultureInfo.InvariantCulture);

            string actual = (string)typeof(DefaultValues).GetField(name)!.GetRawConstantValue()!;

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Flags_TrueFalseAndError_HaveTheirTexts()
        {
            Assert.Equal("True", DefaultValues.True);
            Assert.Equal("False", DefaultValues.False);
            Assert.Equal("ERROR", DefaultValues.Error);
        }
    }
}
