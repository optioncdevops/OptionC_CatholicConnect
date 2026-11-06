namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="RequestArgs"/>: the paging and search values of a list request.
    /// </summary>
    public class RequestArgsTests
    {
        [Fact]
        public void New_NoValues_HasZeroNumbersAndEmptyTexts()
        {
            var args = new RequestArgs();

            Assert.Equal(0, args.Draw);
            Assert.Equal(0, args.Start);
            Assert.Equal(0, args.Length);
            Assert.Equal(string.Empty, args.SearchValue);
            Assert.Equal(string.Empty, args.SortColumn);
            Assert.Equal(string.Empty, args.SortColumnDirection);
        }

        [Fact]
        public void PageSize_AndSkip_AreAliasesOfLengthAndStart()
        {
            var args = new RequestArgs { Start = 40, Length = 20 };

            Assert.Equal(20, args.PageSize);
            Assert.Equal(40, args.Skip);
        }

        [Fact]
        public void PageSize_LengthChanged_FollowsTheNewValue()
        {
            var args = new RequestArgs { Length = 10 };

            args.Length = 25;

            Assert.Equal(25, args.PageSize);
        }
    }
}
