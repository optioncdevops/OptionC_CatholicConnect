namespace CatholicConnect.Event.API.Tests.Validators.PublicEvent
{
    /// <summary>
    /// Tests for <see cref="PublicEventQueryDTOValidator"/>: the shared paging, search and sort rules apply to the public find-events list.
    /// </summary>
    public class PublicEventQueryDTOValidatorTests
    {
        private static string[] Messages(PublicEventQueryDTO query)
        {
            return [.. new PublicEventQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Query_Default_IsValid()
        {
            Assert.Empty(Messages(new PublicEventQueryDTO()));
        }

        [Fact]
        public void Query_WithSearchAndSort_IsValid()
        {
            Assert.Empty(Messages(new PublicEventQueryDTO { PageNumber = 2, PageSize = 50, Search = "Youth", SortBy = "start_date" }));
        }

        [Fact]
        public void Query_PageNumberZero_Fails()
        {
            Assert.NotEmpty(Messages(new PublicEventQueryDTO { PageNumber = 0 }));
        }

        [Fact]
        public void Query_PageSizeZero_Fails()
        {
            Assert.NotEmpty(Messages(new PublicEventQueryDTO { PageSize = 0 }));
        }

        [Fact]
        public void Query_PageSizeOver100_Fails()
        {
            Assert.NotEmpty(Messages(new PublicEventQueryDTO { PageSize = 101 }));
        }

        [Fact]
        public void Query_SearchOver100Characters_Fails()
        {
            Assert.NotEmpty(Messages(new PublicEventQueryDTO { Search = new string('a', 101) }));
        }

        [Fact]
        public void Query_SortWithSymbols_Fails()
        {
            Assert.NotEmpty(Messages(new PublicEventQueryDTO { SortBy = "name;drop" }));
        }
    }
}
