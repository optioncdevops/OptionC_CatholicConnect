namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="PagedQueryDTOValidator"/>: the rules every server-side list query shares.
    /// </summary>
    public class PagedQueryDTOValidatorTests
    {
        private readonly PagedQueryDTOValidator _validator = new();

        [Fact]
        public void Validate_Defaults_IsValid()
        {
            Assert.True(_validator.Validate(new PagedQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_PageNumberBelowOne_FailsWithTheCatalogMessage(int pageNumber)
        {
            var result = _validator.Validate(new PagedQueryDTO { PageNumber = pageNumber });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ValidationMessages.PageNumberInvalid);
        }

        [Theory]
        [InlineData(Constant.Paging.MaxPageNumber + 1)]
        [InlineData(int.MaxValue)]
        public void Validate_PageNumberAboveTheMaximum_FailsWithTheCatalogMessage(int pageNumber)
        {
            var result = _validator.Validate(new PagedQueryDTO { PageNumber = pageNumber });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ValidationMessages.PageNumberTooLarge);
        }

        [Fact]
        public void Validate_LastAllowedPageWithTheLargestPageSize_IsValidAndTheOffsetFitsAnInt()
        {
            Assert.True(_validator.Validate(new PagedQueryDTO { PageNumber = Constant.Paging.MaxPageNumber, PageSize = Constant.Paging.MaxPageSize }).IsValid);
            Assert.True((long)(Constant.Paging.MaxPageNumber - 1) * Constant.Paging.MaxPageSize <= int.MaxValue);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(Constant.Paging.MaxPageSize + 1)]
        public void Validate_PageSizeOutOfRange_FailsWithTheCatalogMessage(int pageSize)
        {
            var result = _validator.Validate(new PagedQueryDTO { PageSize = pageSize });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ValidationMessages.PageSizeInvalid);
        }

        [Theory]
        [InlineData(Constant.Paging.MinPageSize)]
        [InlineData(Constant.Paging.MaxPageSize)]
        public void Validate_PageSizeAtTheLimits_IsValid(int pageSize)
        {
            Assert.True(_validator.Validate(new PagedQueryDTO { PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void Validate_SearchLongerThanTheMaximum_Fails()
        {
            var result = _validator.Validate(new PagedQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ValidationMessages.SearchTooLong);
        }

        [Theory]
        [InlineData("name")]
        [InlineData("created_at")]
        [InlineData("Name2")]
        [InlineData(null)]
        [InlineData("")]
        public void Validate_SortByIdentifier_IsValid(string? sortBy)
        {
            Assert.True(_validator.Validate(new PagedQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Theory]
        [InlineData("name; DROP TABLE Parish")]
        [InlineData("1name")]
        [InlineData("na me")]
        [InlineData("name--")]
        public void Validate_SortByThatIsNotAnIdentifier_Fails(string sortBy)
        {
            var result = _validator.Validate(new PagedQueryDTO { SortBy = sortBy });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ValidationMessages.SortByInvalid);
        }

        [Fact]
        public void Validate_SortByLongerThanTheMaximum_Fails()
        {
            var result = _validator.Validate(new PagedQueryDTO { SortBy = new string('a', Constant.Paging.MaxSortByLength + 1) });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ValidationMessages.SortByInvalid);
        }
    }
}
