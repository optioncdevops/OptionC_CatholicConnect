namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the address conversions of <see cref="ConversionHelper"/>: joining a base address and a path, and building a query string.
    /// </summary>
    public class ConversionHelperAddressTests
    {
        [Theory]
        [InlineData("https://host", "payment-return", "https://host/payment-return")]
        [InlineData("https://host/", "payment-return", "https://host/payment-return")]
        [InlineData("https://host//", "/payment-return", "https://host/payment-return")]
        [InlineData("  https://host/app/ ", " /x ", "https://host/app/x")]
        [InlineData("", "payment-return", "")]
        [InlineData(null, "payment-return", "")]
        [InlineData("https://host", null, "https://host/")]
        public void JoinAddress_BaseAndPath_HasExactlyOneSlash(string? baseAddress, string? path, string expected)
        {
            Assert.Equal(expected, ConversionHelper.JoinAddress(baseAddress, path));
        }

        [Fact]
        public void ToQueryString_Pairs_KeepsTheOrderAndEncodesTheValues()
        {
            string query = ConversionHelper.ToQueryString([new("Id", "5"), new("RedirectUrl", "https://host/a b"), new("Empty", string.Empty)]);

            Assert.Equal("?Id=5&RedirectUrl=https%3A%2F%2Fhost%2Fa%20b&Empty=", query);
        }

        [Fact]
        public void ToQueryString_NoPairs_IsEmpty()
        {
            Assert.Equal(string.Empty, ConversionHelper.ToQueryString([]));
        }

        [Theory]
        [InlineData("", new int[0])]
        [InlineData("7", new[] { 7 })]
        [InlineData("4,9,12", new[] { 4, 9, 12 })]
        public void ToCommaList_Numbers_JoinsThemInOrder(string expected, int[] values)
        {
            Assert.Equal(expected, ConversionHelper.ToCommaList(values));
        }

        [Fact]
        public void ToCommaList_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ConversionHelper.ToCommaList((IEnumerable<int>)null!));
        }

        [Fact]
        public void ToQueryString_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ConversionHelper.ToQueryString(null!));
        }
    }
}
