namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the people list validators (novena members and adorers): the parent identifier and the sort whitelist.
    /// </summary>
    public class ContentPeopleQueryDTOValidatorTests
    {
        /// <summary>A query with an identifier and no sort, or a whitelisted sort, passes.</summary>
        [Fact]
        public void AQueryWithAnId_Passes()
        {
            Assert.True(new NovenaMemberQueryDTOValidator().Validate(new NovenaMemberQueryDTO { Id = 1 }).IsValid);
            Assert.True(new AdorationAdorerQueryDTOValidator().Validate(new AdorationAdorerQueryDTO { Id = 1, SortBy = PrayerContentLimits.SortByName }).IsValid);
            Assert.True(new ContentPeopleQueryDTOValidator().Validate(new ContentPeopleQueryDTO { Id = 1, SortBy = PrayerContentLimits.SortByJoinedAt }).IsValid);
        }

        /// <summary>A missing identifier is refused.</summary>
        [Fact]
        public void AMissingId_IsRefused()
        {
            Assert.Equal([ParishMessages.PeopleIdRequired], new NovenaMemberQueryDTOValidator().Validate(new NovenaMemberQueryDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.PeopleIdRequired], new AdorationAdorerQueryDTOValidator().Validate(new AdorationAdorerQueryDTO { Id = -2 }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>A sort outside the whitelist is refused.</summary>
        [Fact]
        public void ASortOutsideTheWhitelist_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], new NovenaMemberQueryDTOValidator().Validate(new NovenaMemberQueryDTO { Id = 1, SortBy = "Intention" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
