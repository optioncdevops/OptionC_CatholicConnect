namespace CatholicConnect.Parish.API.Tests.Validators.MyMinistry
{
    /// <summary>
    /// Tests for <see cref="MyMinistryQueryDTOValidator"/> and <see cref="MyMinistryPeopleQueryDTOValidator"/>: a query of a ministry passes, a non-positive
    /// ministry gives the catalog message, the shared paging, search and sort rules included from PagedQueryDTOValidator give their shared messages, and the
    /// person picker query of Groups also keeps the kind-of-person rule of PersonSearchQueryDTOValidator.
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

        /// <summary>The messages of the person picker query validator.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages in order.</returns>
        private static string[] PeopleMessages(MyMinistryPeopleQueryDTO input)
        {
            return [.. new MyMinistryPeopleQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A person picker query of a ministry with a known kind of person is valid, with the defaults or every value set.</summary>
        [Fact]
        public void PeopleQuery_AMinistryAndAKnownPersonType_IsValid()
        {
            Assert.Empty(PeopleMessages(new MyMinistryPeopleQueryDTO { MinistryId = 4, PersonType = InstitutionPersonType.Member }));
            Assert.Empty(PeopleMessages(new MyMinistryPeopleQueryDTO { MinistryId = 4, PersonType = InstitutionPersonType.ReligiousWoman, Search = "Sm", PageNumber = 2, PageSize = 25 }));
        }

        /// <summary>A non-positive ministry gives the ministry message.</summary>
        /// <param name="ministryId">The ministry.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void PeopleQuery_ANonPositiveMinistry_GivesTheMinistryMessage(int ministryId)
        {
            Assert.Equal([ParishMessages.MyMinistryInvalid], PeopleMessages(new MyMinistryPeopleQueryDTO { MinistryId = ministryId, PersonType = InstitutionPersonType.Member }));
        }

        /// <summary>An unknown kind of person gives the included person type message.</summary>
        [Fact]
        public void PeopleQuery_AnUnknownPersonType_GivesThePersonTypeMessage()
        {
            Assert.Equal([ParishMessages.PersonTypeInvalid], PeopleMessages(new MyMinistryPeopleQueryDTO { MinistryId = 4, PersonType = 1 }));
        }

        /// <summary>The included paging and search rules give their shared messages.</summary>
        [Fact]
        public void PeopleQuery_PagingAndSearchOutOfBounds_AreRefused()
        {
            Assert.Equal([ValidationMessages.PageSizeInvalid], PeopleMessages(new MyMinistryPeopleQueryDTO { MinistryId = 4, PersonType = InstitutionPersonType.Member, PageSize = Constant.Paging.MaxPageSize + 1 }));
            Assert.Equal([ValidationMessages.SearchTooLong], PeopleMessages(new MyMinistryPeopleQueryDTO { MinistryId = 4, PersonType = InstitutionPersonType.Member, Search = new string('a', Constant.Paging.MaxSearchLength + 1) }));
        }

        /// <summary>The included rules run with the ministry rule.</summary>
        [Fact]
        public void PeopleQuery_IncludedRules_RunWithTheMinistry()
        {
            Assert.Equal([ValidationMessages.PageNumberInvalid, ParishMessages.PersonTypeInvalid, ParishMessages.MyMinistryInvalid], PeopleMessages(new MyMinistryPeopleQueryDTO { MinistryId = 0, PersonType = 1, PageNumber = 0 }));
        }
    }
}
