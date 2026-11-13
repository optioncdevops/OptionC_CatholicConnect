namespace CatholicConnect.Parish.API.Tests.Validators.MyMinistry
{
    /// <summary>
    /// Tests for <see cref="MyMinistryQueryDTOValidator"/>: a query of a ministry passes, a non-positive ministry gives the catalog message, and the shared paging,
    /// search and sort rules included from PagedQueryDTOValidator give their shared messages.
    /// </summary>
    public class MyMinistryValidatorTests
    {
        /// <summary>The messages of the query validator.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages in order.</returns>
        private static string[] Messages(MyMinistryQueryDTO input)
        {
            return [.. new MyMinistryQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A query of a ministry with the default paging, or with every value set, is valid.</summary>
        [Fact]
        public void Query_AMinistryWithTheDefaults_IsValid()
        {
            Assert.Empty(Messages(new MyMinistryQueryDTO { Id = 4 }));
            Assert.Empty(Messages(new MyMinistryQueryDTO { Id = 4, Search = "Mon", SortBy = "startsAt", PageNumber = 2, PageSize = 25 }));
        }

        /// <summary>The paging values at their bounds are valid.</summary>
        [Fact]
        public void Query_PagingAtTheBounds_IsValid()
        {
            Assert.Empty(Messages(new MyMinistryQueryDTO { Id = 1, PageNumber = 1, PageSize = Constant.Paging.MaxPageSize, Search = new string('a', Constant.Paging.MaxSearchLength) }));
            Assert.Empty(Messages(new MyMinistryQueryDTO { Id = 1, PageSize = Constant.Paging.MinPageSize }));
        }

        /// <summary>A non-positive ministry gives the ministry message.</summary>
        /// <param name="id">The ministry.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Query_ANonPositiveMinistry_GivesTheMinistryMessage(int id)
        {
            Assert.Equal([ParishMessages.MyMinistryInvalid], Messages(new MyMinistryQueryDTO { Id = id }));
            Assert.Equal("The Selected Group Is Not Valid.", ParishMessages.MyMinistryInvalid);
        }

        /// <summary>A page size outside the bounds is refused with the shared message.</summary>
        /// <param name="pageSize">The page size.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(Constant.Paging.MaxPageSize + 1)]
        public void Query_PageSizeOutOfBounds_IsRefused(int pageSize)
        {
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new MyMinistryQueryDTO { Id = 4, PageSize = pageSize }));
        }

        /// <summary>A page number below the first is refused with the shared message.</summary>
        [Fact]
        public void Query_PageNumberZero_IsRefused()
        {
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new MyMinistryQueryDTO { Id = 4, PageNumber = 0 }));
        }

        /// <summary>A search text longer than the maximum is refused with the shared message.</summary>
        [Fact]
        public void Query_SearchTooLong_IsRefused()
        {
            Assert.Equal([ValidationMessages.SearchTooLong], Messages(new MyMinistryQueryDTO { Id = 4, Search = new string('a', Constant.Paging.MaxSearchLength + 1) }));
        }

        /// <summary>A sort column with other characters is refused with the shared message.</summary>
        [Fact]
        public void Query_SortByWithOtherCharacters_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new MyMinistryQueryDTO { Id = 4, SortBy = "name;drop" }));
        }

        /// <summary>The shared rules run with the ministry rule.</summary>
        [Fact]
        public void Query_SharedRules_RunWithTheMinistry()
        {
            Assert.Equal([ValidationMessages.PageNumberInvalid, ValidationMessages.PageSizeInvalid, ParishMessages.MyMinistryInvalid], Messages(new MyMinistryQueryDTO { Id = 0, PageNumber = 0, PageSize = 0 }));
        }
    }
}
