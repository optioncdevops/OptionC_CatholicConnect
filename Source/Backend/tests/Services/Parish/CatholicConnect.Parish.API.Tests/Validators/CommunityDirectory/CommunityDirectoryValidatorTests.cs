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
    }
}
