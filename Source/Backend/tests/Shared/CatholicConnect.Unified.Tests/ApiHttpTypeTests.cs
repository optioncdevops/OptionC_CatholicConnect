namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="APIHttpType"/>: the verb categories that decide how a result status is filled in.
    /// </summary>
    public class ApiHttpTypeTests
    {
        [Theory]
        [InlineData(APIHttpType.HttpGet, 1)]
        [InlineData(APIHttpType.HttpPost, 2)]
        [InlineData(APIHttpType.HttpDelete, 3)]
        [InlineData(APIHttpType.HttpPut, 4)]
        [InlineData(APIHttpType.HttpQuery, 5)]
        public void Value_Verb_HasTheDocumentedNumber(APIHttpType type, int expected)
        {
            Assert.Equal(expected, (int)type);
        }
    }
}
