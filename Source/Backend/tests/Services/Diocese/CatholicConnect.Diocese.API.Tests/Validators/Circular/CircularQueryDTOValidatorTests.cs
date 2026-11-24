namespace CatholicConnect.Diocese.API.Tests.Validators.Circular
{
    /// <summary>
    /// Tests for <see cref="CircularQueryDTOValidator"/>, <see cref="CircularSupersedeQueryDTOValidator"/> and <see cref="CircularAcknowledgmentQueryDTOValidator"/>: the shared
    /// paging rules, the sort whitelists and the ranges of the filters (the form validators are tested in DPCommon.Application.Tests).
    /// </summary>
    public class CircularQueryDTOValidatorTests
    {
        [Fact]
        public void Query_DefaultsAndEveryFilter_AreValid()
        {
            Assert.True(new CircularQueryDTOValidator().Validate(new CircularQueryDTO()).IsValid);
            Assert.True(new CircularQueryDTOValidator().Validate(new CircularQueryDTO { CategoryId = 1, IssuedById = 2, LanguageId = 3, Status = 3, IsFeatured = true, Year = 2026, Source = 2, PendingAcknowledgment = true, SortBy = CircularLimits.SortByNumber, SortDescending = true }).IsValid);
        }

        [Theory]
        [InlineData("issueDate")]
        [InlineData("number")]
        [InlineData("title")]
        [InlineData("publishAt")]
        [InlineData("status")]
        public void Query_SortKeyOfTheWhitelist_IsValid(string sortBy)
        {
            Assert.True(new CircularQueryDTOValidator().Validate(new CircularQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Fact]
        public void Query_SortKeyOutsideTheWhitelistOrAFilterOutOfRange_IsRefusedWithItsMessage()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], new CircularQueryDTOValidator().Validate(new CircularQueryDTO { SortBy = "parishName" }).Errors.Select(error => error.ErrorMessage));
            foreach (var query in new[] { new CircularQueryDTO { CategoryId = 0 }, new CircularQueryDTO { IssuedById = 0 }, new CircularQueryDTO { LanguageId = 0 }, new CircularQueryDTO { Status = 4 }, new CircularQueryDTO { Source = 3 } })
            {
                Assert.Equal([DPCommonMessages.NewsFilterInvalid], new CircularQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage));
            }

            Assert.Equal(["Year Is Not Valid."], new CircularQueryDTOValidator().Validate(new CircularQueryDTO { Year = 1899 }).Errors.Select(error => error.ErrorMessage));
            Assert.False(new CircularQueryDTOValidator().Validate(new CircularQueryDTO { PageSize = 101 }).IsValid);
        }

        [Fact]
        public void SupersedeQuery_SearchAndExclude_AreChecked()
        {
            Assert.True(new CircularSupersedeQueryDTOValidator().Validate(new CircularSupersedeQueryDTO()).IsValid);
            Assert.True(new CircularSupersedeQueryDTOValidator().Validate(new CircularSupersedeQueryDTO { Search = "2026/", ExcludeId = 4 }).IsValid);
            Assert.Equal([ValidationMessages.SearchTooLong], new CircularSupersedeQueryDTOValidator().Validate(new CircularSupersedeQueryDTO { Search = new string('x', Constant.Paging.MaxSearchLength + 1) }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.CircularInvalid], new CircularSupersedeQueryDTOValidator().Validate(new CircularSupersedeQueryDTO { ExcludeId = 0 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void ReportQuery_CircularStatusAndSort_AreChecked()
        {
            Assert.True(new CircularAcknowledgmentQueryDTOValidator().Validate(new CircularAcknowledgmentQueryDTO { CircularId = 4 }).IsValid);
            Assert.True(new CircularAcknowledgmentQueryDTOValidator().Validate(new CircularAcknowledgmentQueryDTO { CircularId = 4, Status = 3, SortBy = "acknowledgedAt", SortDescending = true, Search = "St" }).IsValid);
            Assert.True(new CircularAcknowledgmentQueryDTOValidator().Validate(new CircularAcknowledgmentQueryDTO { CircularId = 4, SortBy = "parishName" }).IsValid);
            Assert.Equal([DPCommonMessages.CircularInvalid], new CircularAcknowledgmentQueryDTOValidator().Validate(new CircularAcknowledgmentQueryDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsFilterInvalid], new CircularAcknowledgmentQueryDTOValidator().Validate(new CircularAcknowledgmentQueryDTO { CircularId = 4, Status = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ValidationMessages.SortByInvalid], new CircularAcknowledgmentQueryDTOValidator().Validate(new CircularAcknowledgmentQueryDTO { CircularId = 4, SortBy = "issueDate" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
