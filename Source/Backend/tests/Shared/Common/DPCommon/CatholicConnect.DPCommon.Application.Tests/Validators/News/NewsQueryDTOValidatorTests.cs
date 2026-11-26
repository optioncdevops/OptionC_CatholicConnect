namespace CatholicConnect.DPCommon.Application.Tests.Validators.News
{
    /// <summary>
    /// Tests for <see cref="NewsQueryDTOValidator"/>: the shared paging rules, the sort whitelist and the ranges of the filters (the form validators are tested in
    /// DPCommon.Application.Tests).
    /// </summary>
    public class NewsQueryDTOValidatorTests
    {
        [Fact]
        public void Query_DefaultsAndEveryFilter_AreValid()
        {
            Assert.True(new NewsQueryDTOValidator().Validate(new NewsQueryDTO()).IsValid);
            Assert.True(new NewsQueryDTOValidator().Validate(new NewsQueryDTO { CategoryId = 1, Status = 3, NewsType = 1, IsFeatured = true, Source = 2, SortBy = NewsLimits.SortByPublishAt, SortDescending = true }).IsValid);
        }

        [Theory]
        [InlineData("newsDate")]
        [InlineData("title")]
        [InlineData("publishAt")]
        [InlineData("status")]
        public void Query_SortKeyOfTheWhitelist_IsValid(string sortBy)
        {
            Assert.True(new NewsQueryDTOValidator().Validate(new NewsQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Fact]
        public void Query_SortKeyOutsideTheWhitelist_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], new NewsQueryDTOValidator().Validate(new NewsQueryDTO { SortBy = "description" }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_FilterOutOfRange_IsRefusedWithTheFilterMessage()
        {
            foreach (var query in new[] { new NewsQueryDTO { CategoryId = 0 }, new NewsQueryDTO { Status = 4 }, new NewsQueryDTO { NewsType = 0 }, new NewsQueryDTO { Source = 3 } })
            {
                Assert.Equal([DPCommonMessages.NewsFilterInvalid], new NewsQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage));
            }
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new NewsQueryDTOValidator().Validate(new NewsQueryDTO { PageSize = 1_000 }).IsValid);
        }
    }
}