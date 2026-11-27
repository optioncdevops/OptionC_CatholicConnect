namespace CatholicConnect.Report.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for <see cref="DioceseListReportQueryDTOValidator"/>: valid filters, a search that is too long and a sort column that is too long
    /// or not a plain name, each with its message.
    /// </summary>
    public class DioceseListReportQueryDTOValidatorTests
    {
        private readonly DioceseListReportQueryDTOValidator _validator = new();

        [Fact]
        public void Validate_NoFilters_IsValid()
        {
            var result = _validator.Validate(new DioceseListReportQueryDTO());

            Assert.True(result.IsValid);
        }

        [Fact]
        public void Validate_AllFilters_IsValid()
        {
            var result = _validator.Validate(new DioceseListReportQueryDTO { Search = "Ma", IsClosed = true, SortBy = "establishedOn", SortDescending = true });

            Assert.True(result.IsValid);
        }

        [Fact]
        public void Validate_SearchTooLong_ReturnsSearchTooLong()
        {
            var result = _validator.Validate(new DioceseListReportQueryDTO { Search = new string('a', Paging.MaxSearchLength + 1) });

            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(result.Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("name; DROP TABLE x")]
        [InlineData("1code")]
        public void Validate_SortByNotAName_ReturnsSortByInvalid(string sortBy)
        {
            var result = _validator.Validate(new DioceseListReportQueryDTO { SortBy = sortBy });

            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_SortByTooLong_ReturnsSortByInvalid()
        {
            var result = _validator.Validate(new DioceseListReportQueryDTO { SortBy = new string('a', Paging.MaxSortByLength + 1) });

            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
