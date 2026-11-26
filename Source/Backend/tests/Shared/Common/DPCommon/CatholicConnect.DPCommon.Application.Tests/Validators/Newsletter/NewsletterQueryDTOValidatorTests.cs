namespace CatholicConnect.DPCommon.Application.Tests.Validators.Newsletter
{
    /// <summary>
    /// Tests for <see cref="NewsletterQueryDTOValidator"/>: the shared paging rules (the Current Issues strip asks for 100 rows), the sort whitelist and the ranges of the list
    /// filters (the form validators are tested in DPCommon.Application.Tests).
    /// </summary>
    public class NewsletterQueryDTOValidatorTests
    {
        [Fact]
        public void Query_DefaultsEveryFilterAndTheCurrentIssuesStrip_AreValid()
        {
            Assert.True(new NewsletterQueryDTOValidator().Validate(new NewsletterQueryDTO()).IsValid);
            Assert.True(new NewsletterQueryDTOValidator().Validate(new NewsletterQueryDTO { PublicationId = 1, Status = 3, IsFeatured = true, IsCurrent = false, Year = 2026, Source = 2, SortBy = NewsletterLimits.SortByIssueDate, SortDescending = true }).IsValid);
            Assert.True(new NewsletterQueryDTOValidator().Validate(new NewsletterQueryDTO { IsCurrent = true, Status = 2, PageSize = 100, SortBy = "issueDate", SortDescending = true }).IsValid);
        }

        [Theory]
        [InlineData("issueDate")]
        [InlineData("title")]
        [InlineData("publishAt")]
        [InlineData("status")]
        public void Query_SortKeyOfTheWhitelist_IsValid(string sortBy)
        {
            Assert.True(new NewsletterQueryDTOValidator().Validate(new NewsletterQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Fact]
        public void Query_SortKeyOutsideTheWhitelist_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], new NewsletterQueryDTOValidator().Validate(new NewsletterQueryDTO { SortBy = "newsDate" }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_FilterOutOfRange_IsRefusedWithItsMessage()
        {
            foreach (var query in new[] { new NewsletterQueryDTO { PublicationId = 0 }, new NewsletterQueryDTO { Status = 4 }, new NewsletterQueryDTO { Source = 3 } })
            {
                Assert.Equal([DPCommonMessages.NewsFilterInvalid], new NewsletterQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage));
            }

            foreach (var query in new[] { new NewsletterQueryDTO { Year = 1899 }, new NewsletterQueryDTO { Year = 3000 } })
            {
                Assert.Equal(["Year Is Not Valid."], new NewsletterQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage));
            }
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new NewsletterQueryDTOValidator().Validate(new NewsletterQueryDTO { PageSize = 101 }).IsValid);
        }
    }
}
