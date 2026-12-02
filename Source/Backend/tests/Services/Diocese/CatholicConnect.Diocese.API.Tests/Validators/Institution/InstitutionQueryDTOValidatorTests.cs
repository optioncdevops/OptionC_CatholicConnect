namespace CatholicConnect.Diocese.API.Tests.Validators.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionQueryDTOValidator"/>: a plain query and every whitelisted sort pass; the shared paging rule applies; an unknown sort, an owner kind
    /// outside 1 to 4 and a type of 0 are refused.
    /// </summary>
    public class InstitutionQueryDTOValidatorTests
    {
        private readonly InstitutionQueryDTOValidator _validator = new();

        [Theory]
        [InlineData(null)]
        [InlineData(InstitutionRegisterLimits.SortByName)]
        [InlineData(InstitutionRegisterLimits.SortByType)]
        [InlineData(InstitutionRegisterLimits.SortByOwner)]
        [InlineData(InstitutionRegisterLimits.SortByParish)]
        [InlineData(InstitutionRegisterLimits.SortByEstablishedOn)]
        [InlineData(InstitutionRegisterLimits.SortByStatus)]
        public void Query_ValidSort_Passes(string? sortBy)
        {
            Assert.True(_validator.Validate(new InstitutionQueryDTO { SortBy = sortBy, SponsorKind = 4, InstitutionTypeId = 2, IsActive = true }).IsValid);
        }

        [Fact]
        public void Query_UnknownSort_FailsWithSortByInvalid()
        {
            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { SortBy = "code" }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeZero_FailsOnTheSharedPagingRule()
        {
            Assert.False(_validator.Validate(new InstitutionQueryDTO { PageSize = 0 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void Query_OwnerKindOutOfRange_Fails(byte kind)
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { SponsorKind = kind }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_TypeZero_Fails()
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_validator.Validate(new InstitutionQueryDTO { InstitutionTypeId = 0 }).Errors).ErrorMessage);
        }
    }
}
