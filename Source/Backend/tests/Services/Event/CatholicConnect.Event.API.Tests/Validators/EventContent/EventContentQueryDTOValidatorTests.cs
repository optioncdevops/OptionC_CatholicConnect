namespace CatholicConnect.Event.API.Tests.Validators.EventContent
{
    /// <summary>
    /// Tests for <see cref="EventContentQueryDTOValidator"/>: the event is required and the shared paging, search and sort rules apply.
    /// </summary>
    public class EventContentQueryDTOValidatorTests
    {
        private static string[] Messages(EventContentQueryDTO query)
        {
            return [.. new EventContentQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Query_WithAnEvent_IsValid()
        {
            Assert.Empty(Messages(new EventContentQueryDTO { EventId = 3, Search = "An", SortBy = "email", SortDescending = true }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Query_NoEvent_FailsWithEventIdRequired(int eventId)
        {
            Assert.Equal([EventMessages.EventIdRequired], Messages(new EventContentQueryDTO { EventId = eventId }));
        }

        [Fact]
        public void Query_PageSizeZero_Fails()
        {
            Assert.NotEmpty(Messages(new EventContentQueryDTO { EventId = 3, PageSize = 0 }));
        }

        [Fact]
        public void Query_PageSizeOver100_Fails()
        {
            Assert.NotEmpty(Messages(new EventContentQueryDTO { EventId = 3, PageSize = 101 }));
        }

        [Fact]
        public void Query_PageNumberZero_Fails()
        {
            Assert.NotEmpty(Messages(new EventContentQueryDTO { EventId = 3, PageNumber = 0 }));
        }

        [Fact]
        public void Query_SortWithSymbols_Fails()
        {
            Assert.NotEmpty(Messages(new EventContentQueryDTO { EventId = 3, SortBy = "name;drop" }));
        }

        [Fact]
        public void Query_SearchOver100Characters_Fails()
        {
            Assert.NotEmpty(Messages(new EventContentQueryDTO { EventId = 3, Search = new string('a', 101) }));
        }
    }
}
