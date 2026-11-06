namespace CatholicConnect.Unified.Tests.Models
{
    /// <summary>
    /// Tests for <see cref="PagedQueryDTO"/> and <see cref="PagedResult{T}"/>, the shared types of every server-side list.
    /// </summary>
    public class PagedModelsTests
    {
        private static readonly JsonSerializerOptions _webOptions = new(JsonSerializerDefaults.Web);

        [Fact]
        public void PagedQueryDTO_NewInstance_UsesTheSharedDefaults()
        {
            var query = new PagedQueryDTO();

            Assert.Equal(Constant.Paging.DefaultPageNumber, query.PageNumber);
            Assert.Equal(Constant.Paging.DefaultPageSize, query.PageSize);
            Assert.Null(query.Search);
            Assert.Null(query.SortBy);
            Assert.False(query.SortDescending);
        }

        [Fact]
        public void PagedResult_NewInstance_HasNoRows()
        {
            var page = new PagedResult<string>();

            Assert.Empty(page.Items);
            Assert.Equal(0, page.TotalCount);
            Assert.Equal(0, page.TotalPages);
        }

        [Theory]
        [InlineData(0, 10, 0)]
        [InlineData(1, 10, 1)]
        [InlineData(10, 10, 1)]
        [InlineData(11, 10, 2)]
        [InlineData(95, 10, 10)]
        [InlineData(5, 0, 0)]
        [InlineData(5, -3, 0)]
        public void PagedResult_TotalPages_RoundsUpAndIgnoresAnInvalidPageSize(int totalCount, int pageSize, int expectedPages)
        {
            var page = new PagedResult<int> { TotalCount = totalCount, PageSize = pageSize };

            Assert.Equal(expectedPages, page.TotalPages);
        }

        [Fact]
        public void PagedResult_Serialized_UsesTheFieldNamesOfTheFrontendContract()
        {
            var page = new PagedResult<int> { Items = [1, 2], TotalCount = 2, PageNumber = 1, PageSize = 10 };

            string json = JsonSerializer.Serialize(page, _webOptions);

            Assert.Contains("\"items\":[1,2]", json, StringComparison.Ordinal);
            Assert.Contains("\"totalCount\":2", json, StringComparison.Ordinal);
            Assert.Contains("\"pageNumber\":1", json, StringComparison.Ordinal);
            Assert.Contains("\"pageSize\":10", json, StringComparison.Ordinal);
        }
    }
}
