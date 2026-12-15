namespace CatholicConnect.Parish.API.Tests.Validators.CommunityDirectory
{
    /// <summary>
    /// Tests for <see cref="CommunityDirectoryQueryDTOValidator"/> and <see cref="CommunityDirectoryMinistryQueryDTOValidator"/>: a valid query passes, an unknown ministry kind gives its
    /// catalog message, and the shared paging and sort rules apply to both.
    /// </summary>
    public class CommunityDirectoryValidatorTests
    {
        [Fact]
        public void Query_Valid_IsValid()
        {
            Assert.True(new CommunityDirectoryQueryDTOValidator().Validate(new CommunityDirectoryQueryDTO { SortBy = "headName", Search = "Smi" }).IsValid);
        }

        [Theory]
        [InlineData((byte)1, true)]
        [InlineData((byte)2, true)]
        [InlineData((byte)4, true)]
        [InlineData((byte)0, false)]
        [InlineData((byte)3, false)]
        [InlineData((byte)5, false)]
        public void MinistryQuery_KindBoundaries(byte kind, bool valid)
        {
            var result = new CommunityDirectoryMinistryQueryDTOValidator().Validate(new CommunityDirectoryMinistryQueryDTO { Kind = (MinistryKind)kind });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(ParishMessages.CommunityDirectoryKindInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        [Theory]
        [InlineData(1, Constant.Paging.MinPageSize, true)]
        [InlineData(1, 0, false)]
        [InlineData(1, Constant.Paging.MaxPageSize, true)]
        [InlineData(1, Constant.Paging.MaxPageSize + 1, false)]
        [InlineData(0, 10, false)]
        public void Query_PagingBoundaries(int pageNumber, int pageSize, bool valid)
        {
            Assert.Equal(valid, new CommunityDirectoryQueryDTOValidator().Validate(new CommunityDirectoryQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
            Assert.Equal(valid, new CommunityDirectoryMinistryQueryDTOValidator().Validate(new CommunityDirectoryMinistryQueryDTO { Kind = MinistryKind.Council, PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void Query_SortWithForbiddenCharacters_IsInvalid()
        {
            Assert.False(new CommunityDirectoryQueryDTOValidator().Validate(new CommunityDirectoryQueryDTO { SortBy = "name; DROP" }).IsValid);
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData("", true)]
        [InlineData("J", true)]
        [InlineData("j", true)]
        [InlineData("JO", false)]
        [InlineData("1", false)]
        [InlineData("%", false)]
        public void FamilyQuery_LetterBoundaries(string? letter, bool valid)
        {
            var result = new CommunityDirectoryFamilyQueryDTOValidator().Validate(new CommunityDirectoryFamilyQueryDTO { Letter = letter });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(ParishMessages.CommunityDirectoryLetterInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void Listing_AnySwitches_IsValid(bool isListed, bool allowMessages)
        {
            Assert.True(new CommunityDirectoryListingDTOValidator().Validate(new CommunityDirectoryListingDTO { IsListed = isListed, AllowMessages = allowMessages }).IsValid);
        }

        [Fact]
        public void Contact_ValidValues_IsValid()
        {
            var input = new DirectoryContactDTO { Topic = "Baptism, weddings, funerals", ContactName = "Deacon Edward Ruiz", Phone = "ext. 103", Email = "office@example.com", MessageUserId = 9, SortOrder = 1 };

            Assert.True(new DirectoryContactDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("", "Office", null, 0, null, ParishMessages.DirectoryContactTopicRequired)]
        [InlineData("Baptism", "", null, 0, null, ParishMessages.DirectoryContactNameRequired)]
        [InlineData("Baptism", "Office", "not-an-email", 0, null, ParishMessages.EmailInvalid)]
        [InlineData("Baptism", "Office", null, 1000, null, ParishMessages.DirectoryContactSortOrderInvalid)]
        [InlineData("Baptism", "Office", null, -1, null, ParishMessages.DirectoryContactSortOrderInvalid)]
        [InlineData("Baptism", "Office", null, 0, 0, ParishMessages.DirectoryContactMessageUserInvalid)]
        public void Contact_InvalidValue_ReturnsItsMessage(string topic, string contactName, string? email, int sortOrder, int? messageUserId, string message)
        {
            var result = new DirectoryContactDTOValidator().Validate(new DirectoryContactDTO { Topic = topic, ContactName = contactName, Email = email, SortOrder = sortOrder, MessageUserId = messageUserId });

            Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Contact_TooLongTexts_ReturnTheirMessages()
        {
            var result = new DirectoryContactDTOValidator().Validate(new DirectoryContactDTO { Topic = new string('a', 101), ContactName = new string('b', 151), Phone = new string('1', 51), Email = new string('c', 250) + "@x.com" });

            Assert.Equal([ParishMessages.DirectoryContactTopicTooLong, ParishMessages.DirectoryContactNameTooLong, ParishMessages.DirectoryContactPhoneTooLong, ParishMessages.DirectoryContactEmailTooLong], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(-4, false)]
        [InlineData(1, true)]
        public void ContactKeyAndUpdate_IdBoundaries(int id, bool valid)
        {
            Assert.Equal(valid, new DirectoryContactKeyDTOValidator().Validate(new DirectoryContactKeyDTO { Id = id }).IsValid);
            Assert.Equal(valid, new DirectoryContactUpdateDTOValidator().Validate(new DirectoryContactUpdateDTO { Id = id, Topic = "Baptism", ContactName = "Office" }).IsValid);
        }

        [Theory]
        [InlineData(MinistryKind.Association, null)]
        [InlineData(MinistryKind.Community, "I'm free on weekday mornings")]
        public void Interest_MinistryOrGroup_IsValid(MinistryKind kind, string? note)
        {
            Assert.True(new MinistryInterestDTOValidator().Validate(new MinistryInterestDTO { Kind = kind, MinistryId = 4, Note = note }).IsValid);
        }

        [Theory]
        [InlineData(MinistryKind.Council, 4, ParishMessages.MinistryInterestKindInvalid)]
        [InlineData((MinistryKind)9, 4, ParishMessages.MinistryInterestKindInvalid)]
        [InlineData(MinistryKind.Association, 0, ParishMessages.MinistryInterestMinistryInvalid)]
        [InlineData(MinistryKind.Community, -2, ParishMessages.MinistryInterestMinistryInvalid)]
        public void Interest_InvalidValue_ReturnsItsMessage(MinistryKind kind, int ministryId, string message)
        {
            var result = new MinistryInterestDTOValidator().Validate(new MinistryInterestDTO { Kind = kind, MinistryId = ministryId });

            Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(1000, true)]
        [InlineData(1001, false)]
        public void Interest_NoteLength_Boundary(int length, bool valid)
        {
            var result = new MinistryInterestDTOValidator().Validate(new MinistryInterestDTO { Kind = MinistryKind.Association, MinistryId = 4, Note = new string('a', length) });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(ParishMessages.MinistryInterestNoteTooLong, Assert.Single(result.Errors).ErrorMessage);
            }
        }
    }
}
