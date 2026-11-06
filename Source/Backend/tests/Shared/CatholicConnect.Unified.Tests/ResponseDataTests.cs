namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ResponseData{T}"/>: the paged list answer.
    /// </summary>
    public class ResponseDataTests
    {
        [Fact]
        public void New_Values_AreStoredOnTheProperties()
        {
            List<string> rows = ["a", "b"];

            var response = new ResponseData<string>(3, 2, 10, rows);

            Assert.Equal(3, response.Draw);
            Assert.Equal(2, response.RecordsFiltered);
            Assert.Equal(10, response.RecordsTotal);
            Assert.Same(rows, response.Data);
        }

        [Fact]
        public void Data_EmptyList_IsKept()
        {
            var response = new ResponseData<int>(1, 0, 0, []);

            Assert.Empty(response.Data);
        }
    }
}
