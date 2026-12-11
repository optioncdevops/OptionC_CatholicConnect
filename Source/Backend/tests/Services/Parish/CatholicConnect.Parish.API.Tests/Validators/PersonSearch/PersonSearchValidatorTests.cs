namespace CatholicConnect.Parish.API.Tests.Validators.PersonSearch
{
    /// <summary>
    /// Tests for <see cref="PersonSearchQueryDTOValidator"/>: a person type of the list passes, any other type and a page size over the maximum are refused.
    /// </summary>
    public class PersonSearchValidatorTests
    {
        [Theory]
        [InlineData(PersonSearchType.Pastor)]
        [InlineData(PersonSearchType.ReligiousMan)]
        [InlineData(PersonSearchType.ReligiousWoman)]
        [InlineData(PersonSearchType.Member)]
        public void Search_EveryPersonTypeOfTheList_IsValid(int personType)
        {
            Assert.True(new PersonSearchQueryDTOValidator().Validate(new PersonSearchQueryDTO { PersonType = personType, Search = "Sm" }).IsValid);
        }

        [Fact]
        public void Search_PersonTypeNotOfTheList_FailsWithPersonTypeInvalid()
        {
            Assert.Equal([ParishMessages.PersonTypeInvalid], new PersonSearchQueryDTOValidator().Validate(new PersonSearchQueryDTO { PersonType = 1 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Search_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new PersonSearchQueryDTOValidator().Validate(new PersonSearchQueryDTO { PersonType = PersonSearchType.Member, PageSize = 1_000 }).IsValid);
        }
    }
}
