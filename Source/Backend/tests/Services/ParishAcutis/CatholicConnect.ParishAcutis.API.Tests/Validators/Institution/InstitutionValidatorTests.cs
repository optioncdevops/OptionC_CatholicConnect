namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionQueryDTOValidator"/>: valid filters pass, each failing rule gives its catalog message, and the shared paging and sort rules apply.
    /// </summary>
    public class InstitutionValidatorTests
    {
        [Fact]
        public void Query_ValidFilters_IsValid()
        {
            Assert.True(new InstitutionQueryDTOValidator().Validate(new InstitutionQueryDTO { DioceseId = 5, SponsorKind = 3, InstitutionTypeId = 2, IsActive = true, SortBy = "diocese", Search = "St" }).IsValid);
            Assert.True(new InstitutionQueryDTOValidator().Validate(new InstitutionQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_InvalidFilters_GiveTheirMessages()
        {
            string[] messages = [.. new InstitutionQueryDTOValidator().Validate(new InstitutionQueryDTO { DioceseId = 0, SponsorKind = 5, InstitutionTypeId = -1 }).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(ParishAcutisMessages.InstitutionDioceseIdInvalid, messages);
            Assert.Contains(ParishAcutisMessages.InstitutionOwnerKindInvalid, messages);
            Assert.Contains(ParishAcutisMessages.InstitutionTypeIdInvalid, messages);
        }

        [Theory]
        [InlineData((byte)1, true)]
        [InlineData((byte)4, true)]
        [InlineData((byte)0, false)]
        [InlineData((byte)5, false)]
        public void Query_OwnerKindBoundaries(byte kind, bool valid)
        {
            Assert.Equal(valid, new InstitutionQueryDTOValidator().Validate(new InstitutionQueryDTO { SponsorKind = kind }).IsValid);
        }

        [Theory]
        [InlineData(1, Constant.Paging.MinPageSize, true)]
        [InlineData(1, 0, false)]
        [InlineData(1, Constant.Paging.MaxPageSize, true)]
        [InlineData(1, Constant.Paging.MaxPageSize + 1, false)]
        [InlineData(0, 10, false)]
        public void Query_PagingBoundaries(int pageNumber, int pageSize, bool valid)
        {
            Assert.Equal(valid, new InstitutionQueryDTOValidator().Validate(new InstitutionQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void Query_SortWithForbiddenCharacters_IsInvalid()
        {
            Assert.False(new InstitutionQueryDTOValidator().Validate(new InstitutionQueryDTO { SortBy = "name; DROP" }).IsValid);
        }
    }
}
